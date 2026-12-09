namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>
/// The state and the steps of one Hierarchical run (§8.4). Tags and placeholders are both "items", numbered with the tags first in tag order and the placeholders after them in
/// <see cref="TagGraph.Links" /> order, so every sort and every sum goes in a fixed order. The floating-point expressions keep the prototype's operator order; do not tidy them.
/// </summary>
internal sealed class HierarchicalPlacement
{
    private const double RowGap = 130;
    private const double PlaceholderWidth = 14;
    private const double PlaceholderHeight = 30;
    private const double Gap = LayoutRules.TagGap;
    private const double BandCap = 60;
    private const int    Sweeps = 12;
    private const int    SwapRounds = 30;
    private const int    PlacementPasses = 4;
    private const int    ClearingRounds = 40;
    private const double Margin = LayoutRules.LineMargin;
    private const double ClearingStep = 14;

    // A link is sampled at u = 1/48 … 47/48, and the samples are boxed in groups of six, so that a tag only looks at the links that pass near it.
    private const int    Samples = 47;
    private const int    GroupSize = 6;
    private const int    Groups = (Samples + GroupSize - 1) / GroupSize;
    private const double Slack = 0.001;
    private const double RegionPadding = 48;
    private const int    None = -1;

    private readonly CancellationToken _cancellationToken;
    private readonly double            _width;
    private readonly double            _height;
    private readonly int               _tagCount;
    private readonly int               _count;
    private readonly int               _maxDepth;
    private readonly int[]             _ids;
    private readonly int[]             _depth;
    private readonly double[]          _w;
    private readonly double[]          _h;
    private readonly double[]          _x;
    private readonly double[]          _y;
    private readonly int[][]           _rows;
    private readonly int[]             _slot;

    // The links as between two rows: for each item, its neighbours in the order the links were laid down.
    private readonly int[] _neighbourStart;
    private readonly int[] _neighbours;

    // The links the layout uses (a link of a tag to itself is not drawn), each with its placeholders, which are numbered one after another.
    private readonly TagLink[] _links;
    private readonly int[]     _linkChild;
    private readonly int[]     _linkParent;
    private readonly int[]     _firstPlaceholder;
    private readonly int[]     _placeholderCount;
    private readonly int[]     _tagLinkStart;
    private readonly int[]     _tagLinks;

    // Line clearing: the samples of each link as drawn now, and the boxes that hold them.
    private readonly double[]  _sampleX;
    private readonly double[]  _sampleY;
    private readonly List<int> _candidates = [];
    private double             _regionLeft;
    private double             _regionTop;
    private double             _regionRight;
    private double             _regionBottom;

    /// <summary>Sets a run up: depths, placeholders, rows in tag order, and each item's size.</summary>
    /// <param name="request">The request; its graph has at least one tag.</param>
    /// <param name="cancellationToken">Checked on every sweep, swap round, placement pass and clearing round.</param>
    public HierarchicalPlacement(LayoutRequest request, CancellationToken cancellationToken)
    {
        _cancellationToken = cancellationToken;

        TagGraph               graph = request.Graph;
        IReadOnlyList<Tag>     tags = graph.Tags;
        IReadOnlyDictionary<int, int> depths = TagDepths.Of(graph);

        _tagCount = tags.Count;
        _width = LayoutRules.CanvasSide(request.CanvasWidth);
        _height = LayoutRules.CanvasSide(request.CanvasHeight);
        _ids = new int[_tagCount];

        Dictionary<int, int> indexOf = new(_tagCount);

        for (int i = 0; i < _tagCount; i++)
        {
            _ids[i] = tags[i].Id;
            indexOf[tags[i].Id] = i;
            _maxDepth = Math.Max(_maxDepth, depths[tags[i].Id]);
        }

        List<TagLink> links = [];
        List<int>     linkChild = [];
        List<int>     linkParent = [];
        int           placeholders = 0;

        foreach (TagLink link in graph.Links)
        {
            int child = indexOf[link.ChildId];
            int parent = indexOf[link.ParentId];

            if (child == parent)
            {
                continue;
            }

            links.Add(link);
            linkChild.Add(child);
            linkParent.Add(parent);
            placeholders += Math.Max(0, Math.Abs(depths[link.ParentId] - depths[link.ChildId]) - 1);
        }

        _links = links.ToArray();
        _linkChild = linkChild.ToArray();
        _linkParent = linkParent.ToArray();
        _count = _tagCount + placeholders;
        _depth = new int[_count];
        _w = new double[_count];
        _h = new double[_count];
        _x = new double[_count];
        _y = new double[_count];
        _slot = new int[_count];
        _firstPlaceholder = new int[_links.Length];
        _placeholderCount = new int[_links.Length];
        _sampleX = new double[_links.Length * Samples];
        _sampleY = new double[_links.Length * Samples];

        List<int>[] rowLists = Enumerable.Range(0, _maxDepth + 1).Select(_ => new List<int>()).ToArray();

        for (int i = 0; i < _tagCount; i++)
        {
            NodeSize size = request.Sizes[tags[i].Id];

            _depth[i] = depths[tags[i].Id];
            _w[i] = size.Width;
            _h[i] = size.Height;
            rowLists[_depth[i]].Add(i);
        }

        List<int> pairFirst = [];
        List<int> pairSecond = [];
        int       next = _tagCount;

        for (int e = 0; e < _links.Length; e++)
        {
            AddPlaceholders(e, rowLists, pairFirst, pairSecond, ref next);
        }

        _rows = rowLists.Select(row => row.ToArray()).ToArray();
        _neighbourStart = new int[_count + 1];
        _neighbours = new int[pairFirst.Count * 2];
        _tagLinkStart = new int[_tagCount + 1];
        _tagLinks = new int[_links.Length * 2];

        ReadNeighbours(pairFirst, pairSecond);
        ReadTagLinks();
    }

