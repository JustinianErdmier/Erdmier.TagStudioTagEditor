namespace Erdmier.TagStudioTagEditor.Application.Features.Documents.OpenGraph;

/// <summary>Opens a graph, repairing what can be repaired.</summary>
/// <param name="Location">Where the graph is.</param>
public sealed record OpenGraphCommand(GraphLocation Location) : ICommand<ErrorOr<OpenedGraph>>;
