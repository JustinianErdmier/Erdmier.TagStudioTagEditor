namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>Draws the links of a scene, in graph coordinates.</summary>
internal sealed class LinkPainter(GraphPalette palette)
{
    // How far past the visible area a link may reach and still show: an arrowhead's length, in screen pixels.
    private const double ReachInPixels = 12;

    /// <summary>Draws the links that are in view.</summary>
    /// <param name="context">The drawing context, already transformed by the viewport.</param>
    /// <param name="links">The links.</param>
    /// <param name="pens">The pens for the zoom.</param>
    /// <param name="highlight">What is selected and hovered.</param>
    /// <param name="visible">The visible area, in graph coordinates.</param>
    public void Paint(DrawingContext context, IReadOnlyList<DrawnLink> links, DrawingPens pens, GraphHighlight highlight, Rect visible)
    {
        Rect reach = visible.Inflate(ReachInPixels / pens.Zoom);

        foreach (DrawnLink link in links)
        {
            if (!reach.Intersects(link.Bounds))
            {
                continue;
            }

            LinkState state = highlight.StateOf(link.Link);

            link.Prepare(pens.Zoom, palette.ShowsArrow(state));

            if (link.Line is { } line)
            {
                context.DrawGeometry(null, pens.Link(state, link.IsDisambiguating), line);
            }

            if (link.Arrow is { } arrow)
            {
                context.DrawGeometry(palette.ArrowBrush(state), null, arrow);
            }
        }
    }
}
