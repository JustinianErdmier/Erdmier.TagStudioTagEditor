using System.Runtime.Intrinsics;

namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>
/// One line-clearing pass: each tag, in tag order, is pushed off the first of the six segments of every link that runs through it, at most one push for each link. A link is
/// looked at in three steps, each exact in what it lets through and cheaper than the next: a box that contains its curve, held so that one vector comparison tells whether it
/// is in the tag's reach; a triangle that contains it; and then the curve's seven points and a test of each segment's own box, before the prototype's test of the segment. A push
/// moves three tags and so changes only their links, and those are worked out again only when next looked at. The floating-point expressions keep the prototype's operator
/// order; do not tidy them.
/// </summary>
internal sealed class LineClearing
{
    private const double Margin = LayoutRules.LineMargin;
    private const double LineNudge = 0.2;
    private const int    Segments = 6;
    private const int    PointsPerLink = Segments + 1;

    // Boxes are grown by this much, so that rounding can never hide a link or a segment; the exact test decides.
    private const double Slack = 0.001;

    // The weights of the child's end, the control point and the parent's end at each of the seven points: m * m, 2 * m * u and u * u, where u is the point's place along the
    // link. The same products, in the same order, as the prototype's m * m * child + 2 * m * u * control + u * u * parent, with the weights worked out once.
    private static readonly double[] ChildWeight = Weights(u => (1 - u) * (1 - u));
    private static readonly double[] ControlWeight = Weights(u => 2 * (1 - u) * u);
    private static readonly double[] ParentWeight = Weights(u => u * u);

    private readonly int       _count;
    private readonly double[]  _x;
    private readonly double[]  _y;
    private readonly double[]  _halfWidth;
    private readonly double[]  _halfHeight;
    private readonly int[]     _edgeChild;
    private readonly int[]     _edgeParent;
    private readonly int[]     _linkStart;
    private readonly int[]     _linkItems;
    private readonly MovedTags _moved;

    // Per link: the box of its curve as (left, top, minus right, minus bottom), the seven points of its curve, and whether either needs working out again.
    private readonly Vector256<double>[] _boxes;
    private readonly bool[]              _boxStale;
    private readonly bool[]              _pointsStale;
    private readonly double[]            _pointX;
    private readonly double[]            _pointY;

    private readonly CancellationToken _cancellationToken;

    /// <summary>Sets a pass up on the arrays of a run.</summary>
    /// <param name="x">The centres' X, by tag; shared with the run.</param>
    /// <param name="y">The centres' Y, by tag; shared with the run.</param>
    /// <param name="width">The tags' widths.</param>
    /// <param name="height">The tags' heights.</param>
    /// <param name="edgeChild">Each link's child, as a tag index.</param>
    /// <param name="edgeParent">Each link's parent, as a tag index.</param>
    /// <param name="linkStart">Where each tag's links start in <paramref name="linkItems" />, with one more entry at the end.</param>
    /// <param name="linkItems">The links of each tag, in link order.</param>
    /// <param name="moved">Where moves are noted; shared with the overlap pass.</param>
    /// <param name="cancellationToken">Checked at the start of each pass.</param>
    public LineClearing(
        double[] x, double[] y, double[] width, double[] height, int[] edgeChild, int[] edgeParent, int[] linkStart, int[] linkItems, MovedTags moved,
        CancellationToken cancellationToken)
    {
        _count = x.Length;
        _x = x;
        _y = y;
        _edgeChild = edgeChild;
        _edgeParent = edgeParent;
        _linkStart = linkStart;
        _linkItems = linkItems;
        _moved = moved;
        _cancellationToken = cancellationToken;
        _halfWidth = new double[_count];
        _halfHeight = new double[_count];

        for (int i = 0; i < _count; i++)
        {
            // Halving is exact, so these are the same numbers as width / 2 in the prototype's expressions.
            _halfWidth[i] = width[i] / 2;
            _halfHeight[i] = height[i] / 2;
        }

        int links = edgeChild.Length;

        _boxes = new Vector256<double>[links];
        _boxStale = new bool[links];
        _pointsStale = new bool[links];
        _pointX = new double[links * PointsPerLink];
        _pointY = new double[links * PointsPerLink];
    }

    /// <summary>Runs one pass.</summary>
    /// <returns>The number of pushes.</returns>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public int Run()
    {
        _cancellationToken.ThrowIfCancellationRequested();

        // The tags have moved since the last pass, by means other than its pushes.
        Array.Fill(_boxStale, true);
        Array.Fill(_pointsStale, true);

        int pushes = 0;

        for (int t = 0; t < _count; t++)
        {
            int e = NextNear(t, 0);

            while (e < _edgeChild.Length)
            {
                // A link that has t as an end is skipped.
                if (_edgeChild[e] != t && _edgeParent[e] != t && PushOffLink(t, e))
                {
                    pushes++;
                }

                e = NextNear(t, e + 1);
            }
        }

        return pushes;
    }

    // The first link from here on whose box is in reach of tag t as it is now, or the link count when there is none. Boxes that are out of date are made again first. A box is
    // held as (left, top, minus right, minus bottom), so that it misses the tag if any one of the four is above the matching limit, which is one vector comparison.
    private int NextNear(int t, int from)
    {
        double            reachX = _halfWidth[t] + Margin + Slack;
        double            reachY = _halfHeight[t] + Margin + Slack;
        Vector256<double> limits = Vector256.Create(_x[t] + reachX, _y[t] + reachY, -(_x[t] - reachX), -(_y[t] - reachY));

        for (int e = from; e < _edgeChild.Length; e++)
        {
            if (_boxStale[e])
            {
                RefreshBox(e);
            }

            if (!Vector256.GreaterThanAny(_boxes[e], limits))
            {
                return e;
            }
        }

        return _edgeChild.Length;
    }

    // One link of tag t, whose box is in reach: the first of its segments that runs through t, if any, pushes t off it.
    private bool PushOffLink(int t, int e)
    {
        if (TriangleMisses(t, e))
        {
            return false;
        }

        if (_pointsStale[e])
        {
            RefreshPoints(e);
        }

        double reachX = _halfWidth[t] + Margin + Slack;
        double reachY = _halfHeight[t] + Margin + Slack;
        int    first = e * PointsPerLink;

        for (int segment = 0; segment < Segments; segment++)
        {
            double p0x = _pointX[first + segment];
            double p0y = _pointY[first + segment];
            double p1x = _pointX[first + segment + 1];
            double p1y = _pointY[first + segment + 1];

            // The closest point of the segment is inside the segment's box, so a segment whose box is out of the tag's reach cannot touch it.
            if (Math.Max(p0x, p1x) < _x[t] - reachX || Math.Min(p0x, p1x) > _x[t] + reachX || Math.Max(p0y, p1y) < _y[t] - reachY || Math.Min(p0y, p1y) > _y[t] + reachY)
            {
                continue;
            }

            if (TryPush(t, _edgeChild[e], _edgeParent[e], p0x, p0y, p1x, p1y))
            {
                // Only the links of the three tags that moved are out of date.
                Stale(t);
                Stale(_edgeChild[e]);
                Stale(_edgeParent[e]);

                return true;
            }
        }

        return false;
    }

    private void Stale(int tag)
    {
        for (int slot = _linkStart[tag]; slot < _linkStart[tag + 1]; slot++)
        {
            int e = _linkItems[slot];

            _boxStale[e] = true;
            _pointsStale[e] = true;
        }
    }

    // The corners of the triangle that contains a link's curve: its two ends and the control point it would have if the bend were never capped, which is the middle of the
    // link moved 0.15 of the way along the perpendicular. The real control point is between the middle and that one, and the curve is inside the hull of its ends and control
    // point, so it is inside this triangle too. It takes no square root, which matters because a push makes a dozen links out of date.
    private void Triangle(int e, out double childX, out double childY, out double parentX, out double parentY, out double bendX, out double bendY)
    {
        childX = _x[_edgeChild[e]];
        childY = _y[_edgeChild[e]];
        parentX = _x[_edgeParent[e]];
        parentY = _y[_edgeParent[e]];
        bendX = (childX + parentX) / 2 - (parentY - childY) * LinkGeometry.BendFactor;
        bendY = (childY + parentY) / 2 + (parentX - childX) * LinkGeometry.BendFactor;
    }

