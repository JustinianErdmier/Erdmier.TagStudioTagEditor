namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Common;

/// <summary>The pixels a window painted, captured from the headless renderer.</summary>
public sealed class RenderedFrame
{
    private readonly byte[] _pixels;
    private readonly int _stride;

    private RenderedFrame(byte[] pixels, int width, int height, int stride)
    {
        _pixels = pixels;
        _stride = stride;
        Width = width;
        Height = height;
    }

    /// <summary>Gets the frame's width in pixels.</summary>
    public int Width { get; }

    /// <summary>Gets the frame's height in pixels.</summary>
    public int Height { get; }

    /// <summary>Gets the colour of the pixel at (<paramref name="x" />, <paramref name="y" />), from the top-left.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    public Color this[int x, int y]
    {
        get
        {
            int offset = y * _stride + x * 4;

            return Color.FromArgb(_pixels[offset + 3], _pixels[offset], _pixels[offset + 1], _pixels[offset + 2]);
        }
    }

    /// <summary>Captures what <paramref name="window" /> last rendered. The bitmap is <c>Rgba8888</c>.</summary>
    /// <param name="window">The shown window.</param>
    /// <returns>The captured frame.</returns>
    public static RenderedFrame Of(Window window)
    {
        using WriteableBitmap bitmap = window.CaptureRenderedFrame() ?? throw new InvalidOperationException("The window has rendered no frame yet; show it and run the dispatcher's jobs first.");
        using ILockedFramebuffer buffer = bitmap.Lock();

        byte[] pixels = new byte[buffer.RowBytes * buffer.Size.Height];

        Marshal.Copy(buffer.Address, pixels, 0, pixels.Length);

        return new RenderedFrame(pixels, buffer.Size.Width, buffer.Size.Height, buffer.RowBytes);
    }
}
