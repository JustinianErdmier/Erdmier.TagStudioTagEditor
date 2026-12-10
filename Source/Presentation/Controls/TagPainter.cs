namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>Draws the tags of a scene, in graph coordinates.</summary>
internal sealed class TagPainter(GraphPalette palette)
{
    private const double DimmedOpacity = 0.15;

    // Below this size on the screen a label cannot be read, so it is not drawn.
    private const double SmallestLabel = 4;

    /// <summary>Draws the tags that are in view: the dimmed ones first, as one group, then the rest in order.</summary>
    /// <param name="context">The drawing context, already transformed by the viewport.</param>
    /// <param name="tags">The tags.</param>
    /// <param name="pens">The pens for the zoom.</param>
    /// <param name="highlight">What is selected and hovered.</param>
    /// <param name="visible">The visible area, in graph coordinates.</param>
    public void Paint(DrawingContext context, IReadOnlyList<DrawnTag> tags, DrawingPens pens, GraphHighlight highlight, Rect visible)
    {
        if (highlight.SelectedId is not null)
        {
            // One opacity layer for the lot, rather than one per tag. Layouts keep tags apart, so drawing them out of order shows no overlap wrongly.
            using (context.PushOpacity(DimmedOpacity))
            {
                foreach (DrawnTag tag in tags)
                {
                    if (highlight.IsDimmed(tag.Id) && visible.Intersects(tag.Reach))
                    {
                        Paint(context, tag, pens, highlight);
                    }
                }
            }
        }

        foreach (DrawnTag tag in tags)
        {
            if (!highlight.IsDimmed(tag.Id) && visible.Intersects(tag.Reach))
            {
                Paint(context, tag, pens, highlight);
            }
        }
    }

    private void Paint(DrawingContext context, DrawnTag tag, DrawingPens pens, GraphHighlight highlight)
    {
        bool selected = highlight.SelectedId == tag.Id;
        bool hovered = !selected && highlight.HoveredId == tag.Id;

        // A tag that is dimmed is neither selected nor hovered, so it never glows.
        if (selected || hovered)
        {
            context.DrawEllipse(palette.Glow, null, tag.Centre, tag.GlowRadius, tag.GlowRadius);
        }

        context.DrawRectangle(palette.TagFill, pens.Tag(selected, hovered, tag.IsCategory, tag.IsHidden), tag.Outline, tag.Corner, tag.Corner);

        if (DrawnTag.LabelSize * pens.Zoom >= SmallestLabel)
        {
            context.DrawText(tag.Label, tag.LabelOrigin);
        }

        if (tag.Marker is { } marker && DrawnTag.LabelSize * pens.Zoom >= SmallestLabel)
        {
            context.DrawGeometry(palette.CategoryMarker, null, marker);
        }
    }
}
