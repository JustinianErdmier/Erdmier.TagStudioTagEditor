namespace Erdmier.TagStudioTagEditor.Application.Features.Documents.LoadDemoGraph;

/// <summary>Loads the demo graph that ships with the application.</summary>
public sealed record LoadDemoGraphQuery : IQuery<ErrorOr<GraphDocument>>;
