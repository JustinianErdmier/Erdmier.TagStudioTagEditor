namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>What a layout is asked to place. A tag's position is its centre.</summary>
/// <param name="Graph">The graph to lay out.</param>
/// <param name="Sizes">The size of every tag, by ID. A tag without a size cannot be laid out.</param>
/// <param name="CanvasWidth">The canvas width in pixels. A side below 1 counts as 1.</param>
/// <param name="CanvasHeight">The canvas height in pixels. A side below 1 counts as 1.</param>
/// <param name="Kind">The layout to run.</param>
/// <param name="Previous">The positions of the last run, for a warm run; <c>null</c> for a fresh one.</param>
/// <param name="Affected">The tags free to move in a warm run; <c>null</c> for a fresh one.</param>
public sealed record LayoutRequest(
    TagGraph Graph,
    IReadOnlyDictionary<int, NodeSize> Sizes,
    double CanvasWidth,
    double CanvasHeight,
    LayoutKind Kind,
    IReadOnlyDictionary<int, Point2>? Previous = null,
    IReadOnlySet<int>? Affected = null);
