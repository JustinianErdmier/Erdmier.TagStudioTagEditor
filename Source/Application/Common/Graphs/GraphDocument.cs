namespace Erdmier.TagStudioTagEditor.Application.Common.Graphs;

/// <summary>A graph as a store reads or writes it.</summary>
/// <param name="Graph">The tags and links.</param>
/// <param name="Layout">The layout the file selects, or <c>null</c> to leave the current one alone.</param>
/// <param name="Preserved">What the store that made the document must write back unchanged; <c>null</c> for the JSON store.</param>
public sealed record GraphDocument(TagGraph Graph, LayoutKind? Layout, IPreservedData? Preserved = null);