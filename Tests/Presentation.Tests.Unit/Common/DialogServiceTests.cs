using Erdmier.TagStudioTagEditor.Application.Common.Abstractions;

namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Common;

public sealed class DialogServiceTests
{
    private static Window ShowOwner()
    {
        Window owner = new() { Width = 640, Height = 480 };

        owner.Show();

        return owner;
    }

    private static DialogService ServiceOver(Window owner) => new(() => owner, Substitute.For<IGraphStore>());

    // Starts the prompt and returns its window, which is the owner's only owned window.
    private static Window Ask(DialogService service, Window owner, bool canSave, out Task<DiscardChoice> asking)
    {
        asking = service.AskToDiscardAsync(canSave);

        Dispatcher.UIThread.RunJobs();

        return owner.OwnedWindows.ShouldHaveSingleItem();
    }

    // A prompt that has not answered fails the test, rather than waiting for ever.
    private static DiscardChoice Answer(Task<DiscardChoice> asking)
    {
        asking.IsCompleted.ShouldBeTrue("the prompt should have answered");

        return asking.Result;
    }

    private static string LabelOf(DiscardChoice choice)
        => choice switch
        {
            DiscardChoice.Save    => Strings.DiscardSave,
            DiscardChoice.Discard => Strings.DiscardDiscard,
            _                     => Strings.Cancel
        };

    private static TagGraph TagsWithParents(int parents)
    {
        Tag[] tags =
        [
            new Tag { Id = 999, Name = "Child" },
            .. Enumerable.Range(1000, parents).Select(id => new Tag { Id = id, Name = $"Parent {id}" })
        ];

        return TagGraph.From(tags, tags.Skip(1).Select(parent => new TagLink(999, parent.Id)));
    }

    private static Window OpenEditor(Window owner, TagGraph graph, int? tagId, out Task<TagDraft?> editing)
    {
        editing = ServiceOver(owner).EditTagAsync(graph, tagId);

        HeadlessFrames.Settle();

        return owner.OwnedWindows.ShouldHaveSingleItem();
    }

    private static Window AskToDelete(Window owner, out Task<bool> asking)
    {
        asking = ServiceOver(owner).ConfirmDeleteAsync("Child (P)");

        HeadlessFrames.Settle();

        return owner.OwnedWindows.ShouldHaveSingleItem();
    }

    [ Fact ]
    public Task SavingReturnsTheDraft()
        => HeadlessSession.RunAsync(() =>
        {
            Window owner = ShowOwner();
            Window dialog = OpenEditor(owner, TagGraph.Empty, tagId: null, out Task<TagDraft?> editing);

            dialog.Title.ShouldBe(Strings.CreateTag);
            dialog.Bounds.Width.ShouldBe(400);
            dialog.CanResize.ShouldBeFalse();
            dialog.CanMinimize.ShouldBeFalse();
            dialog.ShowInTaskbar.ShouldBeFalse();
            dialog.WindowStartupLocation.ShouldBe(WindowStartupLocation.CenterOwner);

            dialog.KeyTextInput("Lorry");
            Dispatcher.UIThread.RunJobs();
            DialogProbe.Press(dialog, PhysicalKey.Enter);

            editing.IsCompleted.ShouldBeTrue();
            editing.Result.ShouldNotBeNull().Name.ShouldBe("Lorry");
            owner.OwnedWindows.ShouldBeEmpty();

            owner.Close();
        });

    [ Theory ]
    [ InlineData("cancel") ]
    [ InlineData("escape") ]
    [ InlineData("close") ]
    public Task ClosingTheEditorCancels(string how)
        => HeadlessSession.RunAsync(() =>
        {
            Window owner = ShowOwner();
            Window dialog = OpenEditor(owner, TagsWithParents(1), 999, out Task<TagDraft?> editing);

            dialog.Title.ShouldBe(Strings.EditTag);

            switch (how)
            {
                case "cancel":
                    DialogProbe.Click(dialog, Strings.Cancel);
                    break;
                case "escape":
                    DialogProbe.Press(dialog, PhysicalKey.Escape);
                    break;
                default:
                    dialog.Close();
                    Dispatcher.UIThread.RunJobs();
                    break;
            }

            editing.IsCompleted.ShouldBeTrue();
            editing.Result.ShouldBeNull();
            owner.OwnedWindows.ShouldBeEmpty();

            owner.Close();
        });

