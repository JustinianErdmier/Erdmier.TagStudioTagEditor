using System.Numerics;
using System.Runtime.Intrinsics;

namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>
/// One overlap pass in the prototype's order: each tag in turn, against every tag after it, at the positions they have at that moment. Which pairs may be close enough to push is
/// one bit a pair. In the final settle the bits are held, worked out from where each tag was when it was last <em>anchored</em>, with room for both to drift. A tag is anchored
/// again as soon as it has drifted further, so the bits never miss a pair the exact test would push, and setting them again is rare. A pair neither tag of which has moved since
/// the previous pass started was clear then and is clear now, so it is skipped. Before the settle nothing is held: each tag's bits are worked out on the spot from where the tags
/// are now, with no room to drift, and a push anchors the tags it moved where they now are. The floating-point expressions keep the prototype's operator order; do not tidy them.
/// </summary>
internal sealed class OverlapPass
{
    private const double OverlapShare = 0.52;
    private const double SettleTolerance = 0.01;
    private const int    Lanes = 4;
    private const int    BitsPerWord = 64;

    // How far a tag may drift from its anchor, either way, before it is anchored again; and the room that leaves between two tags, with a pixel over for rounding.
    private const double Drift = 12;
    private const double DriftRoom = 2 * Drift + 1;

    private readonly int       _count;
    private readonly int       _words;
    private readonly double[]  _x;
    private readonly double[]  _y;
    private readonly MovedTags _moved;

    // Padded to a whole number of words, so that a row of bits is worked out in whole vectors.
    private readonly double[] _anchorX;
    private readonly double[] _anchorY;
    private readonly double[] _halfWidth;
    private readonly double[] _halfHeight;

    // A row of words for each tag: the tags that may be near it, the tags linked to it; and one row of the tags that have moved since the previous pass started.
    private readonly ulong[] _near;
    private readonly ulong[] _linked;
    private readonly ulong[] _recent;

    /// <summary>Sets a pass up on the arrays of a run.</summary>
    /// <param name="x">The centres' X, by tag; shared with the run.</param>
    /// <param name="y">The centres' Y, by tag; shared with the run.</param>
    /// <param name="width">The tags' widths.</param>
    /// <param name="height">The tags' heights.</param>
    /// <param name="edgeChild">Each link's child, as a tag index.</param>
    /// <param name="edgeParent">Each link's parent, as a tag index.</param>
    /// <param name="moved">Where moves are noted; shared with line clearing.</param>
    public OverlapPass(double[] x, double[] y, double[] width, double[] height, int[] edgeChild, int[] edgeParent, MovedTags moved)
    {
        _count = x.Length;
        _words = moved.WordCount;
        _x = x;
        _y = y;
        _moved = moved;

        int padded = _words * BitsPerWord;

        _anchorX = new double[padded];
        _anchorY = new double[padded];
        _halfWidth = new double[padded];
        _halfHeight = new double[padded];
        _near = new ulong[_count * _words];
        _linked = new ulong[_count * _words];
        _recent = new ulong[_words];

        for (int i = 0; i < _count; i++)
        {
            // Halving is exact, so these are the same numbers as width / 2 in the prototype's expressions.
            _halfWidth[i] = width[i] / 2;
            _halfHeight[i] = height[i] / 2;
        }

        for (int e = 0; e < edgeChild.Length; e++)
        {
            Set(_linked.AsSpan(edgeChild[e] * _words, _words), edgeParent[e]);
            Set(_linked.AsSpan(edgeParent[e] * _words, _words), edgeChild[e]);
        }
    }

    /// <summary>Runs one pass.</summary>
    /// <param name="settle">Whether this is a pass of the final settle: pairs are pushed fully apart, and a gap under 0.01 px is left alone.</param>
    /// <param name="skipUnmovedPairs">Whether to skip a pair neither tag of which has moved since the previous pass started; only in the settle, and not in its first pass.</param>
    /// <returns>Whether any pair was pushed.</returns>
    public bool Run(bool settle, bool skipUnmovedPairs)
    {
        // What moved since the previous pass started; from here on, moves are noted for the next pass too.
        _moved.TakeInto(_recent);

        if (skipUnmovedPairs)
        {
            for (int i = 0; i < _count; i++)
            {
                AnchorIfDrifted(i);
            }
        }
        else
        {
            _x.CopyTo(_anchorX, 0);
            _y.CopyTo(_anchorY, 0);

            for (int i = 0; settle && i < _count; i++)
            {
                Anchor(i);
            }
        }

        bool moved = false;

        for (int i = 0; i < _count; i++)
        {
            // A tag that has moved is checked against all those near it; one that has not, only against those that have.
            bool every = !skipUnmovedPairs || Has(_recent, i);

            for (int word = i >> 6; word < _words; word++)
            {
                ulong after = word == i >> 6 ? After(i) : ulong.MaxValue;

                while (true)
                {
                    // Read again each time, because a push can change them.
                    ulong bits = (settle ? _near[i * _words + word] : WordOfNear(i, word, 0)) & after;

                    if (!every)
                    {
                        bits &= _recent[word];
                    }

                    if (bits == 0)
                    {
                        break;
                    }

                    int j = (word << 6) + BitOperations.TrailingZeroCount(bits);

                    if (Push(i, j, settle))
                    {
                        Follow(i, settle);
                        Follow(j, settle);

                        moved = true;
                        every = true;
                    }

                    after = After(j);
                }
            }
        }

        return moved;
    }

