namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Controls;

public sealed class GraphCanvasInputTests
{
    // Tag 1 spans x 50-150 and tag 2 spans x 250-350, both y 135-165, with the default viewport.
    private static readonly Point OnTagOne = new(100, 150);
    private static readonly Point OnTagTwo = new(300, 150);
    private static readonly Point Empty = new(200, 60);

    private static GraphScene TwoTags() => SceneFactory.Create(new Dictionary<int, Point2> { [ 1 ] = new(100, 150), [ 2 ] = new(300, 150) });

    private static GraphScene TagOnly(int id, double x) => SceneFactory.Create(new Dictionary<int, Point2> { [ id ] = new(x, 150) });

    private static Task Run(Action<CanvasWindow, GraphCanvas, Window> body, GraphViewport? viewport = null, int? selected = null)
        => HeadlessSession.RunAsync(() =>
        {
            CanvasWindow window = new(TwoTags(), viewport, selected);

            body(window, window.Canvas, window.Window);
            window.Close();
        });

    [ Fact ]
    public Task HoveringATagSetsItAndTheCursor()
        => Run((_, canvas, window) =>
        {
            window.MouseMove(OnTagOne);

            canvas.HoveredTagId.ShouldBe(1);
            canvas.Cursor.ShouldNotBeNull();
        });

    [ Fact ]
    public Task LeavingTheTagClearsIt()
        => Run((_, canvas, window) =>
        {
            window.MouseMove(OnTagOne);
            window.MouseMove(Empty);

            canvas.HoveredTagId.ShouldBeNull();
            canvas.Cursor.ShouldBeNull();
        });

    [ Fact ]
    public Task LeavingTheCanvasClearsIt()
        => Run((_, canvas, window) =>
        {
            window.MouseMove(OnTagOne);
            canvas.HoveredTagId.ShouldBe(1);

            window.MouseMove(new Point(-20, -20));

            canvas.HoveredTagId.ShouldBeNull();
        });

    [ Fact ]
    public Task HoveringTheSameTagDoesNotRedraw()
        => Run((_, canvas, window) =>
        {
            window.MouseMove(OnTagOne);

            // Every property that draws, and the cursor, would report a change if the canvas cleared and set the hover again, or touched the view.
            int changes = 0;

            canvas.PropertyChanged += (_, _) => changes++;

            window.MouseMove(new Point(101, 150));
            window.MouseMove(new Point(120, 152));
            window.MouseMove(new Point(99, 148));

            changes.ShouldBe(0);
            canvas.HoveredTagId.ShouldBe(1);

            window.MouseMove(OnTagTwo);

            changes.ShouldBeGreaterThan(0);
        });

    [ Fact ]
    public Task ChangingTheSceneUnderTheRestingPointerRefreshesTheHover()
        => Run((_, canvas, window) =>
        {
            window.MouseMove(OnTagOne);
            canvas.HoveredTagId.ShouldBe(1);

            canvas.Scene = TagOnly(7, 100);

            canvas.HoveredTagId.ShouldBe(7);

            canvas.Scene = TagOnly(7, 300);

            canvas.HoveredTagId.ShouldBeNull();

            canvas.Scene = null;

            canvas.HoveredTagId.ShouldBeNull();
        });

    [ Fact ]
    public Task ClickingATagSelectsIt()
        => Run((_, canvas, window) =>
        {
            window.MouseDown(OnTagTwo, MouseButton.Left);

            canvas.SelectedTagId.ShouldBe(2);

            window.MouseUp(OnTagTwo, MouseButton.Left);

            canvas.SelectedTagId.ShouldBe(2);
        });

    [ Fact ]
    public Task ClickingEmptyCanvasDeselects()
        => Run((_, canvas, window) =>
        {
            window.MouseDown(Empty, MouseButton.Left);
            window.MouseMove(new Point(202, 61));
            window.MouseUp(new Point(202, 61), MouseButton.Left);

            canvas.SelectedTagId.ShouldBeNull();
            canvas.Viewport.ShouldBe(GraphViewport.Default);
        }, selected: 1);

    [ Fact ]
    public Task DraggingEmptyCanvasKeepsTheSelection()
        => Run((_, canvas, window) =>
        {
            window.MouseDown(Empty, MouseButton.Left);
            window.MouseMove(new Point(260, 60));
            window.MouseUp(new Point(260, 60), MouseButton.Left);

            canvas.SelectedTagId.ShouldBe(1);
        }, selected: 1);

    [ Fact ]
    public Task DraggingATagMovesNothing()
        => Run((_, canvas, window) =>
        {
            window.MouseDown(OnTagOne, MouseButton.Left);
            window.MouseMove(new Point(180, 250));
            window.MouseUp(new Point(180, 250), MouseButton.Left);

            canvas.Viewport.ShouldBe(GraphViewport.Default);
            canvas.SelectedTagId.ShouldBe(1);
            canvas.Scene.ShouldNotBeNull().Positions[ 1 ].ShouldBe(new Point2(100, 150));
        });

