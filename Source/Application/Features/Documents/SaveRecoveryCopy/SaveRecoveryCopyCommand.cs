namespace Erdmier.TagStudioTagEditor.Application.Features.Documents.SaveRecoveryCopy;

/// <summary>Saves a graph to the recovery folder, to rescue it from an unexpected failure.</summary>
/// <param name="Document">The graph to rescue.</param>
public sealed record SaveRecoveryCopyCommand(GraphDocument Document) : ICommand<ErrorOr<string>>;
