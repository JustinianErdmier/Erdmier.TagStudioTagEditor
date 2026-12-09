namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>
/// The state and the steps of one Force-Directed run, fresh (§8.3) or warm (§8.6). Everything is held in arrays indexed by tag order. Repulsion looks only at the tags a
/// <see cref="SpatialGrid" /> says are near; the overlap passes (<see cref="OverlapPass" />) and line clearing (<see cref="LineClearing" />) scan packed arrays. Either way every
/// pair is still handled in the prototype's order, against positions as they are at that moment, so the result equals the all-pairs version's bit for bit. The floating-point
/// expressions keep the prototype's operator order for the same reason; do not tidy them.
/// </summary>
internal sealed class ForceSimulation
{
    private const double RepulsionReachFactor = 2.5;
    private const double SpringFactor = 0.6;
    private const double LinkPull = 0.4;
    private const double CategoryPull = 0.25;
    private const double CentringPull = 0.02;
    private const double RingFactor = 0.35;
    private const double StartTemperatureFactor = 0.08;
    private const double Cooling = 0.985;
    private const double LineClearingStart = 0.3;
    private const int    Iterations = 300;
    private const int    WarmIterations = 40;
    private const double WarmTemperatureFactor = 0.01;
    private const double HomePull = 1.0;
    private const double NewTagSpread = 40;
    private const double NewTagDrop = 70;
    private const double NewTagCentreSpread = 30;
    private const int    SettleRounds = 40;
    private const int    SettlePasses = 200;

    // The "after" that lets every index through.
    private const int None = -1;

    // The repulsion grid's query boxes are grown past what the exact test needs, so rounding can never hide a pair; the exact test decides.
    private const double Slack = 0.001;

    private readonly int      _count;
    private readonly int[]    _ids;
    private readonly double   _width;
    private readonly double   _height;
    private readonly double[] _x;
    private readonly double[] _y;
    private readonly double[] _vx;
    private readonly double[] _vy;
    private readonly double[] _w;
    private readonly double[] _h;

    private readonly int[]         _edgeChild;
    private readonly int[]         _edgeParent;
    private readonly int[]         _linkStart;
    private readonly int[]         _linkItems;
    private readonly int[][]       _groups;
    private readonly HashSet<long> _directed = [];

    private readonly SpatialGrid _repulsionGrid;
    private readonly List<int>   _near = [];
    private readonly OverlapPass  _overlapPass;
    private readonly LineClearing _lineClearing;

    private readonly double _spring;
    private readonly double _reach;
    private readonly double _aspectPull;

    // A warm run: a tag that was placed before and that the edit did not affect feels only the pull back to where it was.
    private readonly bool     _warm;
    private readonly bool[]   _anchored;
    private readonly double[] _homeX;
    private readonly double[] _homeY;

    private readonly CancellationToken _cancellationToken;

    /// <summary>Sets a run up, nothing moving: a fresh run has the tags on a ring; a warm one has them where they were, and the new ones beside a neighbour.</summary>
    /// <param name="request">The request; its graph has at least one tag.</param>
    /// <param name="cancellationToken">Checked on every iteration, round and pass.</param>
    public ForceSimulation(LayoutRequest request, CancellationToken cancellationToken)
    {
        _cancellationToken = cancellationToken;

        IReadOnlyList<Tag>     tags = request.Graph.Tags;
        IReadOnlyList<TagLink> links = request.Graph.Links;

        _count = tags.Count;
        _width = LayoutRules.CanvasSide(request.CanvasWidth);
        _height = LayoutRules.CanvasSide(request.CanvasHeight);
        _ids = new int[_count];
        _x = new double[_count];
        _y = new double[_count];
        _vx = new double[_count];
        _vy = new double[_count];
        _w = new double[_count];
        _h = new double[_count];
        _edgeChild = new int[links.Count];
        _edgeParent = new int[links.Count];
        _linkStart = new int[_count + 1];
        _linkItems = new int[links.Count * 2];
        _groups = new int[_count][];
        _anchored = new bool[_count];
        _homeX = new double[_count];
        _homeY = new double[_count];
        _warm = request.Previous is not null && tags.Any(tag => request.Previous.ContainsKey(tag.Id));

        _aspectPull = Math.Max(1, _width / _height);
        _spring = Math.Sqrt(_width * _height / _count) * SpringFactor;
        _reach = _spring * RepulsionReachFactor;

        Dictionary<int, int> indexOf = new(_count);

        ReadTags(request, indexOf);

        PlaceOnRing();
        ReadLinks(request.Graph, indexOf);
        ReadCategories(request.Graph, indexOf);

        if (_warm)
        {
            StartFromPrevious(request, indexOf);
        }

        MovedTags moved = new(_count);

        _overlapPass = new OverlapPass(_x, _y, _w, _h, _edgeChild, _edgeParent, _linkStart, _linkItems, moved);
        _lineClearing = new LineClearing(_x, _y, _w, _h, _edgeChild, _edgeParent, _linkStart, _linkItems, moved, cancellationToken);
        _repulsionGrid = new SpatialGrid(_reach);
    }

