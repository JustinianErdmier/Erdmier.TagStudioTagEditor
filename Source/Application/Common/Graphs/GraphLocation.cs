namespace Erdmier.TagStudioTagEditor.Application.Common.Graphs;

/// <summary>Where a graph is stored. For the JSON file store, the full path of the file.</summary>
/// <param name="Path">The path of the graph file.</param>
public sealed record GraphLocation(string Path);