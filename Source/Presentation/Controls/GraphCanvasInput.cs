using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.VisualTree;

namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>
/// Turns the pointer's actions on a <see cref="GraphCanvas" /> into hover, selection, zoom and pan, and with the keys into requests to edit or delete the selected tag (SDD §7.3,
/// §9.5). It belongs to the UI thread.
/// </summary>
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

    // The tag the last first click of a series landed on, which a double-click edits.
    private int? _firstClicked;

    // Whether the last press, of any button or a finger, landed on a tag, which is when the pointer may open a context menu.
    private bool _pressedTag;

    // Where second presses are heard: they may land anywhere in the window, as the first click may have slid the view or opened the sidebar under the pointer.
    private TopLevel? _topLevel;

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
        canvas.KeyDown += OnKeyDown;
        canvas.ContextRequested += OnContextRequested;
        canvas.AttachedToVisualTree += OnAttached;
        canvas.DetachedFromVisualTree += OnDetached;
    }

    private bool IsGestureActive => _panning || _pendingClick;

    // Built when first needed, once for each scene.
    private TagHitTester? HitTester => _canvas.Scene is { } scene ? _hitTester ??= new TagHitTester(scene) : null;

    // The menu is set on a control around the canvas.
    private Control? MenuHost => _canvas.GetVisualAncestors().OfType<Control>().FirstOrDefault(control => control.ContextMenu is not null);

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

    private void OnAttached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        _topLevel = TopLevel.GetTopLevel(_canvas);
        _topLevel?.AddHandler(InputElement.PointerPressedEvent, OnTopLevelPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        _topLevel?.RemoveHandler(InputElement.PointerPressedEvent, OnTopLevelPressed);
        _topLevel = null;
        _firstClicked = null;
    }

    // Runs before the control under the pointer hears the press. A double-click's second press is taken here, so that nothing under it is pressed; the canvas itself then selects
    // nothing and starts no pan. With Alt it is left to pan. So is a right press on another tag while the menu is open, which the menu's popup would otherwise swallow.
    private void OnTopLevelPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.ClickCount == 1)
        {
            _firstClicked = null;
        }
        else if (e.ClickCount == 2
                 && !IsGestureActive
                 && e.GetCurrentPoint(_canvas).Properties.PointerUpdateKind == PointerUpdateKind.LeftButtonPressed
                 && !e.KeyModifiers.HasFlag(KeyModifiers.Alt)
                 && _firstClicked is { } id
                 && _canvas.SelectedTagId == id)
        {
            e.Handled = true;

            // The editor opens on this press: nothing is left holding the pointer, and the focus returns to the canvas when it closes.
            e.Pointer.Capture(null);
            _canvas.Focus();
            _canvas.RequestEdit();
        }
        else if (e.Source is Visual source && source.FindAncestorOfType<ContextMenu>(includeSelf: true) is null)
        {
            MoveMenu(e);
        }
    }

    // Closes the open menu and takes the press for the canvas, whose release then asks for the menu where the pointer is. A press anywhere else only dismisses the menu.
    private void MoveMenu(PointerPressedEventArgs e)
    {
        Point point = e.GetPosition(_canvas);
        double right = _canvas.Bounds.Width - (_canvas.SelectedTagId is null ? 0 : GraphViewModel.SidebarWidth);

        if (e.GetCurrentPoint(_canvas).Properties.PointerUpdateKind != PointerUpdateKind.RightButtonPressed
            || MenuHost?.ContextMenu is not { IsOpen: true } menu
            || !new Rect(0, 0, Math.Max(0, right), _canvas.Bounds.Height).Contains(point)
            || HitTester?.TagAt(ToGraph(point)) is not { } id)
        {
            return;
        }

        e.Handled = true;
        menu.Close();
        _canvas.Focus();
        e.Pointer.Capture(_canvas);
        _pressedTag = true;
        _canvas.SetCurrentValue(GraphCanvas.SelectedTagIdProperty, id);
    }

    // The keys act on the way down: the release of the Enter that saved the editor reaches the canvas.
    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (_canvas.SelectedTagId is null || e.KeyModifiers != KeyModifiers.None)
        {
            return;
        }

        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            _canvas.RequestEdit();
        }
        else if (e.Key == Key.Delete)
        {
            e.Handled = true;
            _canvas.RequestDelete();
        }
    }

    // Marking the request handled keeps the menu shut: after a press on empty canvas, or from the keyboard, which gives no position, with no tag selected. The menu opens at the
    // pointer by itself. From the keyboard Avalonia would centre it under the whole canvas, so it is opened here, by the tag.
    private void OnContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        bool byPointer = e.TryGetPosition(_canvas, out _);

        e.Handled = byPointer ? !_pressedTag : _canvas.SelectedTagId is null;

        if (e.Handled || MenuHost is not { ContextMenu: { } menu } host)
        {
            return;
        }

        menu.Placement = byPointer ? PlacementMode.Pointer : PlacementMode.AnchorAndGravity;
        menu.PlacementAnchor = PopupAnchor.TopLeft;
        menu.PlacementGravity = PopupGravity.BottomRight;
        menu.PlacementRect = null;

        if (!byPointer && _canvas.TranslatePoint(SelectedTagCorner(), host) is { } corner)
        {
            e.Handled = true;
            menu.PlacementRect = new Rect(corner, new Size(1, 1));
            menu.Open(host);
        }
    }

    // The bottom left of the selected tag's box, kept within what the sidebar, open while a tag is selected, leaves of the canvas.
    private Point SelectedTagCorner()
    {
        Point corner = default;

        if (_canvas.Scene is { } scene
            && _canvas.SelectedTagId is { } id
            && scene.Positions.TryGetValue(id, out Point2 centre)
            && scene.Sizes.TryGetValue(id, out NodeSize size))
        {
            Point2 screen = _canvas.Viewport.ToScreen(new Point2(centre.X - size.Width / 2, centre.Y + size.Height / 2));

            corner = new Point(screen.X, screen.Y);
        }

        // Short of the far edges: a popup disregards a place wholly outside what it is placed on.
        double right  = Math.Max(0, _canvas.Bounds.Width - GraphViewModel.SidebarWidth - 1);
        double bottom = Math.Max(0, _canvas.Bounds.Height - 1);

        return new Point(Math.Clamp(corner.X, 0, right), Math.Clamp(corner.Y, 0, bottom));
    }

    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        _canvas.Focus();

        Point point = e.GetPosition(_canvas);

        _pointer = point;
        e.Handled = true;

        PointerUpdateKind kind = e.GetCurrentPoint(_canvas).Properties.PointerUpdateKind;

        int? tag = IsGestureActive ? null : HitTester?.TagAt(ToGraph(point));

        _pressedTag = tag is not null;

        // While a pointer holds a gesture, no other button or pointer starts one.
        if (IsGestureActive)
        {
            return;
        }

        if (kind == PointerUpdateKind.RightButtonPressed)
        {
            // The press holds the pointer to the canvas, so the release, which asks for the menu, comes here even when selecting slides the tag from under it.
            if (tag is { } id)
            {
                _canvas.SetCurrentValue(GraphCanvas.SelectedTagIdProperty, id);
            }
        }
        else if (kind == PointerUpdateKind.MiddleButtonPressed)
        {
            BeginGesture(e, point, MouseButton.Middle, panning: true);
        }
        else if (kind == PointerUpdateKind.LeftButtonPressed && e.KeyModifiers.HasFlag(KeyModifiers.Alt))
        {
            BeginGesture(e, point, MouseButton.Left, panning: true);
        }
        else if (kind == PointerUpdateKind.LeftButtonPressed)
        {
            if (tag is { } id)
            {
                if (e.ClickCount == 1)
                {
                    _firstClicked = id;
                }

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
