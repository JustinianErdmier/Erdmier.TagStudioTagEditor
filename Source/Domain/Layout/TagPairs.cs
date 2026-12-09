namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>Keys for sets of tag pairs.</summary>
internal static class TagPairs
{
    /// <summary>One number for an ordered pair of tag indexes.</summary>
    /// <param name="first">The first tag's index.</param>
    /// <param name="second">The second tag's index.</param>
    /// <returns>The key.</returns>
    public static long Key(int first, int second) => ((long) first << 32) | (uint) second;
}
