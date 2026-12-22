namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.ViewModels.Graph;

public sealed class GraphViewModelTests
{
    private static readonly Tag Alpha = new() { Id = 1000, Name = "Alpha" };
    private static readonly Tag Beta = new() { Id = 1001, Name = "Beta" };
    private static readonly Tag Gamma = new() { Id = 1002, Name = "Gamma" };

    private static GraphDocument Document(params Tag[] tags) => new(TagGraph.From(tags, []), null);

    // A view model whose canvas is 1000 by 600 and which has opened Alpha, Beta and Gamma, the layout finished and fitted.
    private static async Task<(LayoutHarness Harness, GraphViewModel ViewModel)> OpenedAsync()
    {
        LayoutHarness harness = new();
        GraphViewModel viewModel = new(harness.Coordinator);

        await viewModel.ResizeCommand.ExecuteAsync(new Size(1000, 600));

        Task opening = viewModel.OpenAsync(Document(Alpha, Beta, Gamma));

        await harness.CompleteAsync(0);
        await opening;

        return (harness, viewModel);
    }

    [ Fact ]
    public Task OpeningClearsTheSelectionAndHover()
        => HeadlessSession.RunAsync(async () =>
        {
            (LayoutHarness harness, GraphViewModel viewModel) = await OpenedAsync();

            viewModel.SelectedTagId = Alpha.Id;
            viewModel.HoveredTagId = Beta.Id;

            Task opening = viewModel.OpenAsync(Document(Alpha, Beta));

            viewModel.SelectedTagId.ShouldBeNull();
            viewModel.HoveredTagId.ShouldBeNull();

            await harness.CompleteAsync(1);
            await opening;
        });

    [ Fact ]
    public Task OpeningFits()
        => HeadlessSession.RunAsync(async () =>
        {
            (LayoutHarness _, GraphViewModel viewModel) = await OpenedAsync();

            GraphScene scene = viewModel.Scene.ShouldNotBeNull();
            FittedView fitted = FitCalculator.Fit(new FitRequest(scene.Positions, scene.Sizes, 1000, 600));

            fitted.ShouldNotBe(new FittedView(1, 0, 0));
            viewModel.Viewport.ShouldBe(GraphViewport.From(fitted));
        });

    [ Fact ]
    public Task FitLeavesOutTagsThatAreNotInTheGraph()
        => HeadlessSession.RunAsync(async () =>
        {
            (LayoutHarness _, GraphViewModel viewModel) = await OpenedAsync();

            // The scene keeps Gamma's position until the layout of the edit arrives, so only the graph can say it has gone.
            _ = viewModel.EditAsync(TagGraph.From([ Alpha, Beta ], []));

            GraphScene scene = viewModel.Scene.ShouldNotBeNull();

            scene.Positions.ContainsKey(Gamma.Id).ShouldBeTrue();

            viewModel.Fit();

            Dictionary<int, Point2> placed = new() { [ Alpha.Id ] = scene.Positions[ Alpha.Id ], [ Beta.Id ] = scene.Positions[ Beta.Id ] };

            viewModel.Viewport.ShouldBe(GraphViewport.From(FitCalculator.Fit(new FitRequest(placed, scene.Sizes, 1000, 600))));
        });

    [ Fact ]
    public Task AnEditKeepsTheViewport()
        => HeadlessSession.RunAsync(async () =>
        {
            (LayoutHarness harness, GraphViewModel viewModel) = await OpenedAsync();

            GraphViewport panned = new(1.5, 20, 30);

            viewModel.Viewport = panned;

            Task editing = viewModel.EditAsync(TagGraph.From([ Alpha, Beta, Gamma, new Tag { Id = 1003, Name = "Delta" } ], []));

            await harness.CompleteAsync(1);
            await editing;

            harness.Runs.Count.ShouldBe(2);
            viewModel.Viewport.ShouldBe(panned);
        });

    [ Fact ]
    public Task DeletingTheSelectedTagDeselects()
        => HeadlessSession.RunAsync(async () =>
        {
            (LayoutHarness harness, GraphViewModel viewModel) = await OpenedAsync();

            viewModel.SelectedTagId = Alpha.Id;
            viewModel.HoveredTagId = Beta.Id;

            _ = viewModel.EditAsync(TagGraph.From([ Beta, Gamma ], []));

            viewModel.SelectedTagId.ShouldBeNull();
            viewModel.HoveredTagId.ShouldBe(Beta.Id);

            _ = viewModel.EditAsync(TagGraph.From([ Gamma ], []));

            viewModel.HoveredTagId.ShouldBeNull();

            await harness.CompleteAsync(2);
        });

    [ Fact ]
    public Task ClosingResetsTheView()
        => HeadlessSession.RunAsync(async () =>
        {
            (LayoutHarness _, GraphViewModel viewModel) = await OpenedAsync();

            viewModel.SelectedTagId = Alpha.Id;
            viewModel.HoveredTagId = Beta.Id;
            viewModel.Viewport.ShouldNotBe(GraphViewport.Default);

            viewModel.Close();

            viewModel.Scene.ShouldBeNull();
            viewModel.SelectedTagId.ShouldBeNull();
            viewModel.HoveredTagId.ShouldBeNull();
            viewModel.Viewport.ShouldBe(GraphViewport.Default);
        });

