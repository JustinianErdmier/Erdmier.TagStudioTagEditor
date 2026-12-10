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
