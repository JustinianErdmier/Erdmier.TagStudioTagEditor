namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>
/// The tags that have been moved since the last time the set was taken, one bit each. Overlap passes and line clearing both mark the moves they make. An overlap pass uses it to
/// skip a pair neither tag of which has moved since the previous pass started: such a pair was clear then and is clear now.
/// </summary>
/// <param name="count">The number of tags.</param>
internal sealed class MovedTags(int count)
{
    private readonly ulong[] _words = new ulong[(count + 63) >> 6];

    /// <summary>The number of 64-bit words a destination for <see cref="TakeInto" /> must have.</summary>
    public int WordCount => _words.Length;

    /// <summary>Notes that a tag has moved.</summary>
    /// <param name="tag">The tag's index.</param>
    public void Mark(int tag) => _words[tag >> 6] |= 1UL << (tag & 63);

    /// <summary>Copies the set to a destination and then empties it, so that it holds the moves made from now on.</summary>
    /// <param name="destination">Words to fill; <see cref="WordCount" /> of them.</param>
    public void TakeInto(ulong[] destination)
    {
        _words.CopyTo(destination, 0);
        Array.Clear(_words);
    }
}