    [ Fact ]
    public Task PropertyChangesFollowTheCoordinator()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            GraphViewModel viewModel = new(harness.Coordinator);
            List<string?> changed = [];

            viewModel.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

            await viewModel.ResizeCommand.ExecuteAsync(new Size(1000, 600));

            Task opening = viewModel.OpenAsync(Document(Alpha, Beta));

            changed.ShouldContain(nameof(GraphViewModel.Scene));
            viewModel.Scene.ShouldBeSameAs(harness.Coordinator.Scene);

            await harness.AdvanceAsync(TimeSpan.FromMilliseconds(300));

            changed.ShouldContain(nameof(GraphViewModel.IsArranging));
            viewModel.IsArranging.ShouldBeTrue();

            await harness.CompleteAsync(0);
            await opening;

            viewModel.IsArranging.ShouldBeFalse();

            Task switching = viewModel.SwitchToAsync(LayoutKind.Hierarchical);

            changed.ShouldContain(nameof(GraphViewModel.Kind));
            viewModel.Kind.ShouldBe(LayoutKind.Hierarchical);

            await harness.CompleteAsync(1);
            await switching;
        });

    [ Fact ]
    public Task AZeroSizeDoesNotLoseTheFit()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            GraphViewModel viewModel = new(harness.Coordinator);

            // A minimised window reports no size at all.
            await viewModel.ResizeCommand.ExecuteAsync(new Size(1000, 600));
            await viewModel.ResizeCommand.ExecuteAsync(new Size(0, 0));

            Task opening = viewModel.OpenAsync(Document(Alpha, Beta));

            await harness.CompleteAsync(0);
            await opening;

            GraphScene scene = viewModel.Scene.ShouldNotBeNull();

            viewModel.Viewport.ShouldBe(GraphViewport.From(FitCalculator.Fit(new FitRequest(scene.Positions, scene.Sizes, 1000, 600))));
        });

    [ Fact ]
    public Task AResizeDuringALongLayoutIsNotDropped()
        => HeadlessSession.RunAsync(async () =>
        {
            (LayoutHarness harness, GraphViewModel viewModel) = await OpenedAsync();

            viewModel.ResizeCommand.Execute(new Size(900, 500));
            viewModel.ResizeCommand.Execute(new Size(800, 400));

            await harness.AdvanceAsync(TimeSpan.FromMilliseconds(150));

            harness.Runs.Count.ShouldBe(2);
            harness.Runs[1].Request.CanvasWidth.ShouldBe(800);
            harness.Runs[1].Request.CanvasHeight.ShouldBe(400);
        });

    [ Fact ]
    public Task OpeningAnEmptyGraphResetsTheViewport()
        => HeadlessSession.RunAsync(async () =>
        {
            (LayoutHarness harness, GraphViewModel viewModel) = await OpenedAsync();

            viewModel.Viewport = new GraphViewport(1.5, 20, 30);

            // Nothing is laid out, so nothing will fit the view, and the old one would be left pointing at nothing.
            await viewModel.OpenAsync(Document());

            harness.Runs.Count.ShouldBe(1);
            viewModel.Viewport.ShouldBe(GraphViewport.Default);
        });

    [ Fact ]
    public Task ZoomingKeepsTheCentreStill()
        => HeadlessSession.RunAsync(async () =>
        {
            GraphViewModel viewModel = new(new LayoutHarness().Coordinator);

            await viewModel.ResizeCommand.ExecuteAsync(new Size(800, 600));

            viewModel.Viewport = new GraphViewport(1.3, 37, -12);

            Point2 centre = viewModel.Viewport.ToGraph(new Point2(400, 300));

            viewModel.ZoomBy(GraphViewport.ButtonOut);

            viewModel.Viewport.Zoom.ShouldBe(1.3 * GraphViewport.ButtonOut, 1e-9);

            Point2 after = viewModel.Viewport.ToScreen(centre);

            after.X.ShouldBe(400, 1e-9);
            after.Y.ShouldBe(300, 1e-9);
        });

    [ Fact ]
    public Task ZoomingWithoutACanvasSizeChangesNothing()
        => HeadlessSession.RunAsync(() =>
        {
            GraphViewModel viewModel = new(new LayoutHarness().Coordinator);

            viewModel.Viewport = new GraphViewport(1.3, 37, -12);
            viewModel.ZoomBy(GraphViewport.ButtonIn);

            viewModel.Viewport.ShouldBe(new GraphViewport(1.3, 37, -12));
        });

    [ Theory ]
    [ InlineData(1) ]
    [ InlineData(0.5) ]
    public Task SelectingUnderTheSidebarPansClear(double zoom)
        => HeadlessSession.RunAsync(async () =>
        {
            (LayoutHarness _, GraphViewModel viewModel) = await OpenedAsync();

            double right = RightOf(viewModel, Beta);

            viewModel.Viewport = new GraphViewport(zoom, 900 - right * zoom, 40);
            viewModel.SelectedTagId = Beta.Id;

            viewModel.Viewport.Zoom.ShouldBe(zoom);
            viewModel.Viewport.PanY.ShouldBe(40);
            viewModel.Viewport.ToScreen(new Point2(right, 0)).X.ShouldBe(1000 - 294, 1e-9);

            GraphViewport panned = viewModel.Viewport;

            viewModel.SelectedTagId = null;

            viewModel.Viewport.ShouldBe(panned);
        });

    [ Fact ]
    public Task ATagClearOfTheSidebarDoesNotMove()
        => HeadlessSession.RunAsync(async () =>
        {
            (LayoutHarness _, GraphViewModel viewModel) = await OpenedAsync();

            GraphViewport before = new(1, 706 - RightOf(viewModel, Beta), 0);

            viewModel.Viewport = before;
            viewModel.SelectedTagId = Beta.Id;

            viewModel.Viewport.ShouldBe(before);
        });

    [ Fact ]
    public Task ATagWithNoPositionMovesNothing()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            GraphViewModel viewModel = new(harness.Coordinator);

            await viewModel.ResizeCommand.ExecuteAsync(new Size(1000, 600));

            _ = viewModel.OpenAsync(Document(Alpha));

            viewModel.Viewport = new GraphViewport(1, 5000, 0);
            viewModel.SelectedTagId = Alpha.Id;

            viewModel.Viewport.ShouldBe(new GraphViewport(1, 5000, 0));

            await harness.CompleteAsync(0);
        });

    [ Fact ]
    public Task AnEditThatKeepsTheSelectionDoesNotPan()
        => HeadlessSession.RunAsync(async () =>
        {
            (LayoutHarness harness, GraphViewModel viewModel) = await OpenedAsync();

            viewModel.SelectedTagId = Beta.Id;

            GraphViewport underTheSidebar = new(1, 900 - RightOf(viewModel, Beta), 0);

            viewModel.Viewport = underTheSidebar;

            Task editing = viewModel.EditAsync(TagGraph.From([ Alpha, Beta ], []));

            await harness.CompleteAsync(1);
            await editing;

            viewModel.Viewport.ShouldBe(underTheSidebar);
        });

    [ Fact ]
    public Task FitLeavesRoomForTheSidebar()
        => HeadlessSession.RunAsync(async () =>
        {
            (LayoutHarness _, GraphViewModel viewModel) = await OpenedAsync();

            GraphScene scene = viewModel.Scene.ShouldNotBeNull();

            viewModel.SelectedTagId = Alpha.Id;
            viewModel.Fit();

            viewModel.Viewport.ShouldBe(GraphViewport.From(FitCalculator.Fit(new FitRequest(scene.Positions, scene.Sizes, 730, 600))));
        });

    [ Fact ]
    public Task OpeningAfterASelectionFitsTheWholeWidth()
        => HeadlessSession.RunAsync(async () =>
        {
            (LayoutHarness harness, GraphViewModel viewModel) = await OpenedAsync();

            viewModel.SelectedTagId = Alpha.Id;

            Task opening = viewModel.OpenAsync(Document(Alpha, Beta));

            await harness.CompleteAsync(1);
            await opening;

            GraphScene scene = viewModel.Scene.ShouldNotBeNull();

            viewModel.Viewport.ShouldBe(GraphViewport.From(FitCalculator.Fit(new FitRequest(scene.Positions, scene.Sizes, 1000, 600))));
        });

    [ Fact ]
    public Task TheZoomButtonsUseTheVisibleCentre()
        => HeadlessSession.RunAsync(async () =>
        {
            (LayoutHarness _, GraphViewModel viewModel) = await OpenedAsync();

            viewModel.SelectedTagId = Alpha.Id;

            Point2 centre = viewModel.Viewport.ToGraph(new Point2(365, 300));

            viewModel.ZoomBy(GraphViewport.ButtonIn);

            Point2 after = viewModel.Viewport.ToScreen(centre);

            after.X.ShouldBe(365, 1e-9);
            after.Y.ShouldBe(300, 1e-9);
        });

    [ Fact ]
    public Task ACanvasNarrowerThanTheSidebarStillFits()
        => HeadlessSession.RunAsync(async () =>
        {
            (LayoutHarness _, GraphViewModel viewModel) = await OpenedAsync();

            // A later size waits for the resize pause on a clock that stands still, so it is not awaited; the view model keeps it at once.
            viewModel.ResizeCommand.Execute(new Size(200, 600));

            viewModel.SelectedTagId = Alpha.Id;

            Should.NotThrow(viewModel.Fit);
            viewModel.Viewport.Zoom.ShouldBeGreaterThan(0);
        });

    private static double RightOf(GraphViewModel viewModel, Tag tag)
    {
        GraphScene scene = viewModel.Scene.ShouldNotBeNull();

        return scene.Positions[tag.Id].X + scene.Sizes[tag.Id].Width / 2;
    }
}
