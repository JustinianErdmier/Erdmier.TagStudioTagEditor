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
}
