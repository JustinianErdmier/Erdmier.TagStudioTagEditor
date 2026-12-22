using Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Views.Shell;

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
    public Task ARightPressOnATagSelectsItAndPansNothing()
        => Run((_, canvas, window) =>
        {
            window.MouseDown(OnTagTwo, MouseButton.Right);

            canvas.SelectedTagId.ShouldBe(2);

            window.MouseMove(new Point(320, 200), RawInputModifiers.RightMouseButton);
            window.MouseUp(new Point(320, 200), MouseButton.Right);

            canvas.SelectedTagId.ShouldBe(2);
            canvas.Viewport.ShouldBe(GraphViewport.Default);
        }, selected: 1);

    [ Fact ]
    public Task ARightPressOnEmptyCanvasChangesNothing()
        => Run((_, canvas, window) =>
        {
            window.MouseDown(Empty, MouseButton.Right);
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

    private static void Click(Window window, Point point, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        window.MouseDown(point, MouseButton.Left, modifiers);
        window.MouseUp(point, MouseButton.Left, modifiers);
    }

    // What the canvas has asked, as "edit 1" or "delete 1": the event and the tag selected when it was raised.
    private static List<string> Asked(GraphCanvas canvas)
    {
        List<string> asked = [];

        canvas.EditRequested += (_, _) => asked.Add($"edit {canvas.SelectedTagId}");
        canvas.DeleteRequested += (_, _) => asked.Add($"delete {canvas.SelectedTagId}");

        return asked;
    }

    // Selecting slides the view, as the sidebar makes the view model do.
    private static void SlidesOnSelection(GraphCanvas canvas, double by)
        => canvas.PropertyChanged += (_, change) =>
        {
            if (change.Property == GraphCanvas.SelectedTagIdProperty)
            {
                canvas.Viewport = new GraphViewport(1, by, 0);
            }
        };

    [ Fact ]
    public Task ADoubleClickAsksToEdit()
        => Run((_, canvas, window) =>
        {
            List<string> asked = Asked(canvas);

            Click(window, OnTagOne);
            asked.ShouldBeEmpty();

            window.MouseDown(OnTagOne, MouseButton.Left);

            asked.ShouldBe([ "edit 1" ]);

            // It starts no pan.
            window.MouseMove(new Point(200, 250), RawInputModifiers.LeftMouseButton);
            window.MouseUp(new Point(200, 250), MouseButton.Left);

            canvas.Viewport.ShouldBe(GraphViewport.Default);
            canvas.SelectedTagId.ShouldBe(1);
        });

    [ Fact ]
    public Task ATripleClickAsksOnce()
        => Run((_, canvas, window) =>
        {
            List<string> asked = Asked(canvas);

            Click(window, OnTagOne);
            Click(window, OnTagOne);
            Click(window, OnTagOne);
            Click(window, OnTagOne);

            asked.ShouldBe([ "edit 1" ]);
        });

    // After the first click the view slides, so that the second press lands on the other tag, or on empty canvas.
    [ Theory ]
    [ InlineData(200) ]
    [ InlineData(-500) ]
    public Task ADoubleClickEditsTheTagFirstClicked(double slide)
        => Run((_, canvas, window) =>
        {
            List<string> asked = Asked(canvas);

            SlidesOnSelection(canvas, slide);

            Click(window, OnTagTwo);
            Click(window, OnTagTwo);

            asked.ShouldBe([ "edit 2" ]);
            canvas.SelectedTagId.ShouldBe(2);
        });

    [ Fact ]
    public Task ADoubleClickAsksNothingOnceTheTagIsNoLongerSelected()
        => Run((_, canvas, window) =>
        {
            List<string> asked = Asked(canvas);

            Click(window, OnTagOne);
            canvas.SelectedTagId = 2;
            Click(window, OnTagOne);

            asked.ShouldBeEmpty();
        });

    [ Fact ]
    public Task ADoubleClickOnEmptyCanvasDoesNothing()
        => Run((_, canvas, window) =>
        {
            List<string> asked = Asked(canvas);

            Click(window, Empty);
            Click(window, Empty);

            asked.ShouldBeEmpty();

            // Straight after a drag with a tag selected.
            Click(window, OnTagOne);
            window.MouseDown(Empty, MouseButton.Left);
            window.MouseMove(new Point(260, 60), RawInputModifiers.LeftMouseButton);
            window.MouseUp(new Point(260, 60), MouseButton.Left);
            Click(window, new Point(260, 60));

            canvas.SelectedTagId.ShouldBeNull();
            asked.ShouldBeEmpty();
        });

    [ Fact ]
    public Task ADoubleClickWithAltPans()
        => Run((_, canvas, window) =>
        {
            List<string> asked = Asked(canvas);

            Click(window, OnTagOne);
            Click(window, OnTagOne, RawInputModifiers.Alt);
            window.MouseDown(OnTagOne, MouseButton.Left, RawInputModifiers.Alt);
            window.MouseMove(new Point(130, 150), RawInputModifiers.Alt);

            asked.ShouldBeEmpty();
            canvas.Viewport.PanX.ShouldBe(30);
        });

    [ Theory ]
    [ InlineData(PhysicalKey.Enter, "edit 1") ]
    [ InlineData(PhysicalKey.NumPadEnter, "edit 1") ]
    [ InlineData(PhysicalKey.Delete, "delete 1") ]
    public Task TheKeysAskOnlyForASelectedTag(PhysicalKey key, string expected)
        => Run((_, canvas, window) =>
        {
            List<string> asked = Asked(canvas);

            canvas.Focus();
            window.KeyPressQwerty(key, RawInputModifiers.None);
            window.KeyReleaseQwerty(key, RawInputModifiers.None);

            asked.ShouldBeEmpty();

            canvas.SelectedTagId = 1;
            window.KeyPressQwerty(key, RawInputModifiers.None);

            asked.ShouldBe([ expected ]);

            window.KeyReleaseQwerty(key, RawInputModifiers.None);

            asked.ShouldBe([ expected ]);
        });

    [ Fact ]
    public Task TheKeysNeedTheFocus()
        => Run((_, canvas, window) =>
        {
            List<string> asked = Asked(canvas);

            canvas.IsFocused.ShouldBeFalse();
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.Delete, RawInputModifiers.None);

            asked.ShouldBeEmpty();
        }, selected: 1);

    // The first click selects the tag, which opens the sidebar over the pointer and slides the tag from under it.
    [ Theory ]
    [ InlineData("button") ]
    [ InlineData("chip") ]
    public Task ADoubleClickOnATagTheSidebarCoversEditsIt(string under)
        => HeadlessSession.RunAsync(async () =>
        {
            CanvasShell shell = await CanvasShell.ShowAsync();
            Point point = shell.PointOfSidebarControl(under);

            shell.PutTag(CanvasShell.Child, point);

            shell.Click(point);

            shell.Fixture.View.SelectedTagId.ShouldBe(CanvasShell.Child);
            shell.Window.InputHitTest(point).ShouldNotBeOfType<GraphCanvas>();

            shell.Click(point);

            await shell.Fixture.Dialogs.Received(1).EditTagAsync(Arg.Any<TagGraph>(), CanvasShell.Child, null);
            await shell.Fixture.Dialogs.DidNotReceive().ConfirmDeleteAsync(Arg.Any<string>());
            shell.Fixture.View.SelectedTagId.ShouldBe(CanvasShell.Child);
            shell.Canvas.IsFocused.ShouldBeTrue();

            ShellProbe.Close(shell.Window);
        });

    [ Fact ]
    public Task ADoubleClickThatBeginsOnTheSidebarDoesNothing()
        => HeadlessSession.RunAsync(async () =>
        {
            CanvasShell shell = await CanvasShell.ShowAsync();

            shell.PutTag(CanvasShell.Child, new Point(200, 300));
            shell.Click(new Point(200, 300));

            Point onTheSidebar = new(shell.Window.ClientSize.Width - 100, shell.Window.ClientSize.Height - 20);

            shell.Click(onTheSidebar);
            shell.Click(onTheSidebar);

            await shell.Fixture.Dialogs.DidNotReceive().EditTagAsync(Arg.Any<TagGraph>(), Arg.Any<int?>(), Arg.Any<int?>());

            ShellProbe.Close(shell.Window);
        });

    [ Fact ]
    public Task SavingWithEnterDoesNotReopenTheEditor()
        => HeadlessSession.RunAsync(async () =>
        {
            CanvasShell shell = await CanvasShell.ShowAsync();

            shell.UseRealEditor();
            shell.PutTag(CanvasShell.Child, new Point(200, 300));
            shell.Click(new Point(200, 300));
            shell.Press(PhysicalKey.Enter);

            Window editor = shell.Window.OwnedWindows.ShouldHaveSingleItem();

            editor.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            DialogProbe.Press(editor, PhysicalKey.Enter);
            await shell.Fixture.FinishAsync(shell.Fixture.Tags.EditTagCommand.ExecutionTask!);
            HeadlessFrames.Settle();

            shell.Window.OwnedWindows.ShouldBeEmpty();

            // The release of a key that saved in the editor reaches the window.
            shell.Window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            HeadlessFrames.Settle();

            shell.Window.OwnedWindows.ShouldBeEmpty();
            await shell.Fixture.Dialogs.Received(1).EditTagAsync(Arg.Any<TagGraph>(), CanvasShell.Child, null);

            ShellProbe.Close(shell.Window);
        });

    [ Fact ]
    public Task ADoubleClickEditorLeavesNothingPressed()
        => HeadlessSession.RunAsync(async () =>
        {
            CanvasShell shell = await CanvasShell.ShowAsync();
            Point point = new(200, 300);

            shell.UseRealEditor();
            shell.PutTag(CanvasShell.Child, point);
            shell.Click(point);

            // The second button never comes up over the main window: the editor is there by then.
            shell.Window.MouseDown(point, MouseButton.Left);
            HeadlessFrames.Settle();

            DialogProbe.Press(shell.Window.OwnedWindows.ShouldHaveSingleItem(), PhysicalKey.Escape);
            await shell.Fixture.FinishAsync(shell.Fixture.Tags.EditTagCommand.ExecutionTask!);
            HeadlessFrames.Settle();

            shell.Canvas.IsFocused.ShouldBeTrue();

            shell.Window.MouseMove(new Point(300, 500));
            shell.Fixture.View.Viewport.ShouldBe(shell.Put);

            shell.Click(new Point(300, 500));

            shell.Fixture.View.SelectedTagId.ShouldBeNull();

            ShellProbe.Close(shell.Window);
        });
}
