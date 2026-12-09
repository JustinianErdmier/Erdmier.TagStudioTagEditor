namespace Erdmier.TagStudioTagEditor.Application.Features.Layout.ArrangeGraph;

/// <summary>
/// Hands the request to the <see cref="ILayoutEngine" /> and logs the kind, size and duration of each finished layout, never a name (SDD §11.2). A cancelled run throws
/// <see cref="OperationCanceledException" /> and logs nothing (SDD §4.8).
/// </summary>
/// <param name="engine">The layout engine.</param>
/// <param name="timeProvider">The clock that times the run.</param>
/// <param name="logger">The logger.</param>
public sealed class ArrangeGraphHandler(ILayoutEngine engine, TimeProvider timeProvider, ILogger<ArrangeGraphHandler> logger)
    : IQueryHandler<ArrangeGraphQuery, ErrorOr<LayoutResult>>
{
    /// <inheritdoc />
    public ValueTask<ErrorOr<LayoutResult>> Handle(ArrangeGraphQuery query, CancellationToken cancellationToken)
    {
        long started = timeProvider.GetTimestamp();

        LayoutResult result = engine.Run(query.Request, cancellationToken);

        logger.LogInformation("Arranged a {Kind} layout of {TagCount} tags and {LinkCount} links in {ElapsedMilliseconds} ms",
                              query.Request.Kind.Name,
                              query.Request.Graph.Tags.Count,
                              query.Request.Graph.Links.Count,
                              (long) timeProvider.GetElapsedTime(started).TotalMilliseconds);

        return ValueTask.FromResult<ErrorOr<LayoutResult>>(result);
    }
}