    /// <summary>Orders, places, compresses and clears.</summary>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public void Run()
    {
        PackRows();
        OrderRows();
        SwapNeighbours();

        for (int pass = 0; pass < PlacementPasses; pass++)
        {
            _cancellationToken.ThrowIfCancellationRequested();

            foreach (int[] row in _rows)
            {
                PlaceRow(row, row.Select(item => Mean(item, _x[item], 0, 0)).ToArray(), true);
            }
        }

        CloseBands();
        ClearLines();
    }

    /// <summary>The centre of every tag, by ID.</summary>
    /// <returns>The positions.</returns>
    public Dictionary<int, Point2> Positions()
    {
        Dictionary<int, Point2> positions = new(_tagCount);

        for (int i = 0; i < _tagCount; i++)
        {
            positions[_ids[i]] = new Point2(_x[i], _y[i]);
        }

        return positions;
    }

    /// <summary>The waypoints of the links that have placeholders, from the child's end to the parent's.</summary>
    /// <returns>The routes.</returns>
    public Dictionary<TagLink, IReadOnlyList<Point2>> Routes()
    {
        Dictionary<TagLink, IReadOnlyList<Point2>> routes = [];

        for (int e = 0; e < _links.Length; e++)
        {
            if (_placeholderCount[e] > 0)
            {
                routes[_links[e]] = RouteOf(e);
            }
        }

        return routes;
    }

    // A link that skips rows gets a narrow placeholder in each row it crosses, child's side first, so the ordering reserves a gap for it to pass through; each joins its row
    // after the tags. Links whose ends are 0 or 1 rows apart get none, whichever way they point. The pairs are the links between items that are laid down, in order.
    private void AddPlaceholders(int e, List<int>[] rowLists, List<int> pairFirst, List<int> pairSecond, ref int next)
    {
        int childDepth = _depth[_linkChild[e]];
        int parentDepth = _depth[_linkParent[e]];
        int step = parentDepth > childDepth ? 1 : -1;
        int previous = _linkChild[e];

        _firstPlaceholder[e] = next;

        for (int row = childDepth + step; row != parentDepth && Math.Abs(parentDepth - childDepth) > 1; row += step)
        {
            int placeholder = next++;

            _depth[placeholder] = row;
            _w[placeholder] = PlaceholderWidth;
            _h[placeholder] = PlaceholderHeight;
            rowLists[row].Add(placeholder);
            pairFirst.Add(previous);
            pairSecond.Add(placeholder);
            _placeholderCount[e]++;
            previous = placeholder;
        }

        pairFirst.Add(previous);
        pairSecond.Add(_linkParent[e]);
    }

    private void ReadNeighbours(List<int> first, List<int> second)
    {
        for (int pair = 0; pair < first.Count; pair++)
        {
            _neighbourStart[first[pair] + 1]++;
            _neighbourStart[second[pair] + 1]++;
        }

        for (int i = 0; i < _count; i++)
        {
            _neighbourStart[i + 1] += _neighbourStart[i];
        }

        int[] filled = new int[_count];

        for (int pair = 0; pair < first.Count; pair++)
        {
            _neighbours[_neighbourStart[first[pair]] + filled[first[pair]]++] = second[pair];
            _neighbours[_neighbourStart[second[pair]] + filled[second[pair]]++] = first[pair];
        }
    }

