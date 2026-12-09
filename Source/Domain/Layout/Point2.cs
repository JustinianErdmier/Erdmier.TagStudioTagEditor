namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>A point on the canvas, in pixels. The Y axis points down.</summary>
/// <param name="X">The distance from the left edge.</param>
/// <param name="Y">The distance from the top edge.</param>
public readonly record struct Point2(double X, double Y);
