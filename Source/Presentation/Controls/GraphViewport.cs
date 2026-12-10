namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>Where the graph sits on the screen: <c>screen = graph × Zoom + Pan</c>.</summary>
/// <param name="Zoom">The scale; between <see cref="MinimumZoom" /> and <see cref="MaximumZoom" />.</param>
/// <param name="PanX">The screen position of the graph's x of 0.</param>
/// <param name="PanY">The screen position of the graph's y of 0.</param>
public readonly record struct GraphViewport(double Zoom, double PanX, double PanY)
{
    /// <summary>The smallest zoom.</summary>
    public const double MinimumZoom = 0.1;

    /// <summary>The largest zoom.</summary>
    public const double MaximumZoom = 3;

    /// <summary>The factor of one wheel notch towards the screen.</summary>
    public const double WheelIn = 1.08;

    /// <summary>The factor of one wheel notch away from the screen.</summary>
    public const double WheelOut = 0.92;

    /// <summary>The factor of the + button, which zooms about the centre of the canvas.</summary>
    public const double ButtonIn = 1.15;

    /// <summary>The factor of the − button, which zooms about the centre of the canvas.</summary>
    public const double ButtonOut = 0.85;

    /// <summary>Zoom of 1 and no pan.</summary>
    public static GraphViewport Default { get; } = new(1, 0, 0);

    /// <summary>The viewport of a fitted view.</summary>
    /// <param name="view">The view.</param>
    /// <returns>The viewport.</returns>
    public static GraphViewport From(FittedView view) => new(view.Zoom, view.PanX, view.PanY);

    /// <summary>Converts a graph point to a screen point.</summary>
    /// <param name="graph">The graph point.</param>
    /// <returns>The screen point.</returns>
    public Point2 ToScreen(Point2 graph) => new(graph.X * Zoom + PanX, graph.Y * Zoom + PanY);

    /// <summary>Converts a screen point to a graph point.</summary>
    /// <param name="screen">The screen point.</param>
    /// <returns>The graph point.</returns>
    public Point2 ToGraph(Point2 screen) => new((screen.X - PanX) / Zoom, (screen.Y - PanY) / Zoom);

    /// <summary>Zooms about a screen point, so the graph point under it stays put.</summary>
    /// <param name="factor">What to multiply the zoom by.</param>
    /// <param name="screenAnchor">The screen point to hold still.</param>
    /// <returns>The new viewport. The zoom is clamped to its limits; at a limit the viewport is returned unchanged.</returns>
    public GraphViewport ZoomedBy(double factor, Point2 screenAnchor)
    {
        double zoom = Math.Clamp(Zoom * factor, MinimumZoom, MaximumZoom);

        if (zoom == Zoom)
        {
            return this;
        }

        double scale = zoom / Zoom;

        return new GraphViewport(zoom, screenAnchor.X - (screenAnchor.X - PanX) * scale, screenAnchor.Y - (screenAnchor.Y - PanY) * scale);
    }

    /// <summary>Moves the graph across the screen.</summary>
    /// <param name="dx">The move to the right, in screen pixels.</param>
    /// <param name="dy">The move down, in screen pixels.</param>
    /// <returns>The new viewport.</returns>
    public GraphViewport PannedBy(double dx, double dy) => this with { PanX = PanX + dx, PanY = PanY + dy };
}
