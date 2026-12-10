namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Views.Shell;

public sealed class MainWindowClosingTests
{
    [ Fact ]
    public Task ClosingWithoutChangesAsksNothing()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            MainWindow window = ShellProbe.Show(f);

            ShellProbe.Close(window);

            f.Asked.ShouldBeEmpty();
            window.IsVisible.ShouldBeFalse();
        });

    [ Theory ]
    [ InlineData(DiscardChoice.Cancel, false) ]
    [ InlineData(DiscardChoice.Discard, true) ]
    [ InlineData(DiscardChoice.Save, true) ]
    public Task ClosingWithChangesAsks(DiscardChoice answer, bool closes)
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.UntitledModifiedAsync();
            MainWindow window = ShellProbe.Show(f);

            f.Answer = answer;

            ShellProbe.Close(window);

            f.Asked.ShouldBe([ true ]);
            window.IsVisible.ShouldBe(!closes);

            if (answer == DiscardChoice.Save)
            {
                f.Saves.Count.ShouldBe(1);
            }

            if (!closes)
            {
                f.Service.IsModified.ShouldBeTrue();

                f.Answer = DiscardChoice.Discard;

                ShellProbe.Close(window);
            }
        });

    [ Fact ]
    public Task ClosingAgainWhileAskingStaysOpen()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.UntitledModifiedAsync();
            TaskCompletionSource<DiscardChoice> prompt = new();
            int asked = 0;

            f.Dialogs.AskToDiscardAsync(Arg.Any<bool>()).Returns(_ =>
            {
                asked++;

                return prompt.Task;
            });

            MainWindow window = ShellProbe.Show(f);

            ShellProbe.Close(window);

            asked.ShouldBe(1);
            f.Service.IsBusy.ShouldBeTrue();

            // The taskbar's close, with the prompt still up.
            ShellProbe.Close(window);

            asked.ShouldBe(1);
            window.IsVisible.ShouldBeTrue();

            prompt.SetResult(DiscardChoice.Cancel);
            Dispatcher.UIThread.RunJobs();

            window.IsVisible.ShouldBeTrue();
            f.Service.IsModified.ShouldBeTrue();
            f.Service.IsBusy.ShouldBeFalse();

            f.Dialogs.AskToDiscardAsync(Arg.Any<bool>()).Returns(Task.FromResult(DiscardChoice.Discard));

            ShellProbe.Close(window);

            window.IsVisible.ShouldBeFalse();
        });

    [ Fact ]
    public Task ACloseWhileACommandRunsIsRefusedWithoutAsking()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            TaskCompletionSource<GraphLocation?> picker = new();

            f.OpenGate = picker;

            MainWindow window = ShellProbe.Show(f);
            Task opening = f.Service.OpenCommand.ExecuteAsync(null);

            f.Service.IsBusy.ShouldBeTrue();

            // Nothing is modified, but a command is running: closing would pull the window from under it.
            ShellProbe.Close(window);

            window.IsVisible.ShouldBeTrue();
            f.Asked.ShouldBeEmpty();

            picker.SetResult(null);

            await f.FinishAsync(opening);

            ShellProbe.Close(window);

            window.IsVisible.ShouldBeFalse();
        });

    [ Fact ]
    public Task AFailedPromptReachesTheDispatcherAndLeavesTheWindowClosable()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.UntitledModifiedAsync();
            List<Exception> unhandled = [];

            void Catch(object? sender, DispatcherUnhandledExceptionEventArgs e)
            {
                unhandled.Add(e.Exception);
                e.Handled = true;
            }

            f.Dialogs.AskToDiscardAsync(Arg.Any<bool>()).Returns<Task<DiscardChoice>>(_ => throw new InvalidOperationException("The prompt broke."));

            MainWindow window = ShellProbe.Show(f);

            Dispatcher.UIThread.UnhandledException += Catch;

            try
            {
                ShellProbe.Close(window);
            }
            finally
            {
                Dispatcher.UIThread.UnhandledException -= Catch;
            }

            unhandled.ShouldHaveSingleItem().ShouldBeOfType<InvalidOperationException>();
            window.IsVisible.ShouldBeTrue();
            f.Service.IsBusy.ShouldBeFalse();

            f.Dialogs.AskToDiscardAsync(Arg.Any<bool>()).Returns(Task.FromResult(DiscardChoice.Discard));

            ShellProbe.Close(window);

            window.IsVisible.ShouldBeFalse();
        });

    [ Fact ]
    public Task AWindowThatMayCloseDoesNotAskAgain()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.UntitledModifiedAsync();
            MainWindow window = ShellProbe.Show(f);

            ShellProbe.Close(window);

            window.IsVisible.ShouldBeFalse();
            f.Asked.ShouldBe([ true ]);
        });
}
