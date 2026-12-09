namespace Erdmier.TagStudioTagEditor.Application.Features.Layout.ArrangeGraph;

/// <summary>Hands the request to the <see cref="ILayoutEngine" />. A cancelled run throws <see cref="OperationCanceledException" /> (SDD §4.8).</summary>
/// <param name="engine">The layout engine.</param>
public sealed class ArrangeGraphHandler(ILayoutEngine engine) : IQueryHandler<ArrangeGraphQuery, ErrorOr<LayoutResult>>
{
    /// <inheritdoc />
    public ValueTask<ErrorOr<LayoutResult>> Handle(ArrangeGraphQuery query, CancellationToken cancellationToken) =>
        ValueTask.FromResult<ErrorOr<LayoutResult>>(engine.Run(query.Request, cancellationToken));
}
