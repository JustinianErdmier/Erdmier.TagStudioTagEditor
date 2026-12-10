namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>Draws the links of a scene, in graph coordinates. It keeps the mesh of the last frame, which a pan can draw again.</summary>
internal sealed class LinkPainter(GraphPalette palette)
{
    // How far past the visible area a link may reach and still show: an arrowhead's length, in screen pixels.
    private const double ReachInPixels = 12;

    // How far past the visible area the mesh goes, in screen pixels: how far a pan can go before it is built again.
    private const double MarginInPixels = 500;

    private Mesh?           _mesh;
    private GraphHighlight? _highlight;
    private double          _pixel;
    private Rect            _area;

    /// <summary>Draws the links that are in view.</summary>
    /// <param name="context">The drawing context, already transformed by the viewport.</param>
    /// <param name="links">The links: a new scene's come with a new highlight, so that the mesh is built again.</param>
    /// <param name="pens">The pens for the zoom.</param>
    /// <param name="highlight">What is selected and hovered.</param>
    /// <param name="visible">The visible area, in graph coordinates.</param>
    /// <param name="pixel">The size of a device pixel, in graph units.</param>
    public void Paint(DrawingContext context, IReadOnlyList<DrawnLink> links, DrawingPens pens, GraphHighlight highlight, Rect visible, double pixel)
    {
        bool sameZoom = pixel == _pixel;

        if (_mesh is null || highlight != _highlight || !sameZoom || !_area.Contains(visible))
        {
            _highlight = highlight;
            _pixel = pixel;

            // A zoom builds it again on every frame, so then the margin would be wasted.
            _area = sameZoom ? visible.Inflate(MarginInPixels / pens.Zoom) : visible;

            _mesh?.Release();
            _mesh = Build(links, pens, highlight, _area.Inflate(ReachInPixels / pens.Zoom), pixel);
        }

        context.Custom(new MeshDrawOperation(visible, _mesh.Share()));
    }

    private Mesh Build(IReadOnlyList<DrawnLink> links, DrawingPens pens, GraphHighlight highlight, Rect reach, double pixel)
    {
        MeshBuilder builder = new(pixel, reach);

        // Dashed lines need parts of their own, so they wait until the end.
        List<(DrawnLink Link, ImmutablePen Pen)> dashed = [];

        foreach (DrawnLink link in links)
        {
            if (!reach.Intersects(link.Bounds))
            {
                continue;
            }

            LinkState state = highlight.StateOf(link.Link);

            link.Prepare(pens.Zoom, palette.ShowsArrow(state));

            ImmutablePen pen = pens.Link(state, link.IsDisambiguating);

            if (link.IsDisambiguating)
            {
                dashed.Add((link, pen));
            }
            else
            {
                builder.AddLine(link.Line, pen);
            }

            if (link.Arrow is [ var tip, var left, var right ])
            {
                builder.AddTriangle(tip, left, right, palette.ArrowBrush(state));
            }
        }

        foreach ((DrawnLink link, ImmutablePen pen) in dashed)
        {
            builder.AddLine(link.Line, pen);
        }

        return builder.Build();
    }
}
