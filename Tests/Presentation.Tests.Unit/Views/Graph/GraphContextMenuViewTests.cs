using Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Views.Shell;

namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Views.Graph;

public sealed class GraphContextMenuViewTests
{
    private static readonly Point OnTheCanvas = new(300, 300);

    private static readonly Point Empty = new(300, 600);

    private static GraphContextMenuView Menu(Window window)
        => window.GetVisualDescendants().OfType<ContentControl>().Select(control => control.ContextMenu).OfType<GraphContextMenuView>().Single();

    private static MenuItem Item(Window window, string header) => Menu(window).Items.OfType<MenuItem>().Single(item => Equals(item.Header, header));

    private static Rect RectOf(Window window, Control control) => new(control.TranslatePoint(default, window)!.Value, control.Bounds.Size);

    private static Task Run(Func<CanvasShell, Task> body)
        => HeadlessSession.RunAsync(async () =>
        {
            CanvasShell shell = await CanvasShell.ShowAsync();

            await body(shell);

            ShellProbe.Close(shell.Window);
        });

    private static void Open(CanvasShell shell, int id)
    {
        shell.PutTag(id, OnTheCanvas);
        shell.Click(OnTheCanvas, MouseButton.Right);
    }

    [ Fact ]
    public Task AMenuOpensOnlyOverATag()
        => Run(shell =>
        {
            Open(shell, CanvasShell.Child);

            shell.Fixture.View.SelectedTagId.ShouldBe(CanvasShell.Child);
            Menu(shell.Window).IsOpen.ShouldBeTrue();
            Menu(shell.Window).DataContext.ShouldBeOfType<GraphContextMenuViewModel>();
            Menu(shell.Window).Items.Select(item => item is MenuItem each ? each.Header : "-")
                              .ShouldBe([ Strings.EditTag, Strings.AddChildTag, Strings.AddParentTag, "-", Strings.DeleteTag ]);

            return Task.CompletedTask;
        });

    // Near the right edge the sidebar opens under the pointer on the press, before the release that opens the menu.
    [ Fact ]
    public Task AMenuOpensAtThePointerOverATagThatSlides()
        => Run(shell =>
        {
            Point point = new(shell.Window.ClientSize.Width - 80, 300);

            shell.PutTag(CanvasShell.Child, point);
            shell.Click(point, MouseButton.Right);

            shell.Fixture.View.Viewport.ShouldNotBe(shell.Put);
            Menu(shell.Window).IsOpen.ShouldBeTrue();

            Rect menu = RectOf(shell.Window, Menu(shell.Window));

            menu.Inflate(4).Contains(point).ShouldBeTrue($"the menu at {menu} should be at {point}");
            menu.Right.ShouldBeLessThanOrEqualTo(shell.Window.ClientSize.Width);

            return Task.CompletedTask;
        });

    [ Fact ]
    public Task NoMenuOpensOverEmptyCanvasOrTheSidebar()
        => Run(shell =>
        {
            shell.PutTag(CanvasShell.Child, OnTheCanvas);
            shell.Click(Empty, MouseButton.Right);

            Menu(shell.Window).IsOpen.ShouldBeFalse();
            shell.Fixture.View.SelectedTagId.ShouldBeNull();

            shell.Click(OnTheCanvas);
            shell.Click(Empty, MouseButton.Right);

            Menu(shell.Window).IsOpen.ShouldBeFalse();
            shell.Fixture.View.SelectedTagId.ShouldBe(CanvasShell.Child);

            shell.Click(new Point(shell.Window.ClientSize.Width - 100, shell.Window.ClientSize.Height - 20), MouseButton.Right);

            Menu(shell.Window).IsOpen.ShouldBeFalse();

            return Task.CompletedTask;
        });

    [ Fact ]
    public Task TheMenuKeyNeedsASelection()
        => Run(shell =>
        {
            shell.PutTag(CanvasShell.Child, OnTheCanvas);
            shell.Canvas.Focus();
            shell.Press(PhysicalKey.ContextMenu);

            Menu(shell.Window).IsOpen.ShouldBeFalse();

            shell.Fixture.View.SelectedTagId = CanvasShell.Child;
            shell.Press(PhysicalKey.ContextMenu);

            Menu(shell.Window).IsOpen.ShouldBeTrue();

            return Task.CompletedTask;
        });

