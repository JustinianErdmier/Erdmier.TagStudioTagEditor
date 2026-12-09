using System.Numerics;
using System.Runtime.Intrinsics;

namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>
/// One overlap pass in the prototype's order: each tag in turn, against every tag after it. It is a plain scan over packed arrays, which for a few hundred tags costs less than a
/// grid's bookkeeping (§8.8) and needs no lists: after a push the scan carries on from the next tag against the pushed tag's new position, exactly as the all-pairs version does.
/// Four tags at a time are rejected with vector comparisons that can only reject a pair the exact test would also leave alone; the exact test, in scalar code, decides. A pair
/// neither tag of which has moved since the previous pass started was clear then and is clear now, so it is skipped: a tag that has not moved is checked only against those
/// that have (<see cref="RecentTags" />). The floating-point expressions keep the prototype's operator order; do not tidy them.
/// </summary>
internal sealed class OverlapPass
{
    private const double OverlapShare = 0.52;
    private const double SettleTolerance = 0.01;
    private const int    Lanes = 4;

    private readonly int       _count;
    private readonly double[]  _x;
    private readonly double[]  _y;
    private readonly double[]  _halfWidth;
    private readonly double[]  _halfHeight;
    private readonly int[]     _linkStart;
    private readonly int[]     _neighbours;
    private readonly bool[]    _linkedToCurrent;
    private readonly MovedTags _moved;
    private readonly RecentTags _recent;

    /// <summary>Sets a pass up on the arrays of a run.</summary>
    /// <param name="x">The centres' X, by tag; shared with the run.</param>
    /// <param name="y">The centres' Y, by tag; shared with the run.</param>
    /// <param name="width">The tags' widths.</param>
    /// <param name="height">The tags' heights.</param>
    /// <param name="edgeChild">Each link's child, as a tag index.</param>
    /// <param name="edgeParent">Each link's parent, as a tag index.</param>
    /// <param name="linkStart">Where each tag's links start in <paramref name="linkItems" />, with one more entry at the end.</param>
    /// <param name="linkItems">The links of each tag.</param>
    /// <param name="moved">Where moves are noted; shared with line clearing.</param>
    public OverlapPass(double[] x, double[] y, double[] width, double[] height, int[] edgeChild, int[] edgeParent, int[] linkStart, int[] linkItems, MovedTags moved)
    {
        _count = x.Length;
        _x = x;
        _y = y;
        _linkStart = linkStart;
        _moved = moved;
        _halfWidth = new double[_count];
        _halfHeight = new double[_count];
        _linkedToCurrent = new bool[_count];
        _neighbours = new int[linkItems.Length];

        for (int i = 0; i < _count; i++)
        {
            // Halving is exact, so these are the same numbers as width / 2 in the prototype's expressions.
            _halfWidth[i] = width[i] / 2;
            _halfHeight[i] = height[i] / 2;

            for (int slot = linkStart[i]; slot < linkStart[i + 1]; slot++)
            {
                int link = linkItems[slot];

                _neighbours[slot] = edgeChild[link] == i ? edgeParent[link] : edgeChild[link];
            }

            // Plain integers, so the order of equal values cannot show; this is not a keyed sort.
            _neighbours.AsSpan(linkStart[i], linkStart[i + 1] - linkStart[i]).Sort();
        }

        _recent = new RecentTags(x, y, _halfWidth, _halfHeight, moved.WordCount);
    }