    // Notes that a tag has been pushed. Before the settle every push moves the anchor too, so that a tag's neighbours are found from where the tags are.
    private void Follow(int tag, bool settle)
    {
        _moved.Mark(tag);
        Set(_recent, tag);

        if (settle)
        {
            AnchorIfDrifted(tag);
        }
        else
        {
            _anchorX[tag] = _x[tag];
            _anchorY[tag] = _y[tag];
        }
    }

    // The bits of a word that are for tags after this one.
    private static ulong After(int tag) => ulong.MaxValue << (tag & 63) << 1;

    private static bool Has(ReadOnlySpan<ulong> row, int tag) => (row[tag >> 6] & (1UL << tag)) != 0;

    private static void Set(Span<ulong> row, int tag) => row[tag >> 6] |= 1UL << tag;

    // The prototype's test of one pair, with its push.
    private bool Push(int i, int j, bool settle)
    {
        double tolerance = settle ? SettleTolerance : 0;
        double dx = _x[i] - _x[j];
        double dy = _y[i] - _y[j];
        double pad = Has(_linked.AsSpan(i * _words, _words), j) ? LayoutRules.LinkedGap : LayoutRules.TagGap;
        double ox = _halfWidth[i] + _halfWidth[j] + pad - Math.Abs(dx);
        double oy = _halfHeight[i] + _halfHeight[j] + pad - Math.Abs(dy);

        // Written this way round so that not-a-number is left alone, as in the prototype.
        if (!(ox > tolerance && oy > tolerance))
        {
            return false;
        }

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

        return true;
    }

    private void AnchorIfDrifted(int tag)
    {
        if (!(Math.Abs(_x[tag] - _anchorX[tag]) <= Drift && Math.Abs(_y[tag] - _anchorY[tag]) <= Drift))
        {
            Anchor(tag);
        }
    }

    // Anchors a tag where it is, and sets its bit against every other tag again.
    private void Anchor(int tag)
    {
        _anchorX[tag] = _x[tag];
        _anchorY[tag] = _y[tag];

        ulong tagBit = 1UL << tag;

        for (int word = 0; word < _words; word++)
        {
            int   slot = tag * _words + word;
            ulong near = WordOfNear(tag, word, DriftRoom);

            // Only the bits that change need setting in the other tags' rows.
            for (ulong changed = near ^ _near[slot]; changed != 0; changed &= changed - 1)
            {
                _near[((word << 6) + BitOperations.TrailingZeroCount(changed)) * _words + (tag >> 6)] ^= tagBit;
            }

            _near[slot] = near;
        }
    }

    // One word of the tags that may be near a tag, going by their anchors. The bits of the padding are never set.
    private ulong WordOfNear(int tag, int word, double room)
    {
        Vector256<double> centreX = Vector256.Create(_anchorX[tag]);
        Vector256<double> centreY = Vector256.Create(_anchorY[tag]);
        Vector256<double> reachX = Vector256.Create(_halfWidth[tag]);
        Vector256<double> reachY = Vector256.Create(_halfHeight[tag]);
        Vector256<double> gap = Vector256.Create(LayoutRules.TagGap + room);
        ulong             far = 0;

        ReadOnlySpan<double> x = _anchorX.AsSpan(word << 6, BitsPerWord);
        ReadOnlySpan<double> y = _anchorY.AsSpan(word << 6, BitsPerWord);
        ReadOnlySpan<double> w = _halfWidth.AsSpan(word << 6, BitsPerWord);
        ReadOnlySpan<double> h = _halfHeight.AsSpan(word << 6, BitsPerWord);

        for (int bit = 0; bit < BitsPerWord; bit += Lanes)
        {
            Vector256<double> apartX = Vector256.GreaterThanOrEqual(Vector256.Abs(centreX - Vector256.Create(x.Slice(bit, Lanes))),
                                                                    reachX + Vector256.Create(w.Slice(bit, Lanes)) + gap);
            Vector256<double> apartY = Vector256.GreaterThanOrEqual(Vector256.Abs(centreY - Vector256.Create(y.Slice(bit, Lanes))),
                                                                    reachY + Vector256.Create(h.Slice(bit, Lanes)) + gap);
            Vector256<double> apart = apartX | apartY;

            far |= (ulong) apart.ExtractMostSignificantBits() << bit;
        }

        ulong near = ~far | _linked[tag * _words + word];

        return word == _words - 1 && (_count & 63) != 0 ? near & ((1UL << _count) - 1) : near;
    }
}
