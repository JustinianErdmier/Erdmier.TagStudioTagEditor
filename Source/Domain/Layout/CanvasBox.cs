namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>A rectangle on the canvas, in screen pixels from the canvas's top left.</summary>
/// <param name="Left">The left edge.</param>
/// <param name="Top">The top edge.</param>
/// <param name="Right">The right edge.</param>
/// <param name="Bottom">The bottom edge.</param>
public readonly record struct CanvasBox(double Left, double Top, double Right, double Bottom);