    /// <summary>Runs one pass.</summary>
    /// <param name="settle">Whether this is a pass of the final settle: pairs are pushed fully apart, and a gap under 0.01 px is left alone.</param>
    /// <param name="skipUnmovedPairs">Whether to skip a pair neither tag of which has moved since the previous pass started.</param>
    /// <returns>Whether any pair was pushed.</returns>
    public bool Run(bool settle, bool skipUnmovedPairs)
    {
        // What moved since the previous pass started; from here on, moves are noted for the next pass too.
        _recent.Begin(_moved, skipUnmovedPairs);

        double tolerance = settle ? SettleTolerance : 0;
        bool   moved = false;

        for (int i = 0; i < _count; i++)
        {
            // A tag that has moved is checked against all those after it; one that has not, only against those that have.
            bool every = !skipUnmovedPairs || _recent.Contains(i);
            int  j = i;
            int  recentSlot = every ? 0 : _recent.FirstAfter(i);
            int  linkedSlot = _linkStart[i];
            int  nearJ = -1;
            bool linksMarked = false;

            while (true)
            {
                if (every)
                {
                    // The next tag, in index order, that is either near i or linked to it. Near is looked for once, and again only after a push has moved i.
                    if (nearJ <= j)
                    {
                        nearJ = NextNear(i, j + 1);
                    }

                    while (linkedSlot < _linkStart[i + 1] && _neighbours[linkedSlot] <= j)
                    {
                        linkedSlot++;
                    }

                    j = linkedSlot < _linkStart[i + 1] ? Math.Min(nearJ, _neighbours[linkedSlot]) : nearJ;
                }
                else
                {
                    // The next of those that have moved that may be near i; the widest gap a pair keeps is the linked one.
                    recentSlot = _recent.NextNear(recentSlot, i, LayoutRules.LinkedGap);

                    if (recentSlot >= _recent.Count)
                    {
                        break;
                    }

                    j = _recent.TagAt(recentSlot++);
                }

                if (j >= _count)
                {
                    break;
                }

                if (!linksMarked)
                {
                    // The tags linked to i keep the wider gap.
                    SetLinked(i, true);

                    linksMarked = true;
                }

                double dx = _x[i] - _x[j];
                double dy = _y[i] - _y[j];
                double pad = _linkedToCurrent[j] ? LayoutRules.LinkedGap : LayoutRules.TagGap;
                double ox = _halfWidth[i] + _halfWidth[j] + pad - Math.Abs(dx);
                double oy = _halfHeight[i] + _halfHeight[j] + pad - Math.Abs(dy);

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

                    _moved.Mark(i);
                    _moved.Mark(j);

                    if (skipUnmovedPairs)
                    {
                        _recent.Moved(i);
                        _recent.Moved(j);
                    }

                    every = true;
                    nearJ = -1;
                }
            }

            if (linksMarked)
            {
                SetLinked(i, false);
            }
        }

        return moved;
    }

    private void SetLinked(int tag, bool linked)
    {
        for (int slot = _linkStart[tag]; slot < _linkStart[tag + 1]; slot++)
        {
            _linkedToCurrent[_neighbours[slot]] = linked;
        }
    }

    // The first tag from here on that the exact test could push i against: it is cheap, and it never rejects a pair the exact test would push, because the gap the pair keeps is
    // at least the plain one (linked tags are looked for separately) and the exact test's overlaps are no larger than these. The tag count when there is none.
    private int NextNear(int i, int from)
    {
        double xi = _x[i];
        double yi = _y[i];
        double gap = LayoutRules.TagGap;
        int    j = from;

        Vector256<double> centreX = Vector256.Create(xi);
        Vector256<double> centreY = Vector256.Create(yi);
        Vector256<double> halfWidth = Vector256.Create(_halfWidth[i]);
        Vector256<double> halfHeight = Vector256.Create(_halfHeight[i]);
        Vector256<double> vectorGap = Vector256.Create(gap);

        for (; j + Lanes <= _count; j += Lanes)
        {
            Vector256<double> reachX = halfWidth + Vector256.Create(_halfWidth.AsSpan(j, Lanes)) + vectorGap;
            Vector256<double> reachY = halfHeight + Vector256.Create(_halfHeight.AsSpan(j, Lanes)) + vectorGap;
            Vector256<double> near = Vector256.LessThan(Vector256.Abs(centreX - Vector256.Create(_x.AsSpan(j, Lanes))), reachX)
                                   & Vector256.LessThan(Vector256.Abs(centreY - Vector256.Create(_y.AsSpan(j, Lanes))), reachY);
            uint              mask = near.ExtractMostSignificantBits();

            if (mask != 0)
            {
                return j + BitOperations.TrailingZeroCount(mask);
            }
        }

        for (; j < _count; j++)
        {
            if (Math.Abs(xi - _x[j]) < _halfWidth[i] + _halfWidth[j] + gap && Math.Abs(yi - _y[j]) < _halfHeight[i] + _halfHeight[j] + gap)
            {
                return j;
            }
        }

        return _count;
    }
}
