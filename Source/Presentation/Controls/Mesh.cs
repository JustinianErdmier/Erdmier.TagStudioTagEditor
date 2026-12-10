using SkiaSharp;

namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>
///     Coloured triangles in Skia's memory. Whoever keeps or draws a mesh shares it: the UI thread makes one and the render thread may still be drawing it when the next takes its
///     place, so the last to let go frees it.
/// </summary>
/// <param name="parts">The triangles, in drawing order.</param>
internal sealed class Mesh(IReadOnlyList<SKVertices> parts)
{
    private int _holders = 1;

    /// <summary>The triangles, in drawing order.</summary>
    public IReadOnlyList<SKVertices> Parts => parts;

    /// <summary>Takes a share of the mesh. Its maker already has one.</summary>
    /// <returns>The mesh.</returns>
    public Mesh Share()
    {
        Interlocked.Increment(ref _holders);

        return this;
    }

    /// <summary>Gives up a share of the mesh.</summary>
    public void Release()
    {
        if (Interlocked.Decrement(ref _holders) > 0)
        {
            return;
        }

        foreach (SKVertices part in parts)
        {
            part.Dispose();
        }
    }
}