    // The links of each tag, in link order, so that the samples of a moved tag's links can be made again.
    private void ReadTagLinks()
    {
        for (int e = 0; e < _links.Length; e++)
        {
            _tagLinkStart[_linkChild[e] + 1]++;
            _tagLinkStart[_linkParent[e] + 1]++;
        }

        for (int i = 0; i < _tagCount; i++)
        {
            _tagLinkStart[i + 1] += _tagLinkStart[i];
        }

        int[] filled = new int[_tagCount];

        for (int e = 0; e < _links.Length; e++)
        {
            _tagLinks[_tagLinkStart[_linkChild[e]] + filled[_linkChild[e]]++] = e;
            _tagLinks[_tagLinkStart[_linkParent[e]] + filled[_linkParent[e]]++] = e;
        }
    }

    // The rows in their starting order, each packed with 24 px gaps and centred on 0.
    private void PackRows()
    {
        foreach (int[] row in _rows)
        {
            double cursor = 0;

            foreach (int item in row)
            {
                _x[item] = cursor + _w[item] / 2;
                cursor += _w[item] + Gap;
            }

            double offset = cursor / 2;

            foreach (int item in row)
            {
                _x[item] -= offset;
            }

            SetSlots(row);
        }
    }

    private void SetSlots(int[] row)
    {
        for (int i = 0; i < row.Length; i++)
        {
            _slot[row[i]] = i;
        }
    }

    // The mean x of an item's neighbours, or the fallback when it has none. The direction picks which neighbours count, by their depth against rowDepth (the depth of the row the
    // item is being placed in): those above it (-1), those below it (1), or all of them (0, when rowDepth is not used).
    private double Mean(int item, double fallback, int rowDepth, int direction)
    {
        double sum = 0;
        int    found = 0;

        for (int slot = _neighbourStart[item]; slot < _neighbourStart[item + 1]; slot++)
        {
            int neighbour = _neighbours[slot];

            if ((direction < 0 && _depth[neighbour] >= rowDepth) || (direction > 0 && _depth[neighbour] <= rowDepth))
            {
                continue;
            }

            sum += _x[neighbour];
            found++;
        }

        return found > 0 ? sum / found : fallback;
    }

    // Packs a row in its current order, each item as near its target as the gap allows; the whole row then shifts to sit, on average, where its items want to be.
    private void PlaceRow(int[] row, double[] want, bool keepCentre)
    {
        if (row.Length == 0)
        {
            return;
        }

        double[] xs = new double[row.Length];

        for (int i = 0; i < row.Length; i++)
        {
            double min = i > 0 ? xs[i - 1] + _w[row[i - 1]] / 2 + Gap + _w[row[i]] / 2 : double.NegativeInfinity;

            xs[i] = Math.Max(want[i], min);
        }

        for (int i = row.Length - 2; i >= 0; i--)
        {
            double max = xs[i + 1] - _w[row[i + 1]] / 2 - Gap - _w[row[i]] / 2;

            xs[i] = Math.Min(xs[i], max);
        }

        double shift = 0;

        if (keepCentre)
        {
            for (int i = 0; i < row.Length; i++)
            {
                shift += want[i] - xs[i];
            }

            shift /= row.Length;
        }

        for (int i = 0; i < row.Length; i++)
        {
            _x[row[i]] = xs[i] + shift;
        }
    }

    // Twelve alternating sweeps, down then up: each row is sorted, stably, by the mean x of its neighbours in the rows above (down) or below (up), and packed.
    private void OrderRows()
    {
        for (int sweep = 0; sweep < Sweeps; sweep++)
        {
            _cancellationToken.ThrowIfCancellationRequested();

            bool down = sweep % 2 == 0;

            for (int step = 0; step <= _maxDepth; step++)
            {
                int      depth = down ? step : _maxDepth - step;
                int[]    row = _rows[depth];
                double[] keys = row.Select(item => Mean(item, _x[item], depth, down ? -1 : 1)).ToArray();
                int[]    order = Enumerable.Range(0, row.Length).OrderBy(i => keys[i]).ToArray();
                int[]    sorted = order.Select(i => row[i]).ToArray();

                _rows[depth] = sorted;

                SetSlots(sorted);
                PlaceRow(sorted, order.Select(i => keys[i]).ToArray(), true);
            }
        }
    }