    [ Theory ]
    [ InlineData("edit") ]
    [ InlineData("child") ]
    [ InlineData("parent") ]
    [ InlineData("delete") ]
    public Task EachMenuItemRunsItsCommand(string item)
        => Run(async shell =>
        {
            DocumentFixture f = shell.Fixture;

            Open(shell, CanvasShell.Child);
            ShellProbe.Click(shell.Window, Item(shell.Window, item switch
            {
                "edit"   => Strings.EditTag,
                "child"  => Strings.AddChildTag,
                "parent" => Strings.AddParentTag,
                _        => Strings.DeleteTag
            }));
            HeadlessFrames.Settle();

            Menu(shell.Window).IsOpen.ShouldBeFalse();

            if (item == "delete")
            {
                await f.Dialogs.Received(1).ConfirmDeleteAsync("Child");
            }
            else if (item == "child")
            {
                await f.Dialogs.Received(1).EditTagAsync(Arg.Any<TagGraph>(), null, CanvasShell.Child);
            }
            else
            {
                await f.Dialogs.Received(1).EditTagAsync(Arg.Any<TagGraph>(), CanvasShell.Child, null);
            }
        });

    [ Fact ]
    public Task TheKeysWorkAfterAMenuItemsDialogueCloses()
        => Run(async shell =>
        {
            shell.UseRealEditor();
            Open(shell, CanvasShell.Child);
            ShellProbe.Click(shell.Window, Item(shell.Window, Strings.EditTag));
            HeadlessFrames.Settle();

            DialogProbe.Press(shell.Window.OwnedWindows.ShouldHaveSingleItem(), PhysicalKey.Escape);
            await shell.Fixture.FinishAsync(shell.Fixture.Tags.EditTagCommand.ExecutionTask!);
            HeadlessFrames.Settle();

            shell.Canvas.IsFocused.ShouldBeTrue();

            shell.Press(PhysicalKey.Delete);

            await shell.Fixture.Dialogs.Received(1).ConfirmDeleteAsync("Child");
        });

    [ Fact ]
    public Task DeleteIsGreyForABuiltInTag()
        => Run(shell =>
        {
            Open(shell, CanvasShell.BuiltIn);

            MenuItem delete = Item(shell.Window, Strings.DeleteTag);

            delete.IsEffectivelyEnabled.ShouldBeFalse();
            ToolTip.GetTip(delete).ShouldBe(Strings.BuiltInTip);
            ToolTip.GetShowOnDisabled(delete).ShouldBeTrue();
            Item(shell.Window, Strings.EditTag).IsEffectivelyEnabled.ShouldBeTrue();

            shell.Press(PhysicalKey.Escape);
            Open(shell, CanvasShell.Child);

            Item(shell.Window, Strings.DeleteTag).IsEffectivelyEnabled.ShouldBeTrue();
            ToolTip.GetTip(Item(shell.Window, Strings.DeleteTag)).ShouldBeNull();

            return Task.CompletedTask;
        });

    [ Fact ]
    public Task EscapeClosesTheMenu()
        => Run(shell =>
        {
            Open(shell, CanvasShell.Child);
            Menu(shell.Window).IsOpen.ShouldBeTrue();

            shell.Press(PhysicalKey.Escape);

            Menu(shell.Window).IsOpen.ShouldBeFalse();
            shell.Fixture.View.SelectedTagId.ShouldBe(CanvasShell.Child);

            return Task.CompletedTask;
        });

    // As Ctrl+N does, which the window hears with the menu open.
    [ Fact ]
    public Task TheMenuClosesWhenTheDocumentChangesUnderIt()
        => Run(async shell =>
        {
            Open(shell, CanvasShell.Child);
            Menu(shell.Window).IsOpen.ShouldBeTrue();

            await shell.Fixture.RunAsync(shell.Fixture.Service.NewCommand);
            HeadlessFrames.Settle();

            shell.Fixture.View.SelectedTagId.ShouldBeNull();
            Menu(shell.Window).IsOpen.ShouldBeFalse();
        });

    // Where a tag's box has its bottom left corner, in the window.
    private static Point BottomLeftOf(CanvasShell shell, int id)
    {
        NodeSize size = shell.Fixture.View.Scene!.Sizes[id];

        return shell.CentreOf(id) + new Point(-size.Width / 2, size.Height / 2);
    }

    private static void PressMenuKey(CanvasShell shell)
    {
        shell.Canvas.Focus();
        shell.Press(PhysicalKey.ContextMenu);
    }

    private static void ShouldOpenAt(CanvasShell shell, Point expected)
    {
        Menu(shell.Window).IsOpen.ShouldBeTrue();

        Point at = RectOf(shell.Window, Menu(shell.Window)).TopLeft;

        at.X.ShouldBe(expected.X, tolerance: 4);
        at.Y.ShouldBe(expected.Y, tolerance: 4);
    }

