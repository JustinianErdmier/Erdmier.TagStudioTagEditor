namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.ViewModels.Toasts;

public sealed class ToastHostViewModelTests
{
    private static void Pass(ManualTimeProvider time, TimeSpan by)
    {
        time.Advance(by);
        Dispatcher.UIThread.RunJobs();
    }

    [ Fact ]
    public Task AToastLastsThreeSeconds()
        => HeadlessSession.RunAsync(() =>
        {
            ManualTimeProvider time = new();
            ToastHostViewModel host = new(time);

            host.Show(ToastKind.Success, "first");
            Pass(time, TimeSpan.FromSeconds(1));
            host.Show(ToastKind.Warning, "second");

            Pass(time, TimeSpan.FromSeconds(1.9));
            host.Toasts.Select(toast => toast.Message).ShouldBe([ "first", "second" ]);

            Pass(time, TimeSpan.FromSeconds(0.1));
            host.Toasts.Select(toast => toast.Message).ShouldBe([ "second" ]);

            Pass(time, TimeSpan.FromSeconds(1));
            host.Toasts.ShouldBeEmpty();
        });

    [ Fact ]
    public Task DismissingTwiceIsHarmless()
        => HeadlessSession.RunAsync(() =>
        {
            ManualTimeProvider time = new();
            ToastHostViewModel host = new(time);

            host.Show(ToastKind.Error, "same");
            host.Show(ToastKind.Error, "same");

            Toast first = host.Toasts[0];
            Toast second = host.Toasts[1];

            host.DismissCommand.Execute(first);
            host.DismissCommand.Execute(first);
            host.Toasts.ShouldBe([ second ]);

            Pass(time, TimeSpan.FromSeconds(3));
            host.Toasts.ShouldBeEmpty();
        });

    [ Fact ]
    public Task ADismissedToastsTimerDoesNotTakeAnotherWithIt()
        => HeadlessSession.RunAsync(() =>
        {
            ManualTimeProvider time = new();
            ToastHostViewModel host = new(time);

            host.Show(ToastKind.Success, "same");
            Pass(time, TimeSpan.FromSeconds(2));
            host.Show(ToastKind.Success, "same");

            host.DismissCommand.Execute(host.Toasts[0]);
            Pass(time, TimeSpan.FromSeconds(1.5));

            host.Toasts.Count.ShouldBe(1);
        });
}
