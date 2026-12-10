namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>Turns the pointer's actions on a <see cref="GraphCanvas" /> into hover, selection, zoom and pan (SDD §7.3). It belongs to the UI thread.</summary>
internal sealed class GraphCanvasInput
{
    private const double DragThreshold = 4;

    private static readonly Cursor HandCursor = new(StandardCursorType.Hand);

    private readonly GraphCanvas _canvas;

    private TagHitTester? _hitTester;
    private Point?        _pointer;
    private Point         _anchor;
    private IPointer?     _gesturePointer;
    private MouseButton   _gestureButton;
    private bool          _panning;
    private bool          _pendingClick;

    /// <summary>Starts listening to a canvas.</summary>
    /// <param name="canvas">The canvas.</param>
    public GraphCanvasInput(GraphCanvas canvas)
    {
        _canvas = canvas;

        canvas.PointerPressed += OnPressed;
        canvas.PointerMoved += OnMoved;
        canvas.PointerReleased += OnReleased;
        canvas.PointerCaptureLost += OnCaptureLost;
        canvas.PointerExited += OnExited;
        canvas.PointerWheelChanged += OnWheelChanged;
        canvas.PropertyChanged += OnPropertyChanged;
    }

    private bool IsGestureActive => _panning || _pendingClick;

    // Built when first needed, once for each scene.
    private TagHitTester? HitTester => _canvas.Scene is { } scene ? _hitTester ??= new TagHitTester(scene) : null;

    private static double Distance(Point a, Point b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == GraphCanvas.SceneProperty)
        {
            _hitTester = null;
        }

        // A scene or a view changed from outside moves the tags under a resting pointer; a gesture works the hover out again when it ends.
        if ((change.Property == GraphCanvas.SceneProperty || change.Property == GraphCanvas.ViewportProperty) && !IsGestureActive)
        {
            RefreshHover();
        }

        if (change.Property == GraphCanvas.HoveredTagIdProperty)
        {
            _canvas.SetCurrentValue(InputElement.CursorProperty, _canvas.HoveredTagId is null ? null : HandCursor);
        }
    }

    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        _canvas.Focus();

        Point point = e.GetPosition(_canvas);

        _pointer = point;
        e.Handled = true;

        // While a pointer holds a gesture, no other button or pointer starts one.
        if (IsGestureActive)
        {
            return;
        }

        PointerUpdateKind kind = e.GetCurrentPoint(_canvas).Properties.PointerUpdateKind;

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
                _canvas.SetCurrentValue(GraphCanvas.SelectedTagIdProperty, id);
            }
            else
            {
                BeginGesture(e, point, MouseButton.Left, panning: false);
            }
        }
    }

    private void OnMoved(object? sender, PointerEventArgs e)
    {
        if (IsGestureActive && e.Pointer != _gesturePointer)
        {
            return;
        }

        Point point = e.GetPosition(_canvas);

        _pointer = point;

        // The mouse reports a release as a move while another button is still down; only the last release raises PointerReleased.
        if (IsGestureActive && e.GetCurrentPoint(_canvas).Properties.PointerUpdateKind == ReleaseOf(_gestureButton))
        {
            FinishGesture(point);
        }
        else if (_panning)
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

    private void OnReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!IsGestureActive || e.Pointer != _gesturePointer || e.InitialPressMouseButton != _gestureButton)
        {
            return;
        }

        _pointer = e.GetPosition(_canvas);

        FinishGesture(_pointer.Value);

        e.Handled = true;
    }

    private void OnCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (IsGestureActive && e.Pointer == _gesturePointer)
        {
            EndGesture();
            RefreshHover();
        }
    }

    private void OnExited(object? sender, PointerEventArgs e)
    {
        _pointer = null;

        if (!IsGestureActive)
        {
            RefreshHover();
        }
    }

    private void OnWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        double notches = e.Delta.Y;

        if (notches == 0)
        {
            return;
        }

        Point point = e.GetPosition(_canvas);
        double factor = notches > 0 ? Math.Pow(GraphViewport.WheelIn, notches) : Math.Pow(GraphViewport.WheelOut, -notches);
        GraphViewport zoomed = _canvas.Viewport.ZoomedBy(factor, new Point2(point.X, point.Y));

        _pointer = point;
        e.Handled = true;

        // The change of viewport refreshes the hover.
        if (zoomed != _canvas.Viewport)
        {
            _canvas.SetCurrentValue(GraphCanvas.ViewportProperty, zoomed);
        }
    }

    private static PointerUpdateKind ReleaseOf(MouseButton button)
        => button == MouseButton.Middle ? PointerUpdateKind.MiddleButtonReleased : PointerUpdateKind.LeftButtonReleased;

    private Point2 ToGraph(Point screen) => _canvas.Viewport.ToGraph(new Point2(screen.X, screen.Y));

    private void BeginGesture(PointerPressedEventArgs e, Point point, MouseButton button, bool panning)
    {
        _gesturePointer = e.Pointer;
        _gestureButton = button;
        _anchor = point;
        _panning = panning;
        _pendingClick = !panning;

        e.Pointer.Capture(_canvas);
    }

    // Ends the gesture by the release of its button: a press on empty canvas that stayed within the threshold deselects.
    private void FinishGesture(Point point)
    {
        IPointer? pointer = _gesturePointer;
        bool      click = _pendingClick && Distance(point, _anchor) < DragThreshold;

        EndGesture();

        if (click)
        {
            _canvas.SetCurrentValue(GraphCanvas.SelectedTagIdProperty, null);
        }

        pointer?.Capture(null);
        RefreshHover();
    }

    private void EndGesture()
    {
        _panning = false;
        _pendingClick = false;
        _gesturePointer = null;
    }

    // The view follows the pointer from where the last move, or the press, left it.
    private void PanTo(Point point)
    {
        _canvas.SetCurrentValue(GraphCanvas.ViewportProperty, _canvas.Viewport.PannedBy(point.X - _anchor.X, point.Y - _anchor.Y));

        _anchor = point;
    }

    // Works the hover out again from where the pointer rests; a pointer outside the canvas, or none, hovers nothing.
    private void RefreshHover()
    {
        int? id = null;

        if (_pointer is { } point && new Rect(_canvas.Bounds.Size).Contains(point))
        {
            id = HitTester?.TagAt(ToGraph(point));
        }

        if (_canvas.HoveredTagId != id)
        {
            _canvas.SetCurrentValue(GraphCanvas.HoveredTagIdProperty, id);
        }
    }
}
