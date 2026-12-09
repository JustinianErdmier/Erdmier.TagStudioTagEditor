namespace Erdmier.TagStudioTagEditor.Domain.Tags;

/// <summary>A tag. The list properties compare by reference, so compare fields rather than whole tags.</summary>
public sealed record Tag
{
    /// <summary>The highest ID reserved for TagStudio's built-in tags.</summary>
    public const int HighestBuiltInId = 998;

    /// <summary>The unique, non-negative ID.</summary>
    public required int Id { get; init; }

    /// <summary>The name; trimmed and non-empty once in a graph.</summary>
    public required string Name { get; init; }

    /// <summary>The shorthand; empty when absent.</summary>
    public string Shorthand { get; init; } = "";

    /// <summary>The aliases; trimmed, with empty entries dropped once in a graph.</summary>
    public IReadOnlyList<string> Aliases { get; init; } = [];

    /// <summary>Whether the tag is a category.</summary>
    public bool IsCategory { get; init; }

    /// <summary>Whether the tag hides its files from TagStudio searches.</summary>
    public bool IsHidden { get; init; }

    /// <summary>The ID of the parent whose shorthand or name is appended to the display name, if any.</summary>
    public int? DisambiguationId { get; init; }

    /// <summary>The categories the tag opts out of. May hold stale IDs and the tag's own ID.</summary>
    public IReadOnlyList<int> ExclusionIds { get; init; } = [];

    /// <summary>Whether the tag is one of TagStudio's built-in tags (IDs 0 to 998).</summary>
    public bool IsBuiltIn => Id <= HighestBuiltInId;

    /// <summary>A copy with trimmed text, no empty aliases, no duplicate exclusions and its own copies of both lists.</summary>
    internal Tag Normalised()
    {
        HashSet<int> seen = [];

        return this with
        {
            Name = Name.Trim(),
            Shorthand = Shorthand.Trim(),
            Aliases = Aliases.Select(alias => alias.Trim()).Where(alias => alias.Length > 0).ToArray(),
            ExclusionIds = ExclusionIds.Where(seen.Add).ToArray()
        };
    }
}
