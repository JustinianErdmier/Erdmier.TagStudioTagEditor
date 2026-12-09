namespace Erdmier.TagStudioTagEditor.Application.Features.Documents.OpenGraph;

/// <summary>Opens a graph through the <see cref="IGraphStore" /> and logs the outcome, never a tag's name.</summary>
/// <param name="store">The graph store.</param>
/// <param name="logger">The log.</param>
public sealed class OpenGraphHandler(IGraphStore store, ILogger<OpenGraphHandler> logger) : ICommandHandler<OpenGraphCommand, ErrorOr<OpenedGraph>>
{
    /// <inheritdoc />
    public async ValueTask<ErrorOr<OpenedGraph>> Handle(OpenGraphCommand command, CancellationToken cancellationToken)
    {
        ErrorOr<OpenedGraph> result = await store.LoadAsync(command.Location, cancellationToken);

        if (result.IsError)
        {
            logger.LogWarning("Opening a graph failed with {Code}, reason {Reason}", result.FirstError.Code, result.FirstError.ReasonOrNull());

            return result;
        }

        OpenedGraph opened = result.Value;

        logger.LogInformation("Opened a graph with {TagCount} tags and {LinkCount} links", opened.Document.Graph.Tags.Count, opened.Document.Graph.Links.Count);

        foreach (IGrouping<GraphRepairKind, GraphRepair> kind in opened.Repairs.GroupBy(repair => repair.Kind).OrderBy(group => group.Key))
        {
            logger.LogWarning("Repaired a graph while opening it: {Kind} {Count} times", kind.Key, kind.Count());
        }

        return result;
    }
}