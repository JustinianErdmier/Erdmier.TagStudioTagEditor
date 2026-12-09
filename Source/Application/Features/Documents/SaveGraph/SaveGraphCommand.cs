namespace Erdmier.TagStudioTagEditor.Application.Features.Documents.SaveGraph;

/// <summary>Saves a graph.</summary>
/// <param name="Document">The graph to save.</param>
/// <param name="Location">Where to save it.</param>
public sealed record SaveGraphCommand(GraphDocument Document, GraphLocation Location) : ICommand<ErrorOr<Success>>;
