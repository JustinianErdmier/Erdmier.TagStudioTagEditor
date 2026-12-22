namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>Draws a laid-out graph (SDD §10.4): a background and grid, then links, then tags, through one zoom-and-pan transform. Pointer input is handled by <see cref="GraphCanvasInput" />.</summary>
public sealed class GraphCanvas : Control
{
    private const double GridSpacing = 40;

    /// <summary>The scene to draw; <c>null</c> draws the background alone.</summary>
    public static readonly StyledProperty<GraphScene?> SceneProperty = AvaloniaProperty.Register<GraphCanvas, GraphScene?>(nameof(Scene));

    /// <summary>Where the graph sits on the screen.</summary>
    public static readonly StyledProperty<GraphViewport> ViewportProperty = AvaloniaProperty.Register<GraphCanvas, GraphViewport>(
        nameof(Viewport),
        GraphViewport.Default,
        defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

    /// <summary>The selected tag's ID; a tag that is not in the graph counts as none.</summary>
    public static readonly StyledProperty<int?> SelectedTagIdProperty = AvaloniaProperty.Register<GraphCanvas, int?>(
        nameof(SelectedTagId),
        defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

    /// <summary>The hovered tag's ID; a tag that is not in the graph counts as none.</summary>
    public static readonly StyledProperty<int?> HoveredTagIdProperty = AvaloniaProperty.Register<GraphCanvas, int?>(
        nameof(HoveredTagId),
        defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

    private GraphPalette?   _palette;
    private SceneDrawing?   _drawing;
    private GraphHighlight? _highlight;
    private DrawingPens?    _pens;
    private LinkPainter?    _linkPainter;
    private TagPainter?     _tagPainter;

    static GraphCanvas()
    {
        AffectsRender<GraphCanvas>(SceneProperty, ViewportProperty, SelectedTagIdProperty, HoveredTagIdProperty);
    }

    /// <summary>Starts a canvas that clips what it draws to its bounds.</summary>
    public GraphCanvas()
    {
        ClipToBounds = true;
        Focusable = true;

        _ = new GraphCanvasInput(this);
    }

    /// <summary>Raised when a double-click or <c>Enter</c> asks to edit the selected tag.</summary>
    public event EventHandler? EditRequested;

    /// <summary>Raised when <c>Delete</c> asks to delete the selected tag.</summary>
    public event EventHandler? DeleteRequested;

    /// <summary>Gets or sets the scene to draw.</summary>
    public GraphScene? Scene
    {
        get => GetValue(SceneProperty);
        set => SetValue(SceneProperty, value);
    }

    /// <summary>Gets or sets where the graph sits on the screen.</summary>
    public GraphViewport Viewport
    {
        get => GetValue(ViewportProperty);
        set => SetValue(ViewportProperty, value);
    }

    /// <summary>Gets or sets the selected tag's ID.</summary>
    public int? SelectedTagId
    {
        get => GetValue(SelectedTagIdProperty);
        set => SetValue(SelectedTagIdProperty, value);
    }

    /// <summary>Gets or sets the hovered tag's ID.</summary>
    public int? HoveredTagId
    {
        get => GetValue(HoveredTagIdProperty);
        set => SetValue(HoveredTagIdProperty, value);
    }

    internal void RequestEdit() => EditRequested?.Invoke(this, EventArgs.Empty);

    internal void RequestDelete() => DeleteRequested?.Invoke(this, EventArgs.Empty);

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        GraphPalette palette = _palette ??= GraphPalette.From((IResourceNode?) Avalonia.Application.Current ?? this);
        GraphViewport viewport = Viewport;

        context.FillRectangle(palette.Canvas, new Rect(Bounds.Size));

        if (_pens is null || _pens.Zoom != viewport.Zoom)
        {
            _pens = new DrawingPens(palette, viewport.Zoom);
        }

        Point2 topLeft = viewport.ToGraph(new Point2(0, 0));
        Point2 bottomRight = viewport.ToGraph(new Point2(Bounds.Width, Bounds.Height));
        Rect   visible = new(topLeft.X, topLeft.Y, bottomRight.X - topLeft.X, bottomRight.Y - topLeft.Y);

        using (context.PushTransform(Matrix.CreateScale(viewport.Zoom, viewport.Zoom) * Matrix.CreateTranslation(viewport.PanX, viewport.PanY)))
        {
            PaintGrid(context, _pens, visible);

            if (Scene is not { } scene)
            {
                return;
            }

            SceneDrawing drawing = _drawing ??= new SceneDrawing(scene, palette);
            GraphHighlight highlight = _highlight ??= new GraphHighlight(scene.Graph, SelectedTagId, HoveredTagId);
            double pixel = 1 / (viewport.Zoom * (TopLevel.GetTopLevel(this)?.RenderScaling ?? 1));

            (_linkPainter ??= new LinkPainter(palette)).Paint(context, drawing.Links, _pens, highlight, visible, pixel);
            (_tagPainter ??= new TagPainter(palette)).Paint(context, drawing.Tags, _pens, highlight, visible);
        }
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == SceneProperty)
        {
            _drawing = null;
            _highlight = null;
        }
        else if (change.Property == SelectedTagIdProperty || change.Property == HoveredTagIdProperty)
        {
            _highlight = null;
        }
    }

    // The grid has a line at every multiple of 40 in graph coordinates, over the visible area only.
    private static void PaintGrid(DrawingContext context, DrawingPens pens, Rect visible)
    {
        for (double x = Math.Ceiling(visible.Left / GridSpacing) * GridSpacing; x <= visible.Right; x += GridSpacing)
        {
            context.DrawLine(pens.Grid, new Point(x, visible.Top), new Point(x, visible.Bottom));
        }

        for (double y = Math.Ceiling(visible.Top / GridSpacing) * GridSpacing; y <= visible.Bottom; y += GridSpacing)
        {
            context.DrawLine(pens.Grid, new Point(visible.Left, y), new Point(visible.Right, y));
        }
    }
}
