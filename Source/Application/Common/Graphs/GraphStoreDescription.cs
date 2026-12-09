namespace Erdmier.TagStudioTagEditor.Application.Common.Graphs;

/// <summary>What a store is called and how its files are picked.</summary>
/// <param name="Kind">The kind of store, for example <c>json</c>.</param>
/// <param name="FilePattern">The file-picker filter, for example <c>*.json</c>.</param>
/// <param name="DefaultFileName">The file name a Save As dialogue starts with.</param>
public sealed record GraphStoreDescription(string Kind, string FilePattern, string DefaultFileName);