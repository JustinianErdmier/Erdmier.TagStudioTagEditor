namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>
/// The state and the steps of one Force-Directed run, fresh (§8.3) or warm (§8.6). Everything is held in arrays indexed by tag order, and three <see cref="SpatialGrid" />s only narrow which
/// pairs and which segments are looked at: every pair is still handled in the prototype's order, against positions as they are at that moment, so the result equals the
/// all-pairs version's bit for bit. The floating-point expressions below keep the prototype's operator order for the same reason; do not tidy them.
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
    private const double OverlapShare = 0.52;
    private const double SettleTolerance = 0.01;
    private const double Margin = LayoutRules.LineMargin;
    private const double LineClearingStart = 0.3;
    private const double LineNudge = 0.2;
    private const int    Iterations = 300;
    private const int    WarmIterations = 40;
    private const double WarmTemperatureFactor = 0.01;
    private const double HomePull = 1.0;
    private const double NewTagSpread = 40;
    private const double NewTagDrop = 70;
    private const double NewTagCentreSpread = 30;
    private const int    SettleRounds = 40;
    private const int    SettlePasses = 200;
    private const int    Segments = 6;

    // KeepGaps skips a pair that neither tag has moved since the previous pass started; this start time is before every move, so no pair is skipped.
    private const long NoPreviousPass = -1;

    // The "after" that lets every index through, and the "pushed" tag that names none.
    private const int None = -1;

    // Boxes in the grids are grown past what the exact tests need, so rounding can never hide a pair; the exact tests decide.
    private const double TagBoxMargin = LayoutRules.LinkedGap / 2 + 1;
    private const double Slack = 0.001;

    // A tag's box in the grid is grown by this much more and only set again once the tag has moved further than that from where the box was made, so a push of a few pixels
    // costs nothing; a query box is never grown, so a box in the grid that is out of date by no more than this still touches every box it should.
    private const double TagPadding = 24;

    // How far past a tag's box the candidates are gathered, so that a push of a few pixels does not make the list again.
    private const double RegionPadding = 48;

    // The same for a link's segments. A link's curve is drawn through the hull of its ends and its control point, and a control point moves at most 1.3 times as far as the
    // ends do (the bend is a 0.15-Lipschitz function of the link's vector), so a link whose ends have moved at most 24 px stays inside segment boxes grown by 32 px.
    private const double LinkPadding = 32;
    private const double LinkDrift = 24;
    private const double SegmentRegionPadding = 48;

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
    private readonly HashSet<long> _linkedPairs = [];
    private readonly HashSet<long> _directed = [];

    private readonly SpatialGrid _overlapGrid;
    private readonly SpatialGrid _segmentGrid;
    private readonly SpatialGrid _repulsionGrid;
    private readonly List<int>   _near = [];
    private readonly List<int>   _candidates = [];
    private double               _regionLeft;
    private double               _regionTop;
    private double               _regionRight;
    private double               _regionBottom;
    private readonly long[]      _movedAt;
    private long                 _clock;
    private readonly double[]    _tagAnchorX;
    private readonly double[]    _tagAnchorY;
    private readonly double[]    _childAnchorX;
    private readonly double[]    _childAnchorY;
    private readonly double[]    _parentAnchorX;
    private readonly double[]    _parentAnchorY;
    private bool                 _candidatesStale;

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
        _movedAt = new long[_count];
        _tagAnchorX = new double[_count];
        _tagAnchorY = new double[_count];
        _edgeChild = new int[links.Count];
        _edgeParent = new int[links.Count];
        _childAnchorX = new double[links.Count];
        _childAnchorY = new double[links.Count];
        _parentAnchorX = new double[links.Count];
        _parentAnchorY = new double[links.Count];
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
        double               largest = ReadTags(request, indexOf);

        PlaceOnRing();
        ReadLinks(request.Graph, indexOf);
        ReadCategories(request.Graph, indexOf);

        if (_warm)
        {
            StartFromPrevious(request, indexOf);
        }

        double cell = largest + 2 * TagBoxMargin;

        _overlapGrid = new SpatialGrid(cell);
        _segmentGrid = new SpatialGrid(cell);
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
            KeepGaps(false, NoPreviousPass);

            if (iteration > iterations * LineClearingStart)
            {
                ClearLines();
            }

            temperature *= Cooling;
        }

        // Every other force is off: push pairs fully apart, alternating with line clearing until it moves nothing.
        long previous = NoPreviousPass;

        for (int round = 0; round < SettleRounds; round++)
        {
            _cancellationToken.ThrowIfCancellationRequested();

            int pushes = ClearLines();

            for (int pass = 0; pass < SettlePasses; pass++)
            {
                _cancellationToken.ThrowIfCancellationRequested();

                long start = _clock;
                bool moved = KeepGaps(true, previous);

                previous = start;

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

    // Each tag's ID and size, and where the tag sits in tag order. Returns the largest side of any tag.
    private double ReadTags(LayoutRequest request, Dictionary<int, int> indexOf)
    {
        IReadOnlyList<Tag> tags = request.Graph.Tags;
        double             largest = 1;

        for (int i = 0; i < _count; i++)
        {
            NodeSize size = request.Sizes[tags[i].Id];

            _ids[i] = tags[i].Id;
            _w[i] = size.Width;
            _h[i] = size.Height;
            indexOf[tags[i].Id] = i;
            largest = Math.Max(largest, Math.Max(size.Width, size.Height));
        }

        return largest;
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
            _directed.Add(PairKey(child, parent));
            _linkedPairs.Add(PairKey(child, parent));
            _linkedPairs.Add(PairKey(parent, child));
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

    private static long PairKey(int first, int second) => ((long) first << 32) | (uint) second;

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
                if (c == i || _directed.Contains(PairKey(i, c)))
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

    // Centring (or, for a held tag, the pull home), the step cap and the move; then every box in the overlap grid is where its tag now is.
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

            SetBox(i);
        }
    }

    private void SetBox(int i)
    {
        _tagAnchorX[i] = _x[i];
        _tagAnchorY[i] = _y[i];

        _overlapGrid.Set(
            i,
            _x[i] - _w[i] / 2 - TagBoxMargin - TagPadding,
            _y[i] - _h[i] / 2 - TagBoxMargin - TagPadding,
            _x[i] + _w[i] / 2 + TagBoxMargin + TagPadding,
            _y[i] + _h[i] / 2 + TagBoxMargin + TagPadding);
    }

    private void Moved(int i)
    {
        _movedAt[i] = ++_clock;

        double dx = _x[i] - _tagAnchorX[i];
        double dy = _y[i] - _tagAnchorY[i];

        if (dx * dx + dy * dy > TagPadding * TagPadding)
        {
            SetBox(i);
        }
    }

    // One overlap pass in the prototype's order: for each tag, the tags above it that are near it now. A pair of which neither tag has moved since the previous pass started
    // (previousStart is the clock then) was clear then and is clear now, so it needs no second look.
    private bool KeepGaps(bool settle, long previousStart)
    {
        double tolerance = settle ? SettleTolerance : 0;
        bool   moved = false;

        for (int i = 0; i < _count; i++)
        {
            // The tags above i that touch a region round i's box, in index order. Only i and the tag it is pushed from or to ever move while i is handled, and a pushed tag
            // has been passed, so the list stays right until i leaves the region; then it is made again from the tag just handled.
            CollectAround(i, i);

            for (int slot = 0; slot < _candidates.Count; slot++)
            {
                int j = _candidates[slot];

                if (_movedAt[i] <= previousStart && _movedAt[j] <= previousStart)
                {
                    continue;
                }

                double pad = LayoutRules.GapBetween(_linkedPairs.Contains(PairKey(i, j)));
                double dx = _x[i] - _x[j];
                double dy = _y[i] - _y[j];
                double ox = _w[i] / 2 + _w[j] / 2 + pad - Math.Abs(dx);
                double oy = _h[i] / 2 + _h[j] / 2 + pad - Math.Abs(dy);

                if (ox > tolerance && oy > tolerance)
                {
                    moved = true;

                    if (ox < oy)
                    {
                        double s = dx >= 0 ? 1 : -1;
                        double share = settle ? ox / 2 + SettleTolerance : ox * OverlapShare;

                        _x[i] += s * share;
                        _x[j] -= s * share;
                    }
                    else
                    {
                        double s = dy >= 0 ? 1 : -1;
                        double share = settle ? oy / 2 + SettleTolerance : oy * OverlapShare;

                        _y[i] += s * share;
                        _y[j] -= s * share;
                    }

                    Moved(i);
                    Moved(j);

                    if (!InsideRegion(i))
                    {
                        CollectAround(i, j);

                        slot = -1;
                    }
                }
            }
        }

        return moved;
    }

    private void CollectAround(int i, int after)
    {
        _regionLeft = _x[i] - _w[i] / 2 - TagBoxMargin - RegionPadding;
        _regionTop = _y[i] - _h[i] / 2 - TagBoxMargin - RegionPadding;
        _regionRight = _x[i] + _w[i] / 2 + TagBoxMargin + RegionPadding;
        _regionBottom = _y[i] + _h[i] / 2 + TagBoxMargin + RegionPadding;

        _overlapGrid.Collect(_regionLeft, _regionTop, _regionRight, _regionBottom, after, _candidates);
    }

    private bool InsideRegion(int i)
    {
        return _x[i] - _w[i] / 2 - TagBoxMargin >= _regionLeft
            && _y[i] - _h[i] / 2 - TagBoxMargin >= _regionTop
            && _x[i] + _w[i] / 2 + TagBoxMargin <= _regionRight
            && _y[i] + _h[i] / 2 + TagBoxMargin <= _regionBottom;
    }

    private Point2 CurveAt(Point2 child, Point2 parent, Point2 control, double u)
    {
        double m = 1 - u;

        return new Point2(m * m * child.X + 2 * m * u * control.X + u * u * parent.X, m * m * child.Y + 2 * m * u * control.Y + u * u * parent.Y);
    }

    // The boxes of a link's six segments as drawn now, grown by the link padding.
    private void SetSegments(int e)
    {
        Point2 child = new(_x[_edgeChild[e]], _y[_edgeChild[e]]);
        Point2 parent = new(_x[_edgeParent[e]], _y[_edgeParent[e]]);

        _childAnchorX[e] = child.X;
        _childAnchorY[e] = child.Y;
        _parentAnchorX[e] = parent.X;
        _parentAnchorY[e] = parent.Y;

        Point2 control = LinkGeometry.ControlPoint(child, parent);
        Point2 start = CurveAt(child, parent, control, 0.0 / Segments);

        for (int segment = 0; segment < Segments; segment++)
        {
            Point2 end = CurveAt(child, parent, control, (double) (segment + 1) / Segments);

            _segmentGrid.Set(
                e * Segments + segment,
                Math.Min(start.X, end.X) - LinkPadding - Slack,
                Math.Min(start.Y, end.Y) - LinkPadding - Slack,
                Math.Max(start.X, end.X) + LinkPadding + Slack,
                Math.Max(start.Y, end.Y) + LinkPadding + Slack);

            start = end;
        }
    }

    // The links of a tag whose ends have moved too far for their padded boxes get new boxes. A link that has the pushed tag as an end is skipped for that tag anyway, so it is
    // left until the tag has been handled, when the caller passes None as the pushed tag; only any other link makes the candidates already gathered out of date.
    private void RefreshLinksOf(int tag, int pushed)
    {
        for (int slot = _linkStart[tag]; slot < _linkStart[tag + 1]; slot++)
        {
            int e = _linkItems[slot];

            if (_edgeChild[e] == pushed || _edgeParent[e] == pushed)
            {
                continue;
            }

            double childX = _x[_edgeChild[e]] - _childAnchorX[e];
            double childY = _y[_edgeChild[e]] - _childAnchorY[e];
            double parentX = _x[_edgeParent[e]] - _parentAnchorX[e];
            double parentY = _y[_edgeParent[e]] - _parentAnchorY[e];

            if (childX * childX + childY * childY > LinkDrift * LinkDrift || parentX * parentX + parentY * parentY > LinkDrift * LinkDrift)
            {
                SetSegments(e);

                _candidatesStale = true;
            }
        }
    }

    // One line-clearing pass: each tag, in tag order, is pushed off the first segment of every link that runs through it, at most one push for each link.
    private int ClearLines()
    {
        _cancellationToken.ThrowIfCancellationRequested();

        for (int e = 0; e < _edgeChild.Length; e++)
        {
            SetSegments(e);
        }

        int pushes = 0;

        for (int t = 0; t < _count; t++)
        {
            int after = None;

            CollectSegmentsAround(t, after);

            for (int slot = 0; slot < _candidates.Count; slot++)
            {
                int found = _candidates[slot];
                int e = found / Segments;

                // Skipped: a link that has t as an end, and the rest of a link that has pushed t already.
                if (found <= after || _edgeChild[e] == t || _edgeParent[e] == t)
                {
                    continue;
                }

                if (TryPush(t, e, found % Segments))
                {
                    pushes++;
                    after = e * Segments + Segments - 1;

                    RefreshLinksOf(_edgeChild[e], t);
                    RefreshLinksOf(_edgeParent[e], t);

                    // The candidates are made again from the next link when a link outside them has moved into reach, or the tag has left the region they were gathered in.
                    if (_candidatesStale || !InsideSegmentRegion(t))
                    {
                        CollectSegmentsAround(t, after);

                        slot = -1;
                    }
                }
            }

            // Now the links that have t as an end, which have been skipped until here, are seen by the tags after it.
            RefreshLinksOf(t, None);
        }

        return pushes;
    }

    private void CollectSegmentsAround(int t, int after)
    {
        _candidatesStale = false;
        _regionLeft = _x[t] - _w[t] / 2 - Margin - Slack - SegmentRegionPadding;
        _regionTop = _y[t] - _h[t] / 2 - Margin - Slack - SegmentRegionPadding;
        _regionRight = _x[t] + _w[t] / 2 + Margin + Slack + SegmentRegionPadding;
        _regionBottom = _y[t] + _h[t] / 2 + Margin + Slack + SegmentRegionPadding;

        _segmentGrid.Collect(_regionLeft, _regionTop, _regionRight, _regionBottom, after, _candidates);
    }

    private bool InsideSegmentRegion(int t)
    {
        return _x[t] - _w[t] / 2 - Margin - Slack >= _regionLeft
            && _y[t] - _h[t] / 2 - Margin - Slack >= _regionTop
            && _x[t] + _w[t] / 2 + Margin + Slack <= _regionRight
            && _y[t] + _h[t] / 2 + Margin + Slack <= _regionBottom;
    }

    // The prototype's test of one segment, with its push: the tag moves off by half the smaller overlap, and both ends of the link move the other way by 0.2 of that.
    private bool TryPush(int t, int e, int segment)
    {
        int    s = _edgeChild[e];
        int    end = _edgeParent[e];
        Point2 child = new(_x[s], _y[s]);
        Point2 parent = new(_x[end], _y[end]);
        Point2 control = LinkGeometry.ControlPoint(child, parent);
        Point2 p0 = CurveAt(child, parent, control, (double) segment / Segments);
        Point2 p1 = CurveAt(child, parent, control, (double) (segment + 1) / Segments);
        double sx = p1.X - p0.X;
        double sy = p1.Y - p0.Y;
        double len2 = sx * sx + sy * sy;

        if (len2 < 1)
        {
            return false;
        }

        double u = Math.Max(0, Math.Min(1, ((_x[t] - p0.X) * sx + (_y[t] - p0.Y) * sy) / len2));
        double qx = p0.X + u * sx;
        double qy = p0.Y + u * sy;
        double dx = _x[t] - qx;
        double dy = _y[t] - qy;
        double ox = _w[t] / 2 + Margin - Math.Abs(dx);
        double oy = _h[t] / 2 + Margin - Math.Abs(dy);

        if (ox <= 0 || oy <= 0)
        {
            return false;
        }

        double len = Math.Sqrt(dx * dx + dy * dy);
        double ux = dx / len;
        double uy = dy / len;

        if (len < 0.5)
        {
            // On the line: move sideways.
            double sl = Math.Sqrt(len2);

            ux = -sy / sl;
            uy = sx / sl;
        }

        double move = Math.Min(ox, oy) * 0.5;

        _x[t] += ux * move;
        _y[t] += uy * move;
        _x[s] -= ux * move * LineNudge;
        _y[s] -= uy * move * LineNudge;
        _x[end] -= ux * move * LineNudge;
        _y[end] -= uy * move * LineNudge;

        Moved(t);
        Moved(s);
        Moved(end);

        return true;
    }
}
