using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;

using SkiaSharp;

namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>Draws a mesh straight through Skia, on the render thread.</summary>
/// <param name="bounds">The area to draw, in graph coordinates.</param>
/// <param name="mesh">The mesh, with a share for this to release.</param>
internal sealed class MeshDrawOperation(Rect bounds, Mesh mesh) : ICustomDrawOperation
{
    /// <inheritdoc />
    public Rect Bounds => bounds;

    /// <inheritdoc />
    public bool HitTest(Point p) => false;

    /// <inheritdoc />
    public void Render(ImmediateDrawingContext context)
    {
        if (context.TryGetFeature<ISkiaSharpApiLeaseFeature>() is not { } skia)
        {
            return;
        }

        using ISkiaSharpApiLease lease = skia.Lease();
        using SKPaint paint = new();

        // Multiplied by the mesh's own colours, so white at the canvas's opacity.
        paint.Color = SKColors.White.WithAlpha((byte) Math.Round(255 * lease.CurrentOpacity));

        foreach (SKVertices part in mesh.Parts)
        {
            lease.SkCanvas.DrawVertices(part, SKBlendMode.Modulate, paint);
        }
    }

    /// <inheritdoc />
    public bool Equals(ICustomDrawOperation? other) => ReferenceEquals(this, other);

    /// <inheritdoc />
    public void Dispose() => mesh.Release();
}