    [ Fact ]
    public Task ARightPressChangesNothing()
        => Run((_, canvas, window) =>
        {
            window.MouseDown(OnTagTwo, MouseButton.Right);
            window.MouseMove(new Point(320, 200), RawInputModifiers.RightMouseButton);
            window.MouseUp(new Point(320, 200), MouseButton.Right);

            canvas.SelectedTagId.ShouldBe(1);
            canvas.Viewport.ShouldBe(GraphViewport.Default);
        }, selected: 1);

    [ Fact ]
    public Task PressingFocusesTheCanvas()
        => Run((_, canvas, window) =>
        {
            canvas.Focusable.ShouldBeTrue();
            canvas.IsFocused.ShouldBeFalse();

            window.MouseDown(Empty, MouseButton.Left);

            canvas.IsFocused.ShouldBeTrue();
        });

    [ Fact ]
    public Task TheWheelZoomsAboutThePointer()
        => Run((_, canvas, window) =>
        {
            Point2 before = canvas.Viewport.ToGraph(new Point2(OnTagTwo.X, OnTagTwo.Y));

            window.MouseWheel(OnTagTwo, new Vector(0, 1));

            canvas.Viewport.Zoom.ShouldBe(GraphViewport.WheelIn, 1e-9);

            Point2 after = canvas.Viewport.ToGraph(new Point2(OnTagTwo.X, OnTagTwo.Y));

            after.X.ShouldBe(before.X, 1e-9);
            after.Y.ShouldBe(before.Y, 1e-9);

            window.MouseWheel(OnTagTwo, new Vector(0, -1));

            canvas.Viewport.Zoom.ShouldBe(GraphViewport.WheelIn * GraphViewport.WheelOut, 1e-9);
        });

    [ Fact ]
    public Task AFractionOfANotchZoomsAFraction()
        => Run((_, canvas, window) =>
        {
            window.MouseWheel(OnTagTwo, new Vector(0, 0.25));

            canvas.Viewport.Zoom.ShouldBe(Math.Pow(GraphViewport.WheelIn, 0.25), 1e-9);
        });

    [ Fact ]
    public Task AHorizontalWheelDoesNothing()
        => Run((_, canvas, window) =>
        {
            window.MouseWheel(OnTagTwo, new Vector(2, 0));

            canvas.Viewport.ShouldBe(GraphViewport.Default);
        });

    [ Fact ]
    public Task TheWheelStopsAtTheLimits()
        => Run((_, canvas, window) =>
        {
            window.MouseWheel(OnTagTwo, new Vector(0, 100));

            canvas.Viewport.Zoom.ShouldBe(GraphViewport.MaximumZoom);

            window.MouseWheel(OnTagTwo, new Vector(0, -200));

            canvas.Viewport.Zoom.ShouldBe(GraphViewport.MinimumZoom);
        });

    [ Fact ]
    public Task AltDragPans()
        => Run((_, canvas, window) =>
        {
            window.MouseDown(Empty, MouseButton.Left, RawInputModifiers.Alt);
            window.MouseMove(new Point(201, 60), RawInputModifiers.Alt);

            canvas.Viewport.PanX.ShouldBe(1);

            window.MouseMove(new Point(230, 90), RawInputModifiers.Alt);

            canvas.Viewport.PanX.ShouldBe(30);
            canvas.Viewport.PanY.ShouldBe(30);

            window.MouseUp(new Point(230, 90), MouseButton.Left, RawInputModifiers.Alt);
            window.MouseMove(new Point(300, 200));

            canvas.Viewport.PanX.ShouldBe(30);
            canvas.Viewport.Zoom.ShouldBe(1);
        });

    [ Fact ]
    public Task MiddleDragPans()
        => Run((_, canvas, window) =>
        {
            window.MouseDown(OnTagOne, MouseButton.Middle);
            window.MouseMove(new Point(110, 145));
            window.MouseUp(new Point(110, 145), MouseButton.Middle);

            canvas.Viewport.PanX.ShouldBe(10);
            canvas.Viewport.PanY.ShouldBe(-5);
            canvas.SelectedTagId.ShouldBeNull();
        });

    [ Fact ]
    public Task LeftDragOnEmptyCanvasPansAfterFourPixels()
        => Run((_, canvas, window) =>
        {
            window.MouseDown(Empty, MouseButton.Left);
            window.MouseMove(new Point(203, 60));

            canvas.Viewport.ShouldBe(GraphViewport.Default);

            window.MouseMove(new Point(210, 62));

            canvas.Viewport.PanX.ShouldBe(10);
            canvas.Viewport.PanY.ShouldBe(2);

            window.MouseMove(new Point(207, 60));

            canvas.Viewport.PanX.ShouldBe(7);
            canvas.Viewport.PanY.ShouldBe(0);

            window.MouseUp(new Point(207, 60), MouseButton.Left);

            canvas.SelectedTagId.ShouldBe(1);
        }, selected: 1);

