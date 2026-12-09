namespace Erdmier.TagStudioTagEditor.Infrastructure.GraphFiles;

/// <summary>A tag as the graph file writes it (SDD §6.2). The parameter order is the property order in the file.</summary>
/// <param name="Id">The ID.</param>
/// <param name="Name">The name.</param>
/// <param name="Shorthand">The shorthand.</param>
/// <param name="Aliases">The aliases.</param>
/// <param name="IsCategory">Whether the tag is a category.</param>
/// <param name="IsHidden">Whether the tag is hidden.</param>
/// <param name="DisambiguationId">The disambiguation parent's ID, written as <c>null</c> when absent.</param>
/// <param name="ExclusionIds">The exclusion IDs.</param>
internal sealed record GraphFileTag(int Id,
                                    string Name,
                                    string Shorthand,
                                    IReadOnlyList<string> Aliases,
                                    bool IsCategory,
                                    bool IsHidden,
                                    int? DisambiguationId,
                                    IReadOnlyList<int> ExclusionIds);
