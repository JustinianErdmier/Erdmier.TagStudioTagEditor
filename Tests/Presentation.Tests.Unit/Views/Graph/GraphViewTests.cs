namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Views.Graph;

public sealed class GraphViewTests
{
    private static readonly Tag Alpha = new() { Id = 1000, Name = "Alpha" };
    private static readonly Tag Beta = new() { Id = 1001, Name = "Beta" };

    private static GraphDocument Document() => new(TagGraph.From([ Alpha, Beta ], []), null);

    private static Window Show(GraphViewModel viewModel, GraphView view)
    {
        view.DataContext = viewModel;

        Window window = new() { Width = 640, Height = 480, Content = view };

        window.Show();

        Dispatcher.UIThread.RunJobs();

        return window;
    }

    [ Fact ]
    public Task TheCanvasAndTheViewModelShareTheirState()
        => HeadlessSession.RunAsync(() =>
        {
            LayoutHarness harness = new();
            GraphViewModel viewModel = new(harness.Coordinator);
            GraphView view = new();
            Window window = Show(viewModel, view);
            GraphCanvas canvas = view.Surface;

            // From the view model to the canvas.
            GraphViewport viewport = new(2, 10, 20);

            viewModel.Viewport = viewport;
            viewModel.SelectedTagId = 7;
            viewModel.HoveredTagId = 8;

            canvas.Viewport.ShouldBe(viewport);
            canvas.SelectedTagId.ShouldBe(7);
            canvas.HoveredTagId.ShouldBe(8);

            // From the canvas to the view model.
            GraphViewport panned = new(0.5, -4, 6);

            canvas.SetCurrentValue(GraphCanvas.ViewportProperty, panned);
            canvas.SetCurrentValue(GraphCanvas.SelectedTagIdProperty, 9);
            canvas.SetCurrentValue(GraphCanvas.HoveredTagIdProperty, null);

            viewModel.Viewport.ShouldBe(panned);
            viewModel.SelectedTagId.ShouldBe(9);
            viewModel.HoveredTagId.ShouldBeNull();

            window.Close();
        });

    [ Fact ]
    public Task TheCanvasShowsTheScene()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            GraphViewModel viewModel = new(harness.Coordinator);
            GraphView view = new();
            Window window = Show(viewModel, view);

            Task opening = viewModel.OpenAsync(Document());

            view.Surface.Scene.ShouldBeSameAs(viewModel.Scene);

            await harness.CompleteAsync(0);
            await opening;

            view.Surface.Scene.ShouldBeSameAs(viewModel.Scene);
            view.Surface.Scene!.Positions.Count.ShouldBe(2);

            window.Close();
        });

    [ Fact ]
    public Task AResizeReachesTheCoordinator()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            GraphViewModel viewModel = new(harness.Coordinator);
            GraphView view = new();
            Window window = Show(viewModel, view);

            _ = viewModel.OpenAsync(Document());

            harness.Runs.Count.ShouldBe(1);
            harness.Runs[0].Request.CanvasWidth.ShouldBe(640);
            harness.Runs[0].Request.CanvasHeight.ShouldBe(480);

            window.Width = 800;
            Dispatcher.UIThread.RunJobs();

            await harness.AdvanceAsync(TimeSpan.FromMilliseconds(150));

            harness.Runs.Count.ShouldBe(2);
            harness.Runs[1].Request.CanvasWidth.ShouldBe(800);

            window.Close();
        });

    [ Fact ]
    public Task ProgressShowsWhileArranging()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            GraphViewModel viewModel = new(harness.Coordinator);
            GraphView view = new();
            Window window = Show(viewModel, view);

            view.Progress.IsVisible.ShouldBeFalse();
            view.Progress.IsIndeterminate.ShouldBeTrue();

            Task opening = viewModel.OpenAsync(Document());

            view.Progress.IsVisible.ShouldBeFalse();

            await harness.AdvanceAsync(TimeSpan.FromMilliseconds(300));

            view.Progress.IsVisible.ShouldBeTrue();

            await harness.CompleteAsync(0);
            await opening;

            view.Progress.IsVisible.ShouldBeFalse();

            window.Close();
        });
}
