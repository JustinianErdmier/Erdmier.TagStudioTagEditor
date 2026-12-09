using System.Numerics;
using System.Runtime.Intrinsics;

namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>
/// One line-clearing pass: each tag, in tag order, is pushed off the first of the six segments of every link that runs through it, at most one push for each link. Links are
/// looked at four at a time by a box that contains the curve, worked out from where the link's ends were when they were last anchored, with room for both to drift, so that a push
/// seldom makes a box out of date. The curve of a link whose box is in reach is worked out from where its ends are now and its segments are tested four at a time; the
/// prototype's own test, in scalar code, decides. The floating-point expressions keep the prototype's operator order; do not tidy them.
/// </summary>
internal sealed class LineClearing
{
    private const double Margin = LayoutRules.LineMargin;
    private const double LineNudge = 0.2;
    private const int    Lanes = 4;

    // Which of the four segments tested at once are real: the first four segments of a link, then the last two.
    private const uint FirstSegments = 0b1111;
    private const uint LastSegments = 0b11;

    // How far a tag may drift from its anchor, either way, before its links' boxes are made again; and how far that can move the curve of a link both ends of which have drifted:
    // the bent corner of its hull moves by at most the drift, plus 0.15 of twice the drift.
    private const double Drift = 6;
    private const double DriftRoom = 1.3 * Drift;

    // Boxes are grown by this much, so that rounding can never hide a link or a segment; the exact test decides.
    private const double Slack = 0.001;

    // The weights of the child's end, the control point and the parent's end at the seven points the six segments join, four points from each of these on.
    private static readonly CurveWeights Starts = CurveWeights.From(0);
    private static readonly CurveWeights Ends = CurveWeights.From(1);
    private static readonly CurveWeights LaterStarts = CurveWeights.From(4);
    private static readonly CurveWeights LaterEnds = CurveWeights.From(5);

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

    // Per link, padded to a whole number of vectors: the box of its curve. Per tag: where it was when the boxes of its links were last made.
    private readonly int      _links;
    private readonly double[] _left;
    private readonly double[] _top;
    private readonly double[] _right;
    private readonly double[] _bottom;
    private readonly double[] _anchorX;
    private readonly double[] _anchorY;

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

        _links = edgeChild.Length;

        int padded = (_links + Lanes - 1) / Lanes * Lanes;

