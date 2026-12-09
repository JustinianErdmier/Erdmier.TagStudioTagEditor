namespace Erdmier.TagStudioTagEditor.Application.Features.Documents.LoadDemoGraph;

/// <summary>Loads the demo graph from the <see cref="IDemoGraphSource" /> and logs a failure.</summary>
/// <param name="source">The demo graph source.</param>
/// <param name="logger">The log.</param>
public sealed class LoadDemoGraphHandler(IDemoGraphSource source, ILogger<LoadDemoGraphHandler> logger)
    : IQueryHandler<LoadDemoGraphQuery, ErrorOr<GraphDocument>>
{
    /// <inheritdoc />
    public async ValueTask<ErrorOr<GraphDocument>> Handle(LoadDemoGraphQuery query, CancellationToken cancellationToken)
    {
        ErrorOr<GraphDocument> result = await source.LoadAsync(cancellationToken);

        if (result.IsError)
        {
            logger.LogWarning("Loading the demo graph failed with {Code}", result.FirstError.Code);
        }

        return result;
    }
}