    // A link's box is that of its triangle.
    private void RefreshBox(int e)
    {
        Triangle(e, out double childX, out double childY, out double parentX, out double parentY, out double bendX, out double bendY);

        _boxes[e] = Vector256.Create(
            Math.Min(Math.Min(childX, parentX), bendX) - Slack,
            Math.Min(Math.Min(childY, parentY), bendY) - Slack,
            -(Math.Max(Math.Max(childX, parentX), bendX) + Slack),
            -(Math.Max(Math.Max(childY, parentY), bendY) + Slack));
        _boxStale[e] = false;
    }

    // Whether tag t is out of reach of a link's triangle, which is much thinner than its box: the tag's box and the triangle are apart if there is a line, along a side of the
    // triangle, that has one on each side.
    private bool TriangleMisses(int t, int e)
    {
        Triangle(e, out double childX, out double childY, out double parentX, out double parentY, out double bendX, out double bendY);

        double reachX = _halfWidth[t] + Margin + Slack;
        double reachY = _halfHeight[t] + Margin + Slack;

        return Apart(childX, childY, parentX, parentY, bendX, bendY, _x[t], _y[t], reachX, reachY)
            || Apart(parentX, parentY, bendX, bendY, childX, childY, _x[t], _y[t], reachX, reachY)
            || Apart(bendX, bendY, childX, childY, parentX, parentY, _x[t], _y[t], reachX, reachY);
    }

    // Whether the line through (ax, ay) and (bx, by) has the box round (tx, ty) on one side of it and the triangle's third corner (cx, cy) on the other, or the box and the
    // corner are on the same side and the box is wholly beyond the corner.
    private static bool Apart(double ax, double ay, double bx, double by, double cx, double cy, double tx, double ty, double reachX, double reachY)
    {
        double nx = ay - by;
        double ny = bx - ax;
        double corner = nx * (cx - ax) + ny * (cy - ay);
        double centre = nx * (tx - ax) + ny * (ty - ay);
        double half = reachX * Math.Abs(nx) + reachY * Math.Abs(ny);

        return centre - half > Math.Max(0, corner) || centre + half < Math.Min(0, corner);
    }

    // The seven points the six segments join, from the child's end to the parent's.
    private void RefreshPoints(int e)
    {
        Point2 child = new(_x[_edgeChild[e]], _y[_edgeChild[e]]);
        Point2 parent = new(_x[_edgeParent[e]], _y[_edgeParent[e]]);
        Point2 control = LinkGeometry.ControlPoint(child, parent);
        int    first = e * PointsPerLink;

        for (int point = 0; point < PointsPerLink; point++)
        {
            _pointX[first + point] = ChildWeight[point] * child.X + ControlWeight[point] * control.X + ParentWeight[point] * parent.X;
            _pointY[first + point] = ChildWeight[point] * child.Y + ControlWeight[point] * control.Y + ParentWeight[point] * parent.Y;
        }

        _pointsStale[e] = false;
    }

    private static double[] Weights(Func<double, double> weight) => Enumerable.Range(0, PointsPerLink).Select(point => weight((double) point / Segments)).ToArray();

    // The prototype's test of one segment, with its push: the tag moves off by half the smaller overlap, and both ends of the link move the other way by 0.2 of that.
    private bool TryPush(int t, int s, int end, double p0x, double p0y, double p1x, double p1y)
    {
        double sx = p1x - p0x;
        double sy = p1y - p0y;
        double len2 = sx * sx + sy * sy;

        if (len2 < 1)
        {
            return false;
        }

        double u = Math.Max(0, Math.Min(1, ((_x[t] - p0x) * sx + (_y[t] - p0y) * sy) / len2));
        double qx = p0x + u * sx;
        double qy = p0y + u * sy;
        double dx = _x[t] - qx;
        double dy = _y[t] - qy;
        double ox = _halfWidth[t] + Margin - Math.Abs(dx);
        double oy = _halfHeight[t] + Margin - Math.Abs(dy);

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

        _moved.Mark(t);
        _moved.Mark(s);
        _moved.Mark(end);

        return true;
    }
}
