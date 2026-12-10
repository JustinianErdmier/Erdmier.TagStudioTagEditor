namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>The pens of a frame, made once per zoom and shared by every link and tag. Widths and dashes are in graph units, so that they keep their size on the screen (SDD §10.4).</summary>
internal sealed class DrawingPens
{
    /// <summary>How long a dash of a link is, in screen pixels.</summary>
    public const double LinkDashOn = 6;

    /// <summary>How long the gap after a dash of a link is, in screen pixels.</summary>
    public const double LinkDashOff = 3;

    private const double GridWidth = 0.5;
    private const double TagDashOn = 4;
    private const double TagDashOff = 3;

    private readonly GraphPalette _palette;
    private readonly ImmutablePen?[] _links = new ImmutablePen?[8];
    private readonly ImmutablePen?[] _tags = new ImmutablePen?[16];

    /// <summary>Starts a set of pens for a zoom.</summary>
    /// <param name="palette">The brushes.</param>
    /// <param name="zoom">The zoom the pens are for.</param>
    public DrawingPens(GraphPalette palette, double zoom)
    {
        _palette = palette;
        Zoom = zoom;
        Grid = new ImmutablePen(palette.Grid, GridWidth / zoom);
    }

    /// <summary>The zoom the pens are for.</summary>
    public double Zoom { get; }

    /// <summary>The pen for the grid: 0.5 px on the screen.</summary>
    public ImmutablePen Grid { get; }

    /// <summary>The pen for a link's line.</summary>
    /// <param name="state">The link's state, which gives the colour and the width.</param>
    /// <param name="dashed">Whether the link is dashed: 6 px on, 3 off.</param>
    /// <returns>The pen.</returns>
    public ImmutablePen Link(LinkState state, bool dashed)
    {
        int index = (int) state * 2 + (dashed ? 1 : 0);

        return _links[ index ] ??= Make(_palette.LinkBrush(state), WidthOf(state), dashed ? LinkDashOn : 0, LinkDashOff);
    }

    /// <summary>The pen for a tag's border.</summary>
    /// <param name="selected">Whether the tag is selected: white and 2.5 px.</param>
    /// <param name="hovered">Whether the tag is hovered, and not selected.</param>
    /// <param name="category">Whether the tag is a category: 2 px rather than 1.2.</param>
    /// <param name="hidden">Whether the tag is hidden: dashed, 4 px on and 3 off.</param>
    /// <returns>The pen.</returns>
    public ImmutablePen Tag(bool selected, bool hovered, bool category, bool hidden)
    {
        int index = (selected ? 8 : 0) + (hovered ? 4 : 0) + (category ? 2 : 0) + (hidden ? 1 : 0);

        if (_tags[ index ] is { } pen)
        {
            return pen;
        }

        ImmutableSolidColorBrush brush = selected ? _palette.TagSelectedBorder : hovered ? _palette.TagHoverBorder : _palette.TagBorder;
        double width = selected ? 2.5 : category ? 2 : 1.2;

        return _tags[ index ] = Make(brush, width, hidden ? TagDashOn : 0, TagDashOff);
    }

    private static double WidthOf(LinkState state)
        => state switch
        {
            LinkState.Selected => 2,
            LinkState.Hovered  => 1.8,
            _                  => 1.2
        };

    // A dash is measured in widths of the pen, so a dash of d pixels on a pen of w pixels is d / w.
    private ImmutablePen Make(IImmutableBrush brush, double width, double dashOn, double dashOff)
    {
        ImmutableDashStyle? dashes = dashOn > 0 ? new ImmutableDashStyle([ dashOn / width, dashOff / width ], 0) : null;

        return new ImmutablePen(brush, width / Zoom, dashes);
    }
}
