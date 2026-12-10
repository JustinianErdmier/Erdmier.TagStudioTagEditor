namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>Draws the tags of a scene, in graph coordinates.</summary>
internal sealed class TagPainter(GraphPalette palette)
{
    private const double DimmedOpacity = 0.15;

    // Below this size on the screen a label cannot be read, so it is not drawn.
    private const double SmallestLabel = 4;

    private IReadOnlyList<DrawnTag>?  _tags;
    private GraphHighlight?           _highlight;
    private bool                      _dims;
    private IReadOnlyList<LabelBatch> _dimmedLabels = [];
    private IReadOnlyList<LabelBatch> _labels = [];

    /// <summary>Draws the tags that are in view: the dimmed ones first, as one group, then the rest in order.</summary>
    /// <param name="context">The drawing context, already transformed by the viewport.</param>
    /// <param name="tags">The tags.</param>
    /// <param name="pens">The pens for the zoom.</param>
    /// <param name="highlight">What is selected and hovered.</param>
    /// <param name="visible">The visible area, in graph coordinates.</param>
    public void Paint(DrawingContext context, IReadOnlyList<DrawnTag> tags, DrawingPens pens, GraphHighlight highlight, Rect visible)
    {
        bool dims = highlight.SelectedId is not null;

        // With nothing dimmed before or now, as when the pointer moves from tag to tag, every label stays where it is.
        if (tags != _tags || (highlight != _highlight && (dims || _dims)))
        {
            _tags = tags;
            _highlight = highlight;
            _dims = dims;

            foreach (LabelBatch batch in _dimmedLabels.Concat(_labels))
            {
                batch.Dispose();
            }

            _dimmedLabels = LabelBatch.Gather(tags.Where(tag => highlight.IsDimmed(tag.Id)));
            _labels = LabelBatch.Gather(tags.Where(tag => !highlight.IsDimmed(tag.Id)));
        }

        // Labels come after every tag, so a glow shines under its neighbours' labels, where tag by tag it would cover those of earlier tags. Layouts keep the tags
        // themselves apart, so drawing them out of order, or a label after a later tag, shows nothing else differently.
        if (dims)
        {
            // One opacity for the group. Avalonia applies it to each shape in turn.
            using (context.PushOpacity(DimmedOpacity))
            {
                Paint(context, tags, pens, highlight, visible, true, _dimmedLabels);
            }
        }

        Paint(context, tags, pens, highlight, visible, false, _labels);
    }

    private void Paint(DrawingContext context, IReadOnlyList<DrawnTag> tags, DrawingPens pens, GraphHighlight highlight, Rect visible, bool dimmed, IReadOnlyList<LabelBatch> labels)
    {
        foreach (DrawnTag tag in tags)
        {
            if (highlight.IsDimmed(tag.Id) == dimmed && visible.Intersects(tag.Reach))
            {
                Paint(context, tag, pens, highlight);
            }
        }

        if (LabelFont.Size * pens.Zoom >= SmallestLabel)
        {
            foreach (LabelBatch batch in labels.Where(batch => visible.Intersects(batch.Bounds)))
            {
                batch.Draw(context, palette.TagLabel);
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

        if (tag.Marker is { } marker)
        {
            context.DrawGeometry(palette.CategoryMarker, null, marker);
        }
    }
}
