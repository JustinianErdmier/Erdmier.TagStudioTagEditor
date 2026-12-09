namespace Erdmier.TagStudioTagEditor.Domain.Tags;

/// <summary>The editor's values for a tag: the tag's fields less its ID, plus its parents and whether it excludes itself.</summary>
public sealed record TagDraft
{
    /// <summary>The name; required, and trimmed when applied.</summary>
    public required string Name { get; init; }

    /// <summary>The shorthand; empty when absent.</summary>
    public string Shorthand { get; init; } = "";

    /// <summary>The aliases.</summary>
    public IReadOnlyList<string> Aliases { get; init; } = [];

    /// <summary>Whether the tag is a category.</summary>
    public bool IsCategory { get; init; }

    /// <summary>Whether the tag hides its files from TagStudio searches.</summary>
    public bool IsHidden { get; init; }

    /// <summary>The ID of the disambiguating parent; cleared when it is not one of <see cref="ParentIds" />.</summary>
    public int? DisambiguationId { get; init; }

    /// <summary>The categories the tag opts out of, taken as given.</summary>
    public IReadOnlyList<int> ExclusionIds { get; init; } = [];

    /// <summary>The parent IDs, in order. The tag's own ID and duplicates are dropped.</summary>
    public IReadOnlyList<int> ParentIds { get; init; } = [];

    /// <summary>Whether the tag's own ID is added to <see cref="ExclusionIds" />.</summary>
    public bool ExcludesItself { get; init; }
}