    /// <summary>Runs the iterations and then the final settle.</summary>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public void Run()
    {
        double temperature = _width * (_warm ? WarmTemperatureFactor : StartTemperatureFactor);
        int    iterations = _warm ? WarmIterations : Iterations;

        for (int iteration = 0; iteration < iterations; iteration++)
        {
            _cancellationToken.ThrowIfCancellationRequested();

            Repel();
            Attract();
            PullTowardsCategories();
            Step(temperature);
            _overlapPass.Run(false, false);

            if (iteration > iterations * LineClearingStart)
            {
                _lineClearing.Run();
            }

            temperature *= Cooling;
        }

        // Every other force is off: push pairs fully apart, alternating with line clearing until it moves nothing.
        // From the second pass on, a pair neither tag of which has moved since the previous pass started is skipped: it was clear then and is clear now.
        bool skipUnmovedPairs = false;

        for (int round = 0; round < SettleRounds; round++)
        {
            _cancellationToken.ThrowIfCancellationRequested();

            int pushes = _lineClearing.Run();

            for (int pass = 0; pass < SettlePasses; pass++)
            {
                _cancellationToken.ThrowIfCancellationRequested();

                bool moved = _overlapPass.Run(true, skipUnmovedPairs);

                skipUnmovedPairs = true;

                if (!moved)
                {
                    break;
                }
            }

            if (pushes == 0)
            {
                break;
            }
        }
    }

    /// <summary>The centre of every tag, by ID, in tag order.</summary>
    /// <returns>The positions.</returns>
    public Dictionary<int, Point2> Positions()
    {
        Dictionary<int, Point2> positions = new(_count);

        for (int i = 0; i < _count; i++)
        {
            positions[_ids[i]] = new Point2(_x[i], _y[i]);
        }

        return positions;
    }

    // Each tag's ID and size, and where the tag sits in tag order.
    private void ReadTags(LayoutRequest request, Dictionary<int, int> indexOf)
    {
        IReadOnlyList<Tag> tags = request.Graph.Tags;

        for (int i = 0; i < _count; i++)
        {
            NodeSize size = request.Sizes[tags[i].Id];

            _ids[i] = tags[i].Id;
            _w[i] = size.Width;
            _h[i] = size.Height;
            indexOf[tags[i].Id] = i;
        }
    }

    // A fresh run's start: the tags evenly round a ring, in tag order.
    private void PlaceOnRing()
    {
        double step = 2 * Math.PI / _count;
        double ring = Math.Min(_width, _height) * RingFactor;

        for (int i = 0; i < _count; i++)
        {
            double angle = step * i;

            _x[i] = _width / 2 + ring * Math.Cos(angle);
            _y[i] = _height / 2 + ring * Math.Sin(angle);
        }
    }

    // The links by end, and the links of each tag in link order, so that the segments of a moved tag's links can be set again.
    private void ReadLinks(TagGraph graph, Dictionary<int, int> indexOf)
    {
        IReadOnlyList<TagLink> links = graph.Links;
        int[]                  linkCounts = new int[_count + 1];

        for (int e = 0; e < links.Count; e++)
        {
            int child = indexOf[links[e].ChildId];
            int parent = indexOf[links[e].ParentId];

            _edgeChild[e] = child;
            _edgeParent[e] = parent;
            _directed.Add(TagPairs.Key(child, parent));
            linkCounts[child + 1]++;
            linkCounts[parent + 1]++;
        }

        for (int i = 0; i < _count; i++)
        {
            _linkStart[i + 1] = _linkStart[i] + linkCounts[i + 1];
        }

        int[] filled = new int[_count];

        for (int e = 0; e < links.Count; e++)
        {
            _linkItems[_linkStart[_edgeChild[e]] + filled[_edgeChild[e]]++] = e;
            _linkItems[_linkStart[_edgeParent[e]] + filled[_edgeParent[e]]++] = e;
        }
    }

    // A tag's categories in ID order; the ones the graph does not hold cannot pull.
    private void ReadCategories(TagGraph graph, Dictionary<int, int> indexOf)
    {
        for (int i = 0; i < _count; i++)
        {
            _groups[i] = graph.CategoriesOf(_ids[i]).Shown.OrderBy(id => id).Where(indexOf.ContainsKey).Select(id => indexOf[id]).ToArray();
        }
    }

