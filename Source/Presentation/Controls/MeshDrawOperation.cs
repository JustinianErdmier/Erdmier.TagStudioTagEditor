using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;

using SkiaSharp;

namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>Draws a mesh straight through Skia, on the render thread.</summary>
/// <param name="bounds">The area to draw, in graph coordinates.</param>
/// <param name="mesh">The mesh, with a share for this to release.</param>
internal sealed class MeshDrawOperation(Rect bounds, Mesh mesh) : ICustomDrawOperation
{
    private const double DashShare = DrawingPens.LinkDashOn / (DrawingPens.LinkDashOn + DrawingPens.LinkDashOff);
    private const double HalfPixel = 0.5 / (DrawingPens.LinkDashOn + DrawingPens.LinkDashOff);

    // One dash and the gap after it, each end fading over a pixel. The GPU repeats it along a line, where a shape for every dash would take most of a second to build.
    private static readonly SKShader Dashes = SKShader.CreateLinearGradient(
        new SKPoint(0, 0),
        new SKPoint(1, 0),
        [ SKColors.White.WithAlpha(128), SKColors.White, SKColors.White, SKColors.White.WithAlpha(0), SKColors.White.WithAlpha(0), SKColors.White.WithAlpha(128) ],
        [ 0, (float) HalfPixel, (float) (DashShare - HalfPixel), (float) (DashShare + HalfPixel), (float) (1 - HalfPixel), 1 ],
        SKShaderTileMode.Repeat);

    /// <inheritdoc />
    public Rect Bounds => bounds;

    /// <inheritdoc />
    public bool HitTest(Point p) => false;

    /// <inheritdoc />
    public void Render(ImmediateDrawingContext context)
    {
        if (context.TryGetFeature<ISkiaSharpApiLeaseFeature>() is not { } skia)
        {
            throw new InvalidOperationException("The graph is drawn with Skia, and this renderer does not use it.");
        }

        using ISkiaSharpApiLease lease = skia.Lease();
        using SKPaint paint = new();

        // Multiplied by the mesh's own colours, so white at the canvas's opacity.
        paint.Color = SKColors.White.WithAlpha((byte) Math.Round(255 * lease.CurrentOpacity));

        foreach ((SKVertices vertices, bool dashed) in mesh.Parts)
        {
            paint.Shader = dashed ? Dashes : null;
            lease.SkCanvas.DrawVertices(vertices, SKBlendMode.Modulate, paint);
        }
    }

    /// <inheritdoc />
    public bool Equals(ICustomDrawOperation? other) => ReferenceEquals(this, other);

    /// <inheritdoc />
    public void Dispose() => mesh.Release();
}
