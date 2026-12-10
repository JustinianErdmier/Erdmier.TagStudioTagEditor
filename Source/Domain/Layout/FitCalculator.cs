namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>Works out the zoom and pan that bring every tag into view (§8.7).</summary>
public static class FitCalculator
{
    private const double Padding = 32;
    private const double MarkerRoom = 12;
    private const double MinimumZoom = 0.5;
    private const double MaximumZoom = 3;
    private const double LegendMargin = 8;
    private const double LegendShrink = 0.95;
    private const int LegendTries = 20;

    /// <summary>
    /// Fits every tag, plus 12 px above for the category marker, into the visible canvas with 32 px of padding, then moves the tags out from under the legend by zooming out.
    /// </summary>
    /// <param name="request">The tags, their sizes, the visible canvas and, if any, the legend.</param>
    /// <returns>
    /// The view: zoom clamped to 50%–300% (a graph that does not fit at 50% is centred) and a pan that centres the box. With nothing to fit, zoom 1 and no pan.
    /// </returns>
    public static FittedView Fit(FitRequest request)
    {
        List<(Point2 Centre, NodeSize Size)> tags = [];

        foreach ((int id, Point2 centre) in request.Positions)
        {
            if (request.Sizes.TryGetValue(id, out NodeSize size))
            {
                tags.Add((centre, size));
            }
        }

        if (tags.Count == 0)
        {
            return new FittedView(Zoom: 1, PanX: 0, PanY: 0);
        }

        double minX = tags.Min(tag => tag.Centre.X - tag.Size.Width / 2);
        double maxX = tags.Max(tag => tag.Centre.X + tag.Size.Width / 2);
        double minY = tags.Min(tag => tag.Centre.Y - tag.Size.Height / 2 - MarkerRoom);
        double maxY = tags.Max(tag => tag.Centre.Y + tag.Size.Height / 2);

        double boxWidth = Math.Max(1, maxX - minX);
        double boxHeight = Math.Max(1, maxY - minY);
        double zoom = Math.Max(MinimumZoom, Math.Min(MaximumZoom, Math.Min((request.VisibleWidth - Padding * 2) / boxWidth, (request.VisibleHeight - Padding * 2) / boxHeight)));

        FittedView ViewAt(double z) => new(z, (request.VisibleWidth - boxWidth * z) / 2 - minX * z, (request.VisibleHeight - boxHeight * z) / 2 - minY * z);

        if (request.Legend is { } legend)
        {
            // Keep the tags out from under the legend: zoom out a little at a time until none overlap it.
            for (int tries = 0; tries < LegendTries && zoom > MinimumZoom; tries++)
            {
                if (!UnderLegend(tags, ViewAt(zoom), legend))
                {
                    break;
                }

                zoom = Math.Max(MinimumZoom, zoom * LegendShrink);
            }
        }

        return ViewAt(zoom);
    }

    // The tags' bare rectangles on the screen against the legend grown by the margin; the marker room does not count.
    private static bool UnderLegend(List<(Point2 Centre, NodeSize Size)> tags, FittedView view, CanvasBox legend)
    {
        double legendLeft = legend.Left - LegendMargin;
        double legendTop = legend.Top - LegendMargin;
        double legendRight = legend.Right + LegendMargin;
        double legendBottom = legend.Bottom + LegendMargin;

        foreach ((Point2 centre, NodeSize size) in tags)
        {
            double left = (centre.X - size.Width / 2) * view.Zoom + view.PanX;
            double right = (centre.X + size.Width / 2) * view.Zoom + view.PanX;
            double top = (centre.Y - size.Height / 2) * view.Zoom + view.PanY;
            double bottom = (centre.Y + size.Height / 2) * view.Zoom + view.PanY;

            if (right > legendLeft && left < legendRight && bottom > legendTop && top < legendBottom)
            {
                return true;
            }
        }

        return false;
    }
}