    [ Fact ]
    public Task TheEditorFitsItsOwner()
        => HeadlessSession.RunAsync(() =>
        {
            Window owner = new() { Width = 800, Height = 600 };

            owner.Show();

            Window dialog = OpenEditor(owner, TagsWithParents(30), 999, out Task<TagDraft?> editing);

            dialog.Bounds.Height.ShouldBe(510, 1);

            // The form scrolls, and the buttons under it stay in view.
            Button save = DialogProbe.ButtonLabelled(dialog, Strings.SaveChanges);
            Point centre = DialogProbe.CentreOf(dialog, save);

            centre.Y.ShouldBeInRange(0, dialog.Bounds.Height);
            dialog.GetVisualDescendants().OfType<ScrollViewer>().ShouldContain(scroller => scroller.Extent.Height > scroller.Viewport.Height);

            dialog.Close();
            Dispatcher.UIThread.RunJobs();

            editing.IsCompleted.ShouldBeTrue();

            owner.Close();
        });

    // Bottom of a window, or of a control in it, in screen pixels.
    private static double BottomOnScreen(Window window, Control control)
        => window.Position.Y + control.TranslatePoint(new Point(0, control.Bounds.Height), window)!.Value.Y * window.DesktopScaling;

    [ Fact ]
    public Task TheGrowingEditorStaysWithinItsOwner()
        => HeadlessSession.RunAsync(() =>
        {
            Window owner = new() { Width = 800, Height = 1000 };

            owner.Show();

            TagGraph graph = TagGraph.From([ new Tag { Id = 999, Name = "Child" }, .. Enumerable.Range(1000, 30).Select(id => new Tag { Id = id, Name = $"Parent {id}" }) ], []);
            Window dialog = OpenEditor(owner, graph, 999, out Task<TagDraft?> editing);
            TagEditorViewModel viewModel = dialog.Content.ShouldBeOfType<TagEditorViewModel>();
            double ownerBottom = owner.Position.Y + owner.ClientSize.Height * owner.DesktopScaling;
            PixelPoint opened = dialog.Position;
            double openedHeight = dialog.ClientSize.Height;

            // Dragged up: there is room to grow, so it stays where it was put.
            PixelPoint dragged = new(opened.X + 20, owner.Position.Y + 10);

            dialog.Position = dragged;
            viewModel.AddParentCommand.Execute(1000);
            HeadlessFrames.Settle();

            dialog.ClientSize.Height.ShouldBeGreaterThan(openedHeight);
            dialog.Position.ShouldBe(dragged);

            dialog.Position = opened;

            foreach (int id in Enumerable.Range(1001, 29))
            {
                viewModel.AddParentCommand.Execute(id);
                HeadlessFrames.Settle();
            }

            dialog.ClientSize.Height.ShouldBe(850, 1);
            dialog.Position.X.ShouldBe(opened.X);
            dialog.Position.Y.ShouldBeGreaterThanOrEqualTo(owner.Position.Y);
            BottomOnScreen(dialog, DialogProbe.ButtonLabelled(dialog, Strings.SaveChanges)).ShouldBeLessThanOrEqualTo(ownerBottom);

            // Only as far up as it has to go.
            (dialog.Position.Y + dialog.ClientSize.Height * dialog.DesktopScaling).ShouldBe(ownerBottom, 1);

            dialog.Close();
            Dispatcher.UIThread.RunJobs();

            editing.IsCompleted.ShouldBeTrue();

            owner.Close();
        });

