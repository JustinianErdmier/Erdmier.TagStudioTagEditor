namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>Draws a laid-out graph (SDD §10.4): a background and grid, then links, then tags, through one zoom-and-pan transform. It hovers, selects, zooms and pans from the pointer (SDD §7.3).</summary>
public sealed class GraphCanvas : Control
{
    private const double GridSpacing = 40;
    private const double DragThreshold = 4;

    private static readonly Cursor HandCursor = new(StandardCursorType.Hand);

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

    private TagHitTester?   _hitTester;
    private Point?          _pointer;
    private Point           _anchor;
    private MouseButton     _gestureButton;
    private bool            _panning;
    private bool            _pendingClick;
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
    }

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

            (_linkPainter ??= new LinkPainter(palette)).Paint(context, drawing.Links, _pens, highlight, visible);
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
            _hitTester = null;

            if (!IsGestureActive)
            {
                RefreshHover();
            }
        }
        else if (change.Property == SelectedTagIdProperty)
        {
            _highlight = null;
        }
        else if (change.Property == HoveredTagIdProperty)
        {
            _highlight = null;
            SetCurrentValue(CursorProperty, HoveredTagId is null ? null : HandCursor);
        }
    }

    /// <inheritdoc />
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();

        Point point = e.GetPosition(this);

        _pointer = point;
        e.Handled = true;

        // While one button holds a gesture, the others do nothing.
        if (IsGestureActive)
        {
            return;
        }

        PointerUpdateKind kind = e.GetCurrentPoint(this).Properties.PointerUpdateKind;

        if (kind == PointerUpdateKind.MiddleButtonPressed)
        {
            BeginGesture(e, point, MouseButton.Middle, panning: true);
        }
        else if (kind == PointerUpdateKind.LeftButtonPressed && e.KeyModifiers.HasFlag(KeyModifiers.Alt))
        {
            BeginGesture(e, point, MouseButton.Left, panning: true);
        }
        else if (kind == PointerUpdateKind.LeftButtonPressed)
        {
            if (HitTester?.TagAt(ToGraph(point)) is { } id)
            {
                SetCurrentValue(SelectedTagIdProperty, id);
            }
            else
            {
                BeginGesture(e, point, MouseButton.Left, panning: false);
            }
        }
    }

    /// <inheritdoc />
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);

        Point point = e.GetPosition(this);

        _pointer = point;

        if (_panning)
        {
            PanTo(point);
        }
        else if (_pendingClick)
        {
            if (Distance(point, _anchor) >= DragThreshold)
            {
                _pendingClick = false;
                _panning = true;
                PanTo(point);
            }
        }
        else
        {
            RefreshHover();
        }
    }

    /// <inheritdoc />
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);

        if (!IsGestureActive || e.InitialPressMouseButton != _gestureButton)
        {
            return;
        }

        Point point = e.GetPosition(this);
        bool  click = _pendingClick && Distance(point, _anchor) < DragThreshold;

        _pointer = point;

        EndGesture();

        if (click)
        {
            SetCurrentValue(SelectedTagIdProperty, null);
        }

        e.Pointer.Capture(null);
        RefreshHover();
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);

        if (IsGestureActive)
        {
            EndGesture();
            RefreshHover();
        }
    }

    /// <inheritdoc />
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);

        _pointer = null;

        if (!IsGestureActive)
        {
            RefreshHover();
        }
    }

    /// <inheritdoc />
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);

        double notches = e.Delta.Y;

        if (notches == 0)
        {
            return;
        }

        Point point = e.GetPosition(this);
        double factor = notches > 0 ? Math.Pow(GraphViewport.WheelIn, notches) : Math.Pow(GraphViewport.WheelOut, -notches);
        GraphViewport zoomed = Viewport.ZoomedBy(factor, new Point2(point.X, point.Y));

        _pointer = point;
        e.Handled = true;

        if (zoomed != Viewport)
        {
            SetCurrentValue(ViewportProperty, zoomed);
        }

        if (!IsGestureActive)
        {
            RefreshHover();
        }
    }

    private bool IsGestureActive => _panning || _pendingClick;

    // Built when first needed, once for each scene.
    private TagHitTester? HitTester => Scene is { } scene ? _hitTester ??= new TagHitTester(scene) : null;

    private static double Distance(Point a, Point b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    private Point2 ToGraph(Point screen) => Viewport.ToGraph(new Point2(screen.X, screen.Y));

    private void BeginGesture(PointerPressedEventArgs e, Point point, MouseButton button, bool panning)
    {
        _gestureButton = button;
        _anchor = point;
        _panning = panning;
        _pendingClick = !panning;

        e.Pointer.Capture(this);
    }

    private void EndGesture()
    {
        _panning = false;
        _pendingClick = false;
    }

    // The view follows the pointer from where the last move, or the press, left it.
    private void PanTo(Point point)
    {
        SetCurrentValue(ViewportProperty, Viewport.PannedBy(point.X - _anchor.X, point.Y - _anchor.Y));

        _anchor = point;
    }

    // Works the hover out again from where the pointer rests; a pointer outside the canvas, or none, hovers nothing.
    private void RefreshHover()
    {
        int? id = null;

        if (_pointer is { } point && new Rect(Bounds.Size).Contains(point))
        {
            id = HitTester?.TagAt(ToGraph(point));
        }

        if (HoveredTagId != id)
        {
            SetCurrentValue(HoveredTagIdProperty, id);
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