    // Swaps neighbours in a row while that lowers the crossings with the rows directly above and below, up to 30 rounds.
    private void SwapNeighbours()
    {
        bool improved = true;

        for (int round = 0; improved && round < SwapRounds; round++)
        {
            _cancellationToken.ThrowIfCancellationRequested();

            improved = false;

            foreach (int[] row in _rows)
            {
                for (int i = 0; i + 1 < row.Length; i++)
                {
                    if (!SwapLowersCrossings(row[i], row[i + 1]))
                    {
                        continue;
                    }

                    (row[i], row[i + 1]) = (row[i + 1], row[i]);
                    _slot[row[i]] = i;
                    _slot[row[i + 1]] = i + 1;
                    improved = true;
                }
            }
        }
    }

    // Two neighbours in a row, left and right. Only the links of these two to the rows directly above and below can change in how many cross, and only against each other: every
    // other item stays on the same side of both. Two links to the same row cross when the left item's goes to a tag further right than the right item's, and after the swap when
    // it goes further left; ends that are the same tag do not cross.
    private bool SwapLowersCrossings(int left, int right)
    {
        int before = 0;
        int after = 0;

        for (int leftSlot = _neighbourStart[left]; leftSlot < _neighbourStart[left + 1]; leftSlot++)
        {
            int leftEnd = _neighbours[leftSlot];

            if (Math.Abs(_depth[leftEnd] - _depth[left]) != 1)
            {
                continue;
            }

            for (int rightSlot = _neighbourStart[right]; rightSlot < _neighbourStart[right + 1]; rightSlot++)
            {
                int rightEnd = _neighbours[rightSlot];

                if (_depth[rightEnd] != _depth[leftEnd])
                {
                    continue;
                }

                if (_slot[leftEnd] > _slot[rightEnd])
                {
                    before++;
                }
                else if (_slot[leftEnd] < _slot[rightEnd])
                {
                    after++;
                }
            }
        }

        return after < before;
    }

    // Any stretch of x that no item in any row occupies shrinks to 60 px, so separate groups sit side by side; then everything is centred on the tags and moved onto the canvas.
    private void CloseBands()
    {
        int[] order = Enumerable.Range(0, _count).OrderBy(item => _x[item] - _w[item] / 2).ToArray();

        List<double> cutAt = [];
        List<double> cutBy = [ 0 ];
        double       reach = _x[order[0]] + _w[order[0]] / 2;

        foreach (int item in order.Skip(1))
        {
            double left = _x[item] - _w[item] / 2;

            if (left - reach > BandCap)
            {
                cutAt.Add(reach);
                cutBy.Add(cutBy[^1] + (left - reach - BandCap));
            }

            reach = Math.Max(reach, _x[item] + _w[item] / 2);
        }

        // Each cut is further right than the one before, so an item is moved by the first few of them; cutBy[n] is the sum of the first n, added up in order.
        for (int item = 0; item < _count; item++)
        {
            int low = 0;
            int high = cutAt.Count;

            while (low < high)
            {
                int middle = (low + high) / 2;

                if (_x[item] > cutAt[middle])
                {
                    low = middle + 1;
                }
                else
                {
                    high = middle;
                }
            }

            _x[item] -= cutBy[low];
        }

        double leftmost = double.PositiveInfinity;
        double rightmost = double.NegativeInfinity;

        for (int i = 0; i < _tagCount; i++)
        {
            leftmost = Math.Min(leftmost, _x[i] - _w[i] / 2);
            rightmost = Math.Max(rightmost, _x[i] + _w[i] / 2);
        }

        double middleOfTags = (leftmost + rightmost) / 2;

        for (int item = 0; item < _count; item++)
        {
            _x[item] -= middleOfTags;
            _x[item] = _width / 2 + _x[item];
            _y[item] = _height / 2 + (_depth[item] - _maxDepth / 2.0) * RowGap;
        }
    }

    private Point2[] RouteOf(int e)
    {
        Point2[] route = new Point2[_placeholderCount[e]];

        for (int i = 0; i < route.Length; i++)
        {
            route[i] = new Point2(_x[_firstPlaceholder[e] + i], _y[_firstPlaceholder[e] + i]);
        }

        return route;
    }

    // Up to 40 rounds: each tag, in tag order, slides sideways off the first sample of every link that runs through it, at most one push for each link; then every row is packed
    // again in x order, without centring, so tags stay where clearing put them. Stops when a round pushes nothing.
    private void ClearLines()
    {
        SpatialGrid grid = new(RowGap);

        for (int round = 0; round < ClearingRounds; round++)
        {
            _cancellationToken.ThrowIfCancellationRequested();

            for (int e = 0; e < _links.Length; e++)
            {
                SampleLink(e, grid);
            }

            int pushes = 0;

            for (int tag = 0; tag < _tagCount; tag++)
            {
                double was = _x[tag];

                pushes += ClearTag(tag, grid);

                // The links that have this tag as an end were skipped for it; now that it has moved they are drawn differently for the tags after it.
                if (_x[tag] != was)
                {
                    for (int slot = _tagLinkStart[tag]; slot < _tagLinkStart[tag + 1]; slot++)
                    {
                        SampleLink(_tagLinks[slot], grid);
                    }
                }
            }

            foreach (int[] row in _rows)
            {
                int[] sorted = row.OrderBy(item => _x[item]).ToArray();

                Array.Copy(sorted, row, row.Length);
                PlaceRow(row, row.Select(item => _x[item]).ToArray(), false);
            }

            if (pushes == 0)
            {
                break;
            }
        }
    }

    // Pushes one tag off every link that runs through it, in link order, against the positions as they are at that moment.
    private int ClearTag(int tag, SpatialGrid grid)
    {
        double halfWidth = _w[tag] / 2;
        double halfHeight = _h[tag] / 2;
        int    pushes = 0;
        int    handled = None;

        CollectAround(tag, None, grid);

        for (int slot = 0; slot < _candidates.Count; slot++)
        {
            int e = _candidates[slot] / Groups;

            // A link has several boxes, which come together; and a link that has the tag as an end is not tested.
            if (e <= handled)
            {
                continue;
            }

            handled = e;

            if (_linkChild[e] == tag || _linkParent[e] == tag)
            {
                continue;
            }

            for (int k = 0; k < Samples; k++)
            {
                double sampleX = _sampleX[e * Samples + k];

                if (Math.Abs(sampleX - _x[tag]) < halfWidth + Margin && Math.Abs(_sampleY[e * Samples + k] - _y[tag]) < halfHeight + Margin)
                {
                    double direction = _x[tag] >= sampleX ? 1 : -1;

                    _x[tag] = sampleX + direction * (halfWidth + ClearingStep);
                    pushes++;

                    // Only this tag has moved, so the candidates stay right until it leaves the region they were gathered in.
                    if (!InsideRegion(tag))
                    {
                        CollectAround(tag, e * Groups + Groups - 1, grid);

                        slot = -1;
                    }

                    break;
                }
            }
        }

        return pushes;
    }

    private void CollectAround(int tag, int after, SpatialGrid grid)
    {
        double reach = Margin + Slack + RegionPadding;

        _regionLeft = _x[tag] - _w[tag] / 2 - reach;
        _regionTop = _y[tag] - _h[tag] / 2 - reach;
        _regionRight = _x[tag] + _w[tag] / 2 + reach;
        _regionBottom = _y[tag] + _h[tag] / 2 + reach;

        grid.Collect(_regionLeft, _regionTop, _regionRight, _regionBottom, after, _candidates);
    }

    private bool InsideRegion(int tag)
    {
        return _x[tag] - _w[tag] / 2 - Margin - Slack >= _regionLeft
            && _y[tag] - _h[tag] / 2 - Margin - Slack >= _regionTop
            && _x[tag] + _w[tag] / 2 + Margin + Slack <= _regionRight
            && _y[tag] + _h[tag] / 2 + Margin + Slack <= _regionBottom;
    }

    // The samples of a link as drawn now, and the boxes of its groups of samples.
    private void SampleLink(int e, SpatialGrid grid)
    {
        Point2                 child = new(_x[_linkChild[e]], _y[_linkChild[e]]);
        Point2                 parent = new(_x[_linkParent[e]], _y[_linkParent[e]]);
        IReadOnlyList<Point2>? route = _placeholderCount[e] > 0 ? RouteOf(e) : null;

        for (int k = 0; k < Samples; k++)
        {
            Point2 point = LinkGeometry.PointAt(child, parent, route, (k + 1) / 48.0);

            _sampleX[e * Samples + k] = point.X;
            _sampleY[e * Samples + k] = point.Y;
        }

        for (int group = 0; group < Groups; group++)
        {
            double left = double.PositiveInfinity;
            double top = double.PositiveInfinity;
            double right = double.NegativeInfinity;
            double bottom = double.NegativeInfinity;

            for (int k = group * GroupSize; k < Math.Min(Samples, (group + 1) * GroupSize); k++)
            {
                left = Math.Min(left, _sampleX[e * Samples + k]);
                top = Math.Min(top, _sampleY[e * Samples + k]);
                right = Math.Max(right, _sampleX[e * Samples + k]);
                bottom = Math.Max(bottom, _sampleY[e * Samples + k]);
            }

            grid.Set(e * Groups + group, left - Slack, top - Slack, right + Slack, bottom + Slack);
        }
    }
}
