namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>A zoom and pan: a point on the screen is its graph position × <see cref="Zoom" /> + the pan.</summary>
/// <param name="Zoom">The zoom, 1 being actual size.</param>
/// <param name="PanX">The horizontal offset in pixels.</param>
/// <param name="PanY">The vertical offset in pixels.</param>
public readonly record struct FittedView(double Zoom, double PanX, double PanY);