    [ Fact ]
    public Task TheMenuKeyOpensTheMenuByTheTag()
        => Run(shell =>
        {
            shell.PutTag(CanvasShell.Child, OnTheCanvas);
            shell.Fixture.View.SelectedTagId = CanvasShell.Child;
            PressMenuKey(shell);

            ShouldOpenAt(shell, BottomLeftOf(shell, CanvasShell.Child));

            // The mouse still opens it at the pointer.
            shell.Press(PhysicalKey.Escape);

            Point onTheTag = shell.CentreOf(CanvasShell.Child) + new Point(10, 0);

            shell.Click(onTheTag, MouseButton.Right);

            ShouldOpenAt(shell, onTheTag);

            return Task.CompletedTask;
        });

    // The point is the window's; the menu's corner is kept on the part of the canvas the sidebar does not cover.
    [ Theory ]
    [ InlineData(1260, 300) ]
    [ InlineData(-500, -500) ]
    [ InlineData(300, 2000) ]
    public Task TheMenuKeyKeepsTheMenuOnTheCanvasInView(double x, double y)
        => Run(shell =>
        {
            shell.Fixture.View.SelectedTagId = CanvasShell.Child;
            HeadlessFrames.Settle();
            shell.PutTag(CanvasShell.Child, new Point(x, y));
            PressMenuKey(shell);

            Rect  canvas = RectOf(shell.Window, shell.Canvas);
            Point corner = BottomLeftOf(shell, CanvasShell.Child);
            Point expected = new(Math.Clamp(corner.X, canvas.Left, canvas.Right - GraphViewModel.SidebarWidth), Math.Clamp(corner.Y, canvas.Top, canvas.Bottom));

            Menu(shell.Window).IsOpen.ShouldBeTrue();

            Rect menu = RectOf(shell.Window, Menu(shell.Window));

            menu.Left.ShouldBe(expected.X, tolerance: 4);

            // At the bottom of the window the menu opens upwards from the point.
            (Math.Abs(menu.Top - expected.Y) <= 4 || Math.Abs(menu.Bottom - expected.Y) <= 4).ShouldBeTrue($"the menu at {menu} should be at {expected}");

            return Task.CompletedTask;
        });

    // A touch held down raises the request while the press is still on.
    [ Theory ]
    [ InlineData(true) ]
    [ InlineData(false) ]
    public Task AHeldPressOpensTheMenuOnlyOnATag(bool onATag)
        => Run(shell =>
        {
            // A right press on a tag first, which must not be what is remembered.
            Open(shell, CanvasShell.Child);
            shell.Press(PhysicalKey.Escape);

            PointerPressedEventArgs? press = null;

            shell.Canvas.AddHandler(InputElement.PointerPressedEvent, (_, e) => press = e, handledEventsToo: true);
            shell.Window.MouseDown(onATag ? OnTheCanvas : Empty, MouseButton.Left);
            HeadlessFrames.Settle();
            shell.Canvas.RaiseEvent(new ContextRequestedEventArgs(press!));
            HeadlessFrames.Settle();

            Menu(shell.Window).IsOpen.ShouldBe(onATag);

            return Task.CompletedTask;
        });

    [ Fact ]
    public Task TheBuiltInTipShowsOnlyForABuiltInTag()
        => Run(async shell =>
        {
            Open(shell, CanvasShell.Child);

            shell.Fixture.DemoGate = new TaskCompletionSource<ErrorOr<GraphDocument>>();

            Task loading = shell.Fixture.Service.LoadDemoCommand.ExecuteAsync(null);

            HeadlessFrames.Settle();

            MenuItem delete = Item(shell.Window, Strings.DeleteTag);

            delete.IsEffectivelyEnabled.ShouldBeFalse();
            ToolTip.GetTip(delete).ShouldBeNull();

            shell.Fixture.DemoGate.SetResult(shell.Fixture.DemoResult);
            await shell.Fixture.FinishAsync(loading);
        });

    [ Fact ]
    public Task TheCanvasHasTheFocusAfterEscapeClosesTheMenu()
        => Run(shell =>
        {
            Open(shell, CanvasShell.Child);
            shell.Press(PhysicalKey.Escape);

            shell.Canvas.IsFocused.ShouldBeTrue();

            return Task.CompletedTask;
        });

    [ Fact ]
    public Task ARightClickOnAnotherTagMovesTheMenuThere()
        => Run(shell =>
        {
            Open(shell, CanvasShell.Child);

            // The built-in tag lies far from the other two, which overlap.
            Point other = new(700, 450);

            shell.PutTag(CanvasShell.BuiltIn, other);
            shell.Click(other, MouseButton.Right);

            shell.Fixture.View.SelectedTagId.ShouldBe(CanvasShell.BuiltIn);
            ShouldOpenAt(shell, other);

            return Task.CompletedTask;
        });
}
