using System.Reflection;

using Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Views.Shell;

namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Common;

public sealed class HeldEnterTests
{
    private static void Down(Window window, PhysicalKey key = PhysicalKey.Enter)
    {
        window.KeyPressQwerty(key, RawInputModifiers.None);
        HeadlessFrames.Settle();
    }

    private static void Up(Window window, PhysicalKey key = PhysicalKey.Enter)
    {
        window.KeyReleaseQwerty(key, RawInputModifiers.None);
        HeadlessFrames.Settle();
    }

    // What the platform calls when a window gains or loses activation.
    private static void Tell(Window window, string what)
        => typeof(WindowBase).GetMethod(what, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(window, null);

    // A window that counts the Enter key-downs that reach what is in it.
    private static (Window Window, Func<int> Heard) Listener()
    {
        int      heard = 0;
        TextBox  box = new();
        Window   window = new() { Content = box };

        box.KeyDown += (_, e) => heard += e.Key == Key.Enter ? 1 : 0;
        window.Show();
        box.Focus();
        HeadlessFrames.Settle();

        return (window, () => heard);
    }

    [ Fact ]
    public Task HoldingEnterOpensTheEditorOnceAndSavesNothing()
        => HeadlessSession.RunAsync(async () =>
        {
            CanvasShell shell = await CanvasShell.ShowAsync();

            shell.UseRealEditor();
            shell.PutTag(CanvasShell.Child, new Point(200, 300));
            shell.Click(new Point(200, 300));
            Down(shell.Window);

            Window editor = shell.Window.OwnedWindows.ShouldHaveSingleItem();

            Down(editor);
            Down(editor);

            shell.Window.OwnedWindows.ShouldHaveSingleItem().ShouldBeSameAs(editor);

            Up(editor);
            Down(editor);
            await shell.Fixture.FinishAsync(shell.Fixture.Tags.EditTagCommand.ExecutionTask!);
            HeadlessFrames.Settle();

            shell.Window.OwnedWindows.ShouldBeEmpty();

            // Still held: the repeats now reach the canvas.
            Down(shell.Window);
            Down(shell.Window);

            shell.Window.OwnedWindows.ShouldBeEmpty();
            await shell.Fixture.Dialogs.Received(1).EditTagAsync(Arg.Any<TagGraph>(), CanvasShell.Child, null);

            Up(shell.Window);
            Down(shell.Window);

            shell.Window.OwnedWindows.ShouldHaveSingleItem();

            DialogProbe.Press(shell.Window.OwnedWindows[0], PhysicalKey.Escape);
            ShellProbe.Close(shell.Window);
        });

    [ Fact ]
    public Task ARepeatedEnterPressesNoPromptButton()
        => HeadlessSession.RunAsync(() =>
        {
            Window owner = new() { Width = 640, Height = 480 };

            owner.Show();
            Down(owner);

            Task<DiscardChoice> asking = new DialogService(() => owner, Substitute.For<Application.Common.Abstractions.IGraphStore>()).AskToDiscardAsync(canSave: true);

            HeadlessFrames.Settle();

            Window prompt = owner.OwnedWindows.ShouldHaveSingleItem();

            Down(prompt);

            asking.IsCompleted.ShouldBeFalse();

            Up(prompt);
            Down(prompt);

            asking.IsCompleted.ShouldBeTrue();
            owner.Close();
        });

    [ Fact ]
    public Task ARepeatedEnterAddsNoParent()
        => HeadlessSession.RunAsync(() =>
        {
            TagEditorViewModel viewModel = new(TagGraph.From([ new Tag { Id = 1000, Name = "Parent" } ], []), tagId: null, parentId: null);
            TagEditorView      view = new() { DataContext = viewModel };
            Window             window = new() { Content = view };

            window.Show();
            HeadlessFrames.Settle();
            Down(window);

            viewModel.ParentSearch = "Par";
            view.FindControl<TextBox>("ParentSearchBox")!.Focus();
            Down(window);

            viewModel.Parents.ShouldBeEmpty();

            Up(window);
            Down(window);

            viewModel.Parents.Count.ShouldBe(1);
            window.Close();
        });

    [ Fact ]
    public Task ATextBoxStillGetsRepeatsOfOtherKeys()
        => HeadlessSession.RunAsync(() =>
        {
            TextBox box = new() { Text = "abc", CaretIndex = 0 };
            Window  window = new() { Content = box };

            window.Show();
            box.Focus();
            HeadlessFrames.Settle();

            Down(window, PhysicalKey.ArrowRight);
            Down(window, PhysicalKey.ArrowRight);

            box.CaretIndex.ShouldBe(2);
            window.Close();
        });

    [ Fact ]
    public Task AKeyUpMissedInAnotherAppDoesNotLeaveEnterDead()
        => HeadlessSession.RunAsync(() =>
        {
            (Window window, Func<int> heard) = Listener();

            Down(window);
            Tell(window, "HandleDeactivated");
            HeadlessFrames.Settle();
            Down(window);

            heard().ShouldBe(2);
            window.Close();
        });

    // A dialogue opening takes the activation from one window and gives it to another, with Enter still held.
    [ Fact ]
    public Task ActivationMovingBetweenWindowsKeepsEnterHeld()
        => HeadlessSession.RunAsync(() =>
        {
            (Window first, _) = Listener();
            (Window second, Func<int> heard) = Listener();

            Tell(second, "HandleDeactivated");
            HeadlessFrames.Settle();
            // Headless gives a key to whatever has the focus, whichever window it is pressed on.
            Down(first);
            Tell(first, "HandleDeactivated");
            Tell(second, "HandleActivated");
            HeadlessFrames.Settle();

            int before = heard();

            Down(second);

            heard().ShouldBe(before);
            first.Close();
            second.Close();
        });
}
