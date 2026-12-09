using System.Numerics;
using System.Runtime.Intrinsics;

namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>
/// The tags that have moved since the previous overlap pass started, kept in index order with a packed copy of each one's centre and half-size, so that a tag that has not moved
/// can be checked against them four at a time. A pass that moves a tag adds it, and updates its copy; the copies are always where the tags are.
/// </summary>
internal sealed class RecentTags
{
    private const int Lanes = 4;

    private readonly int      _tagCount;
    private readonly double[] _x;
    private readonly double[] _y;
    private readonly double[] _halfWidth;
    private readonly double[] _halfHeight;
    private readonly ulong[]  _bits;

    private readonly int[]    _index;
    private readonly double[] _copyX;
    private readonly double[] _copyY;
    private readonly double[] _copyHalfWidth;
    private readonly double[] _copyHalfHeight;

    /// <summary>Makes an empty set over the arrays of a run.</summary>
    /// <param name="x">The centres' X, by tag; shared with the run.</param>
    /// <param name="y">The centres' Y, by tag; shared with the run.</param>
    /// <param name="halfWidth">Half of each tag's width.</param>
    /// <param name="halfHeight">Half of each tag's height.</param>
    /// <param name="wordCount">The words of a <see cref="MovedTags" /> set for these tags.</param>
    public RecentTags(double[] x, double[] y, double[] halfWidth, double[] halfHeight, int wordCount)
    {
        _tagCount = x.Length;
        _x = x;
        _y = y;
        _halfWidth = halfWidth;
        _halfHeight = halfHeight;
        _bits = new ulong[wordCount];

        // A whole vector can be read at the end of the list: the places after it hold a tag that is never near.
        _index = new int[_tagCount + Lanes];
        _copyX = new double[_tagCount + Lanes];
        _copyY = new double[_tagCount + Lanes];
        _copyHalfWidth = new double[_tagCount + Lanes];
        _copyHalfHeight = new double[_tagCount + Lanes];
    }

    /// <summary>The number of tags in the set.</summary>
    public int Count { get; private set; }

    /// <summary>Makes the set the tags moved since it was last made, and starts noting moves for the next pass.</summary>
    /// <param name="moved">The moves noted so far.</param>
    /// <param name="keepList">Whether the packed list is wanted; without it the set is only a bit for each tag.</param>
    public void Begin(MovedTags moved, bool keepList)
    {
        moved.TakeInto(_bits);

        Count = 0;

        if (keepList)
        {
            for (int word = 0; word < _bits.Length; word++)
            {
                ulong bits = _bits[word];

                while (bits != 0)
                {
                    int tag = (word << 6) + BitOperations.TrailingZeroCount(bits);

                    Store(Count++, tag);

                    bits &= bits - 1;
                }
            }

            Seal();
        }
    }

    /// <summary>Whether a tag is in the set.</summary>
    /// <param name="tag">The tag's index.</param>
    /// <returns><c>true</c> if it is.</returns>
    public bool Contains(int tag) => (_bits[ tag >> 6 ] & (1UL << (tag & 63))) != 0;

    /// <summary>Adds a tag that has just moved, or updates the copy of one that is in the set already.</summary>
    /// <param name="tag">The tag's index.</param>
    public void Moved(int tag)
    {
        int slot = FirstFrom(tag);

        if (Contains(tag))
        {
            Store(slot, tag);

            return;
        }

        _bits[ tag >> 6 ] |= 1UL << (tag & 63);

        // Room for one more in index order: those after it move up one place.
        Array.Copy(_index, slot, _index, slot + 1, Count - slot);
        Array.Copy(_copyX, slot, _copyX, slot + 1, Count - slot);
        Array.Copy(_copyY, slot, _copyY, slot + 1, Count - slot);
        Array.Copy(_copyHalfWidth, slot, _copyHalfWidth, slot + 1, Count - slot);
        Array.Copy(_copyHalfHeight, slot, _copyHalfHeight, slot + 1, Count - slot);

        Count++;

        Store(slot, tag);
        Seal();
    }

    /// <summary>The place in the list of the first tag with an index above a given one.</summary>
    /// <param name="tag">The index.</param>
    /// <returns>The place; <see cref="Count" /> if there is none.</returns>
    public int FirstAfter(int tag) => FirstFrom(tag + 1);

    /// <summary>The tag at a place in the list.</summary>
    /// <param name="slot">The place.</param>
    /// <returns>The tag's index.</returns>
    public int TagAt(int slot) => _index[slot];

    /// <summary>
    /// The first place from a given one whose tag may be pushed against a tag, going by the tags' boxes grown by a gap. It is cheap, and it never rejects a tag the exact test
    /// would push, because the exact test's overlaps are no larger than the ones this looks at.
    /// </summary>
    /// <param name="from">The place to start at.</param>
    /// <param name="tag">The tag.</param>
    /// <param name="gap">The widest gap the tag keeps from any of those in the list.</param>
    /// <returns>The place; <see cref="Count" /> if there is none.</returns>
    public int NextNear(int from, int tag, double gap)
    {
        double            tagX = _x[tag];
        double            tagY = _y[tag];
        Vector256<double> centreX = Vector256.Create(tagX);
        Vector256<double> centreY = Vector256.Create(tagY);
        Vector256<double> halfWidth = Vector256.Create(_halfWidth[tag]);
        Vector256<double> halfHeight = Vector256.Create(_halfHeight[tag]);
        Vector256<double> vectorGap = Vector256.Create(gap);

        for (int slot = from; slot < Count; slot += Lanes)
        {
            Vector256<double> limitX = halfWidth + Vector256.Create(_copyHalfWidth.AsSpan(slot, Lanes)) + vectorGap;
            Vector256<double> limitY = halfHeight + Vector256.Create(_copyHalfHeight.AsSpan(slot, Lanes)) + vectorGap;
            Vector256<double> near = Vector256.LessThan(Vector256.Abs(centreX - Vector256.Create(_copyX.AsSpan(slot, Lanes))), limitX)
                                   & Vector256.LessThan(Vector256.Abs(centreY - Vector256.Create(_copyY.AsSpan(slot, Lanes))), limitY);
            uint              mask = near.ExtractMostSignificantBits();

            if (mask != 0)
            {
                return slot + BitOperations.TrailingZeroCount(mask);
            }
        }

        return Count;
    }

    // The place of the first tag in the list with an index of at least a given one.
    private int FirstFrom(int tag)
    {
        int low = 0;
        int high = Count;

        while (low < high)
        {
            int middle = (low + high) >> 1;

            if (_index[middle] < tag)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    private void Store(int slot, int tag)
    {
        _index[slot] = tag;
        _copyX[slot] = _x[tag];
        _copyY[slot] = _y[tag];
        _copyHalfWidth[slot] = _halfWidth[tag];
        _copyHalfHeight[slot] = _halfHeight[tag];
    }

    // The places after the list, which a vector may reach, hold a tag that is never near anything.
    private void Seal()
    {
        for (int slot = Count; slot < Count + Lanes; slot++)
        {
            _index[slot] = _tagCount;
            _copyX[slot] = double.PositiveInfinity;
            _copyY[slot] = double.PositiveInfinity;
            _copyHalfWidth[slot] = 0;
            _copyHalfHeight[slot] = 0;
        }
    }
}
