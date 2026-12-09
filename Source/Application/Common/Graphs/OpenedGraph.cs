namespace Erdmier.TagStudioTagEditor.Application.Common.Graphs;

/// <summary>A graph that was opened, and what was repaired on the way.</summary>
/// <param name="Document">The graph.</param>
/// <param name="Repairs">The repairs, each listed once, in the order they were found.</param>
public sealed record OpenedGraph(GraphDocument Document, IReadOnlyList<GraphRepair> Repairs);