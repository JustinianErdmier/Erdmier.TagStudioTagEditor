namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>The brushes <see cref="GraphCanvas" /> draws with, read once from <c>Styles/Colours.axaml</c> so that a frame looks up nothing.</summary>
internal sealed class GraphPalette
{
    // An arrowhead is a little more opaque than its line, so that it reads against the curve it ends.
    private const double ArrowOpacityFactor = 1.2;

    // Below this opacity a link has no arrowhead.
    private const double ArrowThreshold = 0.05;

    // The glow starts 30% of the way out, in a circle of 1.3 times the tag's larger side.
    private const double GlowInnerShare = 0.3 / 1.3;

    private readonly ImmutableSolidColorBrush[] _links;
    private readonly ImmutableSolidColorBrush[] _arrows;

    private GraphPalette(IResourceNode host)
    {
        Canvas = Read(host, "CanvasBrush");
        Grid = Read(host, "CanvasGridBrush");
        TagFill = Read(host, "TagFillBrush");
        TagBorder = Read(host, "TagBorderBrush");
        TagHoverBorder = Read(host, "TagHoverBorderBrush");
        TagSelectedBorder = Read(host, "TagSelectedBorderBrush");
        TagLabel = Read(host, "TagLabelBrush");
        CategoryMarker = Read(host, "TagCategoryMarkerBrush");

        Color glow = Read(host, "TagSelectedGlowBrush").Color;

        Glow = new ImmutableRadialGradientBrush(
            [ new ImmutableGradientStop(0, glow), new ImmutableGradientStop(GlowInnerShare, glow), new ImmutableGradientStop(1, Color.FromArgb(0, glow.R, glow.G, glow.B)) ],
            radius: 0.5);

        // Indexed by LinkState: Resting, Faded, Hovered, Selected.
        _links =
        [
            Read(host, "LinkRestingBrush"),
            Read(host, "LinkDimmedBrush"),
            Read(host, "LinkHoveredBrush"),
            Read(host, "LinkSelectedBrush")
        ];

        _arrows = [ .._links.Select(link => new ImmutableSolidColorBrush(Color.FromArgb((byte) Math.Min(255, Math.Round(link.Color.A * ArrowOpacityFactor)), link.Color.R, link.Color.G, link.Color.B))) ];
    }

    /// <summary>The canvas.</summary>
    public ImmutableSolidColorBrush Canvas { get; }

    /// <summary>The grid lines.</summary>
    public ImmutableSolidColorBrush Grid { get; }

    /// <summary>A tag's fill.</summary>
    public ImmutableSolidColorBrush TagFill { get; }

    /// <summary>A tag's border.</summary>
    public ImmutableSolidColorBrush TagBorder { get; }

    /// <summary>A hovered tag's border.</summary>
    public ImmutableSolidColorBrush TagHoverBorder { get; }

    /// <summary>The selected tag's border.</summary>
    public ImmutableSolidColorBrush TagSelectedBorder { get; }

    /// <summary>A tag's label.</summary>
    public ImmutableSolidColorBrush TagLabel { get; }

    /// <summary>A category's marker.</summary>
    public ImmutableSolidColorBrush CategoryMarker { get; }

    /// <summary>The glow of a selected or hovered tag: a radial gradient that fills the box around a circle of radius <c>1.3 × max(width, height)</c>.</summary>
    public IBrush Glow { get; }

    /// <summary>The colour of a link's line.</summary>
    /// <param name="state">The link's state.</param>
    /// <returns>The brush, with the opacity of §10.3 in its alpha.</returns>
    public ImmutableSolidColorBrush LinkBrush(LinkState state) => _links[ (int) state ];

    /// <summary>The colour of a link's arrowhead: its line's opacity times 1.2, at most 1.</summary>
    /// <param name="state">The link's state.</param>
    /// <returns>The brush.</returns>
    public ImmutableSolidColorBrush ArrowBrush(LinkState state) => _arrows[ (int) state ];

    /// <summary>Whether a link has an arrowhead: only above 5% opacity.</summary>
    /// <param name="state">The link's state.</param>
    /// <returns><c>true</c> when the line is more than 5% opaque.</returns>
    public bool ShowsArrow(LinkState state) => _links[ (int) state ].Color.A / 255.0 > ArrowThreshold;

    /// <summary>Reads every brush.</summary>
    /// <param name="host">Where the brushes are defined: the application or a control.</param>
    /// <returns>The palette.</returns>
    /// <exception cref="InvalidOperationException">A brush is missing or is not a solid colour; the message names its key.</exception>
    public static GraphPalette From(IResourceNode host) => new(host);

    private static ImmutableSolidColorBrush Read(IResourceNode host, string key)
    {
        if (host.TryGetResource(key, null, out object? resource) && resource is ISolidColorBrush brush)
        {
            return new ImmutableSolidColorBrush(brush.Color);
        }

        throw new InvalidOperationException($"The solid colour brush '{key}' is missing from the resources.");
    }
}
