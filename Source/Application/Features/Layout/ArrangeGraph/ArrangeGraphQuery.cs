namespace Erdmier.TagStudioTagEditor.Application.Features.Layout.ArrangeGraph;

/// <summary>Lays a graph out.</summary>
/// <param name="Request">What to place, and how.</param>
public sealed record ArrangeGraphQuery(LayoutRequest Request) : IQuery<ErrorOr<LayoutResult>>;
