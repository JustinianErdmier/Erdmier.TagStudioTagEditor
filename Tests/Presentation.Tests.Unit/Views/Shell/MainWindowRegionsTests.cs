namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Views.Shell;

public sealed class MainWindowRegionsTests
{
    private static readonly Point BesideTheMessage = new(200, 500);

    [ Fact ]
    public Task TheWindowHoldsTheToolbarAndTheStartMessageOverTheCanvas()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            MainWindow window = ShellProbe.Show(f);

            HeadlessFrames.Settle();

            window.GetVisualDescendants().OfType<ToolbarView>().Single().Bounds.Height.ShouldBe(44);

            CanvasOverlayView overlay = window.GetVisualDescendants().OfType<CanvasOverlayView>().Single();

            overlay.IsEffectivelyVisible.ShouldBeTrue();
            window.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text).ShouldContain(Strings.NothingOpenHeading);

            // Only the message takes a click; beside it the canvas hears the pointer.
            window.InputHitTest(BesideTheMessage).ShouldBeOfType<GraphCanvas>();

            ShellProbe.Close(window);
        });

    [ Fact ]
    public Task LoadDemoOnTheStartScreenIsDisabledWhileTheDemoLoadsThenTheMessageGoes()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            MainWindow window = ShellProbe.Show(f);

            f.DemoGate = new TaskCompletionSource<ErrorOr<GraphDocument>>();

            HeadlessFrames.Settle();

            Button loadDemo = DialogProbe.ButtonLabelled(window, Strings.LoadDemoButton);

            loadDemo.IsEffectivelyEnabled.ShouldBeTrue();

            DialogProbe.Click(window, Strings.LoadDemoButton);

            f.Service.IsBusy.ShouldBeTrue();
            loadDemo.IsEffectivelyEnabled.ShouldBeFalse();
            DialogProbe.ButtonLabelled(window, Strings.OpenButton).IsEffectivelyEnabled.ShouldBeFalse();

            f.DemoGate.SetResult(f.DemoResult);

            await f.FinishAsync(f.Service.LoadDemoCommand.ExecutionTask!);

            HeadlessFrames.Settle();

            f.Service.IsOpen.ShouldBeTrue();
            window.GetVisualDescendants().OfType<CanvasOverlayView>().Single().IsEffectivelyVisible.ShouldBeFalse();

            ShellProbe.Close(window);
        });
}