    // A warm run's start: every tag that was placed before is where it was, and is held there unless the edit affected it. A new tag starts beside the first tag linked to
    // it, in link order, that was placed before, or else near the centre of the canvas.
    private void StartFromPrevious(LayoutRequest request, Dictionary<int, int> indexOf)
    {
        IReadOnlyDictionary<int, Point2> previous = request.Previous!;

        for (int i = 0; i < _count; i++)
        {
            if (previous.TryGetValue(_ids[i], out Point2 was))
            {
                _x[i] = was.X;
                _y[i] = was.Y;

                if (request.Affected is null || !request.Affected.Contains(_ids[i]))
                {
                    _anchored[i] = true;
                    _homeX[i] = was.X;
                    _homeY[i] = was.Y;
                }

                continue;
            }

            Point2? neighbour = null;

            foreach (TagLink link in request.Graph.Links)
            {
                if (link.ChildId != _ids[i] && link.ParentId != _ids[i])
                {
                    continue;
                }

                if (previous.TryGetValue(link.ChildId == _ids[i] ? link.ParentId : link.ChildId, out Point2 placed))
                {
                    neighbour = placed;

                    break;
                }
            }

            _x[i] = neighbour is null ? _width / 2 + NewTagCentreSpread * Math.Cos(i) : neighbour.Value.X + NewTagSpread * Math.Cos(i);
            _y[i] = neighbour is null ? _height / 2 + NewTagCentreSpread * Math.Sin(i) : neighbour.Value.Y + NewTagDrop;
        }
    }

    // Repulsion: positions are fixed while it runs, so one grid for the iteration will do. Each tag sums its neighbours in index order.
    private void Repel()
    {
        for (int i = 0; i < _count; i++)
        {
            _repulsionGrid.Set(i, _x[i], _y[i], _x[i], _y[i]);
        }

        for (int i = 0; i < _count; i++)
        {
            _vx[i] = 0;
            _vy[i] = 0;

            if (_anchored[i])
            {
                continue;
            }

            _repulsionGrid.Collect(_x[i] - _reach - Slack, _y[i] - _reach - Slack, _x[i] + _reach + Slack, _y[i] + _reach + Slack, None, _near);

            foreach (int j in _near)
            {
                if (i == j)
                {
                    continue;
                }

                double dx = _x[i] - _x[j];
                double dy = _y[i] - _y[j];
                double d = Math.Max(Math.Sqrt(dx * dx + dy * dy), 1);

                if (d > _reach)
                {
                    continue;
                }

                double f = _spring * _spring / d * (1 - d / _reach);

                _vx[i] += dx / d * f;
                _vy[i] += dy / d * f;
            }
        }
    }

    private void Attract()
    {
        for (int e = 0; e < _edgeChild.Length; e++)
        {
            int    s = _edgeChild[e];
            int    t = _edgeParent[e];
            double dx = _x[s] - _x[t];
            double dy = _y[s] - _y[t];
            double d = Math.Max(Math.Sqrt(dx * dx + dy * dy), 1);
            double f = d * d / _spring;
            double fx = dx / d * f * LinkPull;
            double fy = dy / d * f * LinkPull;

            if (!_anchored[s])
            {
                _vx[s] -= fx;
                _vy[s] -= fy;
            }

            if (!_anchored[t])
            {
                _vx[t] += fx;
                _vy[t] += fy;
            }
        }
    }

    private void PullTowardsCategories()
    {
        for (int i = 0; i < _count; i++)
        {
            if (_anchored[i])
            {
                continue;
            }

            foreach (int c in _groups[i])
            {
                // A direct parent is already pulled by its link.
                if (c == i || _directed.Contains(TagPairs.Key(i, c)))
                {
                    continue;
                }

                double dx = _x[c] - _x[i];
                double dy = _y[c] - _y[i];
                double d = Math.Max(Math.Sqrt(dx * dx + dy * dy), 1);
                double f = d * d / _spring * CategoryPull;

                _vx[i] += dx / d * f;
                _vy[i] += dy / d * f;
            }
        }
    }

    // Centring (or, for a held tag, the pull home), the step cap and the move.
    private void Step(double temperature)
    {
        for (int i = 0; i < _count; i++)
        {
            if (_anchored[i])
            {
                _vx[i] += (_homeX[i] - _x[i]) * HomePull;
                _vy[i] += (_homeY[i] - _y[i]) * HomePull;
            }
            else
            {
                _vx[i] += (_width / 2 - _x[i]) * CentringPull;
                _vy[i] += (_height / 2 - _y[i]) * CentringPull * _aspectPull;
            }

            double speed = Math.Sqrt(_vx[i] * _vx[i] + _vy[i] * _vy[i]);

            if (speed > temperature)
            {
                _vx[i] = _vx[i] / speed * temperature;
                _vy[i] = _vy[i] / speed * temperature;
            }

            _x[i] += _vx[i];
            _y[i] += _vy[i];
        }
    }
}
