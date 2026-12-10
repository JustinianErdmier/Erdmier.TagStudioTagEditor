namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>A tag as the canvas draws it: its box, label and marker, worked out once for a scene so that a frame measures and builds nothing.</summary>
internal sealed class DrawnTag
{
    /// <summary>A label's font size, before zoom.</summary>
    public const double LabelSize = 11;

    private const double LabelNudge = 0.5;
    private const double MarkerGap = 7.5;
    private const double MarkerHalf = 4;
    private const double GlowReach = 1.3;

    private static readonly Typeface LabelTypeface = new(FontFamily.Default, FontStyle.Normal, FontWeight.SemiBold);

    /// <summary>Works out how a tag is drawn.</summary>
    /// <param name="tag">The tag.</param>
    /// <param name="name">The label's text.</param>
    /// <param name="centre">The tag's centre.</param>
    /// <param name="size">The tag's size.</param>
    /// <param name="palette">The brushes.</param>
    public DrawnTag(Tag tag, string name, Point2 centre, NodeSize size, GraphPalette palette)
    {
        Id = tag.Id;
        IsCategory = tag.IsCategory;
        IsHidden = tag.IsHidden;
        Centre = new Point(centre.X, centre.Y);
        Outline = new Rect(centre.X - size.Width / 2, centre.Y - size.Height / 2, size.Width, size.Height);

        double corner = Math.Min(TagOutline.CornerOf(tag, size), Math.Min(size.Width, size.Height) / 2);

        Corner = corner;

        double glowRadius = GlowReach * Math.Max(size.Width, size.Height);

        GlowRadius = glowRadius;
        Reach = new Rect(centre.X - glowRadius, centre.Y - glowRadius, glowRadius * 2, glowRadius * 2);

        Label = new FormattedText(name, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, LabelTypeface, LabelSize, palette.TagLabel);
        LabelOrigin = new Point(centre.X - Label.Width / 2, centre.Y + LabelNudge - Label.Height / 2);

        if (tag.IsCategory)
        {
            Point marker = new(centre.X, centre.Y - size.Height / 2 - MarkerGap);

            Marker = new StreamGeometry();

            using StreamGeometryContext context = Marker.Open();

            context.BeginFigure(new Point(marker.X, marker.Y - MarkerHalf), true);
            context.LineTo(new Point(marker.X + MarkerHalf, marker.Y));
            context.LineTo(new Point(marker.X, marker.Y + MarkerHalf));
            context.LineTo(new Point(marker.X - MarkerHalf, marker.Y));
            context.EndFigure(true);
        }
    }

    /// <summary>The tag's ID.</summary>
    public int Id { get; }

    /// <summary>Whether the tag is a category.</summary>
    public bool IsCategory { get; }

    /// <summary>Whether the tag is hidden.</summary>
    public bool IsHidden { get; }

    /// <summary>The tag's centre.</summary>
    public Point Centre { get; }

    /// <summary>The tag's box.</summary>
    public Rect Outline { get; }

    /// <summary>The corner radius, already limited to half the shorter side.</summary>
    public double Corner { get; }

    /// <summary>The radius of the glow of a selected or hovered tag.</summary>
    public double GlowRadius { get; }

    /// <summary>Everything the tag can paint into: the square of the glow, which holds the box, the border and the marker.</summary>
    public Rect Reach { get; }

    /// <summary>The category's marker, a diamond; <c>null</c> for other tags.</summary>
    public StreamGeometry? Marker { get; }

    /// <summary>The label, centred on the tag and half a pixel down.</summary>
    public FormattedText Label { get; }

    /// <summary>Where the label's top-left corner goes.</summary>
    public Point LabelOrigin { get; }
}
