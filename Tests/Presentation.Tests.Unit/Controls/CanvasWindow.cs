namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Controls;

/// <summary>Shows a <see cref="GraphCanvas" /> in a window of a known size and reads back what it painted.</summary>
internal sealed class CanvasWindow
{
    public const int Width = 400;
    public const int Height = 300;

    public static readonly Color Background = Color.Parse("#1A1A1E");
    public static readonly Color TagFill = Color.Parse("#2C2C32");

    private readonly Window _window;

    public CanvasWindow(GraphScene? scene, GraphViewport? viewport = null, int? selected = null, int? hovered = null)
    {
        Canvas = new GraphCanvas
        {
            Scene = scene,
            SelectedTagId = selected,
            HoveredTagId = hovered
        };

        if (viewport is { } given)
        {
            Canvas.Viewport = given;
        }

        _window = new Window { Width = Width, Height = Height, Content = Canvas };
        _window.Show();
    }

    public GraphCanvas Canvas { get; }

    public Window Window => _window;

    public RenderedFrame Frame()
    {
        Dispatcher.UIThread.RunJobs();

        return RenderedFrame.Of(_window);
    }

    public void Close() => _window.Close();

    /// <summary>Whether two colours are within <paramref name="tolerance" /> in every channel.</summary>
    public static bool Near(Color actual, Color expected, int tolerance = 3)
        => Math.Abs(actual.R - expected.R) <= tolerance && Math.Abs(actual.G - expected.G) <= tolerance && Math.Abs(actual.B - expected.B) <= tolerance;

    /// <summary>The colour that <paramref name="over" /> at <paramref name="opacity" /> makes on <paramref name="under" />.</summary>
    public static Color Blend(Color over, Color under, double opacity)
        => Color.FromRgb(
            (byte) Math.Round(over.R * opacity + under.R * (1 - opacity)),
            (byte) Math.Round(over.G * opacity + under.G * (1 - opacity)),
            (byte) Math.Round(over.B * opacity + under.B * (1 - opacity)));

    /// <summary>Whether any pixel of a frame differs from the same pixel of another.</summary>
    public static bool Differ(RenderedFrame a, RenderedFrame b)
    {
        for (int y = 0; y < a.Height; y++)
        {
            for (int x = 0; x < a.Width; x++)
            {
                if (a[ x, y ] != b[ x, y ])
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>The pixel in a square of <paramref name="reach" /> around <paramref name="point" /> with the highest score; the background if none is on the frame.</summary>
    public static Color Best(RenderedFrame frame, Point2 point, Func<Color, int> score, int reach = 2)
    {
        Color best = Background;
        int   bestScore = score(best);

        for (int y = (int) point.Y - reach; y <= (int) point.Y + reach; y++)
        {
            for (int x = (int) point.X - reach; x <= (int) point.X + reach; x++)
            {
                if (x >= 0 && y >= 0 && x < frame.Width && y < frame.Height && score(frame[ x, y ]) > bestScore)
                {
                    best = frame[ x, y ];
                    bestScore = score(best);
                }
            }
        }

        return best;
    }

    /// <summary>How blue a colour is, against the grey of everything else.</summary>
    public static int Blueness(Color colour) => colour.B - colour.R;

    /// <summary>How bright a colour is in red, as the greys have it.</summary>
    public static int Brightness(Color colour) => colour.R;
}
