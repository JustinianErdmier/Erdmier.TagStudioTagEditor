namespace Erdmier.TagStudioTagEditor.Application.Features.Documents.SaveGraph;

/// <summary>Saves a graph through the <see cref="IGraphStore" /> and logs the outcome.</summary>
/// <param name="store">The graph store.</param>
/// <param name="logger">The log.</param>
public sealed class SaveGraphHandler(IGraphStore store, ILogger<SaveGraphHandler> logger) : ICommandHandler<SaveGraphCommand, ErrorOr<Success>>
{
    /// <inheritdoc />
    public async ValueTask<ErrorOr<Success>> Handle(SaveGraphCommand command, CancellationToken cancellationToken)
    {
        ErrorOr<Success> result = await store.SaveAsync(command.Document, command.Location, cancellationToken);

        if (result.IsError)
        {
            logger.LogWarning("Saving a graph failed with {Code}, reason {Reason}", result.FirstError.Code, result.FirstError.ReasonOrNull());

            return result;
        }

        logger.LogInformation("Saved a graph with {TagCount} tags and {LinkCount} links", command.Document.Graph.Tags.Count, command.Document.Graph.Links.Count);

        return result;
    }
}