using System.Text.Json.Serialization;

namespace Erdmier.TagStudioTagEditor.Infrastructure.GraphFiles;

/// <summary>A graph file as it is written (SDD §6.2). The parameter order is the property order in the file.</summary>
/// <param name="Format">The format name.</param>
/// <param name="Version">The format version.</param>
/// <param name="SavedAt">The save time, already formatted as UTC.</param>
/// <param name="Layout">The layout's name, or <c>null</c> to leave the property out.</param>
/// <param name="Tags">The tags.</param>
/// <param name="Edges">The links.</param>
internal sealed record GraphFileContent(string Format,
                                        int Version,
                                        string SavedAt,
                                        [ property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull) ] string? Layout,
                                        IReadOnlyList<GraphFileTag> Tags,
                                        IReadOnlyList<GraphFileLink> Edges);