    [ Fact ]
    public Task AltDragOverATagSelectsNothing()
        => Run((_, canvas, window) =>
        {
            window.MouseDown(OnTagOne, MouseButton.Left, RawInputModifiers.Alt);
            window.MouseMove(new Point(140, 190), RawInputModifiers.Alt);
            window.MouseUp(new Point(140, 190), MouseButton.Left, RawInputModifiers.Alt);

            canvas.SelectedTagId.ShouldBeNull();
            canvas.Viewport.PanX.ShouldBe(40);
            canvas.Viewport.PanY.ShouldBe(40);
        });

    [ Fact ]
    public Task HoverWaitsWhilePanning()
        => Run((_, canvas, window) =>
        {
            window.MouseMove(OnTagOne);
            window.MouseDown(OnTagOne, MouseButton.Middle);
            window.MouseMove(new Point(110, 150));

            // The scene changes under the pointer mid-pan: the hover waits for the pan to end.
            canvas.Scene = TagOnly(9, 300);
            window.MouseMove(new Point(120, 150));

            canvas.HoveredTagId.ShouldBe(1);

            window.MouseUp(new Point(120, 150), MouseButton.Middle);

            canvas.HoveredTagId.ShouldBeNull();
        });

    [ Fact ]
    public Task LosingTheCaptureEndsThePan()
        => Run((_, canvas, window) =>
        {
            IPointer? pointer = null;

            canvas.AddHandler(InputElement.PointerPressedEvent, (_, e) => pointer = e.Pointer, handledEventsToo: true);

            window.MouseDown(Empty, MouseButton.Middle);
            window.MouseMove(new Point(210, 60));

            canvas.Viewport.PanX.ShouldBe(10);

            pointer.ShouldNotBeNull().Capture(null);
            window.MouseMove(new Point(260, 60));

            canvas.Viewport.PanX.ShouldBe(10);
        });

    [ Fact ]
    public Task ReleasingTheStartingButtonFirstEndsThePan()
        => Run((_, canvas, window) =>
        {
            window.MouseDown(Empty, MouseButton.Middle);
            window.MouseMove(new Point(210, 60), RawInputModifiers.MiddleMouseButton);
            window.MouseDown(new Point(210, 60), MouseButton.Right, RawInputModifiers.MiddleMouseButton);

            canvas.Viewport.PanX.ShouldBe(10);

            // The right button is still down, so the mouse reports this release as a move.
            window.MouseUp(new Point(210, 60), MouseButton.Middle, RawInputModifiers.RightMouseButton);
            window.MouseMove(new Point(260, 60), RawInputModifiers.RightMouseButton);

            canvas.Viewport.PanX.ShouldBe(10);
        });

    [ Fact ]
    public Task AnAltOrMiddlePressOnEmptyCanvasKeepsTheSelection()
        => Run((_, canvas, window) =>
        {
            window.MouseDown(Empty, MouseButton.Left, RawInputModifiers.Alt);
            window.MouseUp(Empty, MouseButton.Left, RawInputModifiers.Alt);

            canvas.SelectedTagId.ShouldBe(1);

            window.MouseDown(Empty, MouseButton.Middle);
            window.MouseUp(Empty, MouseButton.Middle);

            canvas.SelectedTagId.ShouldBe(1);
        }, selected: 1);

    [ Fact ]
    public Task AViewChangedFromOutsideRefreshesTheHover()
        => Run((_, canvas, window) =>
        {
            window.MouseMove(OnTagOne);
            canvas.HoveredTagId.ShouldBe(1);

            window.MouseWheel(OnTagOne, new Vector(0, 1));

            canvas.HoveredTagId.ShouldBe(1);

            canvas.Viewport = new GraphViewport(1, 500, 0);

            canvas.HoveredTagId.ShouldBeNull();

            canvas.Viewport = GraphViewport.Default;

            canvas.HoveredTagId.ShouldBe(1);
        });

    [ Fact ]
    public Task AnotherButtonDoesNotEndThePan()
        => Run((_, canvas, window) =>
        {
            window.MouseDown(Empty, MouseButton.Middle);
            window.MouseMove(new Point(210, 60));
            window.MouseDown(OnTagTwo, MouseButton.Right, RawInputModifiers.MiddleMouseButton);
            window.MouseUp(OnTagTwo, MouseButton.Right, RawInputModifiers.MiddleMouseButton);
            window.MouseMove(new Point(230, 60), RawInputModifiers.MiddleMouseButton);

            canvas.Viewport.PanX.ShouldBe(30);
            canvas.SelectedTagId.ShouldBeNull();

            window.MouseUp(new Point(230, 60), MouseButton.Middle);
            window.MouseMove(new Point(260, 60));

            canvas.Viewport.PanX.ShouldBe(30);
        });
}