    [ Fact ]
    public Task ALongNameDoesNotPushTheButtonsOffThePrompt()
        => HeadlessSession.RunAsync(() =>
        {
            Window owner = ShowOwner();
            Task<bool> asking = ServiceOver(owner).ConfirmDeleteAsync(new string('x', 2000));

            HeadlessFrames.Settle();

            Window dialog = owner.OwnedWindows.ShouldHaveSingleItem();
            TextBlock heading = dialog.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text!.StartsWith("Delete \"", StringComparison.Ordinal));

            dialog.ClientSize.Height.ShouldBeLessThan(owner.ClientSize.Height);
            heading.TextLayout.TextLines.Count.ShouldBe(6);
            heading.TextLayout.TextLines[ ^1 ].HasCollapsed.ShouldBeTrue();

            dialog.Close();
            Dispatcher.UIThread.RunJobs();

            asking.IsCompleted.ShouldBeTrue();

            owner.Close();
        });

    [ Fact ]
    public Task DeletingNeedsAClick()
        => HeadlessSession.RunAsync(() =>
        {
            Window owner = ShowOwner();
            Window dialog = AskToDelete(owner, out Task<bool> asking);

            dialog.Title.ShouldBe(Strings.AppTitle);
            dialog.Width.ShouldBe(340);

            List<string?> texts = dialog.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text).ToList();

            texts.ShouldContain("Delete \"Child (P)\"?");
            texts.ShouldContain("This removes the tag, its aliases and all its parent/child relationships. Tags that used it for disambiguation go back to their base name.");

            Button cancel = DialogProbe.ButtonLabelled(dialog, Strings.Cancel);
            Button delete = DialogProbe.ButtonLabelled(dialog, Strings.DeleteConfirm);

            cancel.IsCancel.ShouldBeTrue();
            cancel.Classes.ShouldContain("plain");
            delete.Classes.ShouldContain("destructive");
            delete.IsDefault.ShouldBeFalse();
            cancel.IsDefault.ShouldBeFalse();
            DialogProbe.CentreOf(dialog, cancel).X.ShouldBeLessThan(DialogProbe.CentreOf(dialog, delete).X);

            DialogProbe.Press(dialog, PhysicalKey.Enter);
            DialogProbe.Press(dialog, PhysicalKey.Space);

            asking.IsCompleted.ShouldBeFalse();

            // The keyboard is in the prompt at once.
            dialog.FocusManager?.GetFocusedElement().ShouldBeOfType<ConfirmDialogView>();
            DialogProbe.Press(dialog, PhysicalKey.Tab);
            dialog.FocusManager?.GetFocusedElement().ShouldBeSameAs(cancel);

            DialogProbe.Click(dialog, Strings.DeleteConfirm);

            asking.IsCompleted.ShouldBeTrue();
            asking.Result.ShouldBeTrue();

            owner.Close();
        });

    [ Theory ]
    [ InlineData("cancel") ]
    [ InlineData("escape") ]
    [ InlineData("close") ]
    public Task ClosingTheDeletePromptKeepsTheTag(string how)
        => HeadlessSession.RunAsync(() =>
        {
            Window owner = ShowOwner();
            Window dialog = AskToDelete(owner, out Task<bool> asking);

            switch (how)
            {
                case "cancel":
                    DialogProbe.Click(dialog, Strings.Cancel);
                    break;
                case "escape":
                    DialogProbe.Press(dialog, PhysicalKey.Escape);
                    break;
                default:
                    dialog.Close();
                    Dispatcher.UIThread.RunJobs();
                    break;
            }

            asking.IsCompleted.ShouldBeTrue();
            asking.Result.ShouldBeFalse();

            owner.Close();
        });

    [ Theory ]
    [ InlineData(DiscardChoice.Save) ]
    [ InlineData(DiscardChoice.Discard) ]
    [ InlineData(DiscardChoice.Cancel) ]
    public Task EachAnswerIsReturned(DiscardChoice choice)
        => HeadlessSession.RunAsync(() =>
        {
            Window owner = ShowOwner();
            Window dialog = Ask(ServiceOver(owner), owner, canSave: true, out Task<DiscardChoice> asking);

            DialogProbe.Click(dialog, LabelOf(choice));

            Answer(asking).ShouldBe(choice);
            dialog.IsVisible.ShouldBeFalse();
            owner.OwnedWindows.ShouldBeEmpty();

            owner.Close();
        });

    [ Fact ]
    public Task ClosingThePromptCancels()
        => HeadlessSession.RunAsync(() =>
        {
            Window owner = ShowOwner();
            Window dialog = Ask(ServiceOver(owner), owner, canSave: true, out Task<DiscardChoice> asking);

            dialog.Close();
            Dispatcher.UIThread.RunJobs();

            Answer(asking).ShouldBe(DiscardChoice.Cancel);

            owner.Close();
        });

    [ Fact ]
    public Task ClosingTheOwnerWhileAskingCancels()
        => HeadlessSession.RunAsync(() =>
        {
            Window owner = ShowOwner();

            Ask(ServiceOver(owner), owner, canSave: true, out Task<DiscardChoice> asking);

            owner.Close();
            Dispatcher.UIThread.RunJobs();

            Answer(asking).ShouldBe(DiscardChoice.Cancel);
        });

    [ Fact ]
    public Task EscapeCancels()
        => HeadlessSession.RunAsync(() =>
        {
            Window owner = ShowOwner();
            Window dialog = Ask(ServiceOver(owner), owner, canSave: true, out Task<DiscardChoice> asking);

            DialogProbe.Press(dialog, PhysicalKey.Escape);

            Answer(asking).ShouldBe(DiscardChoice.Cancel);
            owner.OwnedWindows.ShouldBeEmpty();

            owner.Close();
        });

    [ Fact ]
    public Task EnterSaves()
        => HeadlessSession.RunAsync(() =>
        {
            Window owner = ShowOwner();
            Window dialog = Ask(ServiceOver(owner), owner, canSave: true, out Task<DiscardChoice> asking);

            DialogProbe.Press(dialog, PhysicalKey.Enter);

            Answer(asking).ShouldBe(DiscardChoice.Save);

            owner.Close();
        });

    [ Fact ]
    public Task EnterDoesNothingWhenSaveIsDisabled()
        => HeadlessSession.RunAsync(() =>
        {
            Window owner = ShowOwner();
            Window dialog = Ask(ServiceOver(owner), owner, canSave: false, out Task<DiscardChoice> asking);

            DialogProbe.ButtonLabelled(dialog, Strings.DiscardSave).IsEnabled.ShouldBeFalse();

            DialogProbe.Press(dialog, PhysicalKey.Enter);

            asking.IsCompleted.ShouldBeFalse();
            owner.OwnedWindows.ShouldHaveSingleItem().ShouldBeSameAs(dialog);

            DialogProbe.Press(dialog, PhysicalKey.Escape);

            Answer(asking).ShouldBe(DiscardChoice.Cancel);

            owner.Close();
        });

    [ Fact ]
    public Task NoDestructiveButtonIsTheDefault()
        => HeadlessSession.RunAsync(() =>
        {
            Window owner = ShowOwner();
            Window dialog = Ask(ServiceOver(owner), owner, canSave: true, out Task<DiscardChoice> asking);

            DialogProbe.ButtonLabelled(dialog, Strings.DiscardDiscard).IsDefault.ShouldBeFalse();
            DialogProbe.ButtonLabelled(dialog, Strings.DiscardSave).IsDefault.ShouldBeTrue();
            DialogProbe.ButtonLabelled(dialog, Strings.Cancel).IsCancel.ShouldBeTrue();

            dialog.Close();

            Dispatcher.UIThread.RunJobs();

            Answer(asking);

            owner.Close();
        });

    [ Fact ]
    public Task ThePromptIsAFixedWidthModalWindowOverItsOwner()
        => HeadlessSession.RunAsync(() =>
        {
            Window owner = ShowOwner();
            Window dialog = Ask(ServiceOver(owner), owner, canSave: true, out Task<DiscardChoice> asking);

            dialog.Title.ShouldBe(Strings.AppTitle);
            dialog.Width.ShouldBe(340);
            dialog.CanResize.ShouldBeFalse();
            dialog.CanMinimize.ShouldBeFalse();
            dialog.ShowInTaskbar.ShouldBeFalse();
            dialog.GetVisualDescendants().OfType<TextBlock>().ShouldContain(text => text.Text == Strings.DiscardHeading);

            dialog.Close();

            Dispatcher.UIThread.RunJobs();

            Answer(asking);

            owner.Close();
        });
}
