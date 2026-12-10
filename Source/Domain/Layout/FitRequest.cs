namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>What <see cref="FitCalculator" /> is asked to bring into view.</summary>
/// <param name="Positions">The centre of every tag to fit, by ID. The caller leaves out any tags not to fit. A position with no size is ignored.</param>
/// <param name="Sizes">The size of every tag, by ID.</param>
/// <param name="VisibleWidth">The width of the visible canvas in pixels; the caller leaves out the sidebar's width.</param>
/// <param name="VisibleHeight">The height of the visible canvas in pixels.</param>
/// <param name="Legend">Where the legend sits on the screen, if tags are to stay clear of it.</param>
public sealed record FitRequest(
    IReadOnlyDictionary<int, Point2> Positions,
    IReadOnlyDictionary<int, NodeSize> Sizes,
    double VisibleWidth,
    double VisibleHeight,
    CanvasBox? Legend = null);