        _left = new double[padded];
        _top = new double[padded];
        _right = new double[padded];
        _bottom = new double[padded];
        _anchorX = new double[_count];
        _anchorY = new double[_count];
    }

    /// <summary>Runs one pass.</summary>
    /// <returns>The number of pushes.</returns>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public int Run()
    {
        _cancellationToken.ThrowIfCancellationRequested();

        // The tags have moved since the last pass, by means other than its pushes.
        _x.CopyTo(_anchorX, 0);
        _y.CopyTo(_anchorY, 0);

        for (int e = 0; e < _links; e++)
        {
            RefreshBox(e);
        }

        int pushes = 0;

        for (int t = 0; t < _count; t++)
        {
            int from = 0;

            while (from < _links)
            {
                from = NextNear(t, from, out uint near);

                for (; near != 0; near &= near - 1)
                {
                    int e = from + BitOperations.TrailingZeroCount(near);

                    // The places after the last link are not links, and a link that has t as an end is skipped.
                    if (e < _links && _edgeChild[e] != t && _edgeParent[e] != t && PushOffLink(t, e))
                    {
                        pushes++;

                        // The tag is somewhere else now, so the links after this one are looked at from there.
                        from = e + 1 - Lanes;

                        break;
                    }
                }

                from += Lanes;
            }
        }

        return pushes;
    }

    // The first place from here on of a vector of links, one of whose boxes at least is in reach of tag t as it is now, with a bit for each of those that is.
    private int NextNear(int t, int from, out uint near)
    {
        double            reachX = _halfWidth[t] + Margin + Slack;
        double            reachY = _halfHeight[t] + Margin + Slack;
        Vector256<double> left = Vector256.Create(_x[t] - reachX);
        Vector256<double> right = Vector256.Create(_x[t] + reachX);
        Vector256<double> top = Vector256.Create(_y[t] - reachY);
        Vector256<double> bottom = Vector256.Create(_y[t] + reachY);

        while (from < _links)
        {
            // A vector starts at any link, so near the end it starts at the last whole vector, less the links before this one.
            int               start = Math.Min(from, _left.Length - Lanes);
            Vector256<double> misses = Vector256.GreaterThan(Vector256.Create(_left.AsSpan(start, Lanes)), right)
                                     | Vector256.LessThan(Vector256.Create(_right.AsSpan(start, Lanes)), left)
                                     | Vector256.GreaterThan(Vector256.Create(_top.AsSpan(start, Lanes)), bottom)
                                     | Vector256.LessThan(Vector256.Create(_bottom.AsSpan(start, Lanes)), top);

            near = (~misses.ExtractMostSignificantBits() & 15) >> (from - start);

            if (near != 0)
            {
                return from;
            }

            from += Lanes;
        }

        near = 0;

        return _links;
    }

    // One link of tag t, whose box is in reach: the first of its segments that runs through t, if any, pushes t off it.
    private bool PushOffLink(int t, int e)
    {
        Point2 child = new(_x[_edgeChild[e]], _y[_edgeChild[e]]);
        Point2 parent = new(_x[_edgeParent[e]], _y[_edgeParent[e]]);
        Point2 control = LinkGeometry.ControlPoint(child, parent);

        return PushOffSegments(t, e, child, control, parent, Starts, Ends, FirstSegments) || PushOffSegments(t, e, child, control, parent, LaterStarts, LaterEnds, LastSegments);
    }

    // Four segments of a link at once: the prototype's test, with the same operations in the same order, and TryPush decides.
    private bool PushOffSegments(int t, int e, in Point2 child, in Point2 control, in Point2 parent, CurveWeights starts, CurveWeights ends, uint segments)
    {
        Vector256<double> startX = starts.Along(child.X, control.X, parent.X);
        Vector256<double> startY = starts.Along(child.Y, control.Y, parent.Y);
        Vector256<double> endX = ends.Along(child.X, control.X, parent.X);
        Vector256<double> endY = ends.Along(child.Y, control.Y, parent.Y);
        Vector256<double> sx = endX - startX;
        Vector256<double> sy = endY - startY;
        Vector256<double> x = Vector256.Create(_x[t]);
        Vector256<double> y = Vector256.Create(_y[t]);
        Vector256<double> u = ((x - startX) * sx + (y - startY) * sy) / (sx * sx + sy * sy);

        u = Vector256.MaxNative(Vector256<double>.Zero, Vector256.MinNative(Vector256<double>.One, u));

        Vector256<double> misses = Vector256.GreaterThan(Vector256.Abs(x - (startX + u * sx)), Vector256.Create(_halfWidth[t] + Margin + Slack))
                                 | Vector256.GreaterThan(Vector256.Abs(y - (startY + u * sy)), Vector256.Create(_halfHeight[t] + Margin + Slack));

        for (uint hits = ~misses.ExtractMostSignificantBits() & segments; hits != 0; hits &= hits - 1)
        {
            int i = BitOperations.TrailingZeroCount(hits);

            if (TryPush(t, _edgeChild[e], _edgeParent[e], startX.GetElement(i), startY.GetElement(i), endX.GetElement(i), endY.GetElement(i)))
            {
                RefreshIfDrifted(t);
                RefreshIfDrifted(_edgeChild[e]);
                RefreshIfDrifted(_edgeParent[e]);

                return true;
            }
        }

        return false;
    }

    private void RefreshIfDrifted(int tag)
    {
        if (Math.Abs(_x[tag] - _anchorX[tag]) <= Drift && Math.Abs(_y[tag] - _anchorY[tag]) <= Drift)
        {
            return;
        }

        _anchorX[tag] = _x[tag];
        _anchorY[tag] = _y[tag];

        for (int slot = _linkStart[tag]; slot < _linkStart[tag + 1]; slot++)
        {
            RefreshBox(_linkItems[slot]);
        }
    }

    private void RefreshBox(int e)
    {
        double childX = _anchorX[_edgeChild[e]];
        double childY = _anchorY[_edgeChild[e]];
        double parentX = _anchorX[_edgeParent[e]];
        double parentY = _anchorY[_edgeParent[e]];
        double bendX = (childX + parentX) / 2 - (parentY - childY) * LinkGeometry.BendFactor;
        double bendY = (childY + parentY) / 2 + (parentX - childX) * LinkGeometry.BendFactor;

        _left[e] = Math.Min(Math.Min(childX, parentX), bendX) - DriftRoom;
        _top[e] = Math.Min(Math.Min(childY, parentY), bendY) - DriftRoom;
        _right[e] = Math.Max(Math.Max(childX, parentX), bendX) + DriftRoom;
        _bottom[e] = Math.Max(Math.Max(childY, parentY), bendY) + DriftRoom;
    }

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
