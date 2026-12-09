namespace Erdmier.TagStudioTagEditor.Domain.Search;

/// <summary>The outcome of a tag search (FR-14).</summary>
/// <remarks>The sets compare by reference, so <c>==</c> is not a content comparison.</remarks>
/// <param name="Matches">The tags whose name, display name, shorthand or an alias contains the query.</param>
/// <param name="ChildTags">The descendants of a match that are not matches themselves; empty unless child tags were asked for.</param>
public sealed record TagSearchResult(IReadOnlySet<int> Matches, IReadOnlySet<int> ChildTags);
