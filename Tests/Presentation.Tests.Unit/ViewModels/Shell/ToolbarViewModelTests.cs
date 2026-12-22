namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.ViewModels.Shell;

public sealed class ToolbarViewModelTests
{
    private static readonly Tag Alpha = DocumentFixture.Alpha;

    private static async Task<(DocumentFixture Fixture, ToolbarViewModel Toolbar)> OpenedAsync()
    {
        DocumentFixture f = await DocumentFixture.CreateAsync();

        await f.RunAsync(f.Service.LoadDemoCommand);

        return (f, new ToolbarViewModel(f.View, f.Tags));
    }

    [ Theory ]
    [ InlineData("Hierarchical") ]
    [ InlineData("Circular") ]
    public Task ALayoutButtonSwitches(string name)
        => HeadlessSession.RunAsync(async () =>
        {
            (DocumentFixture f, ToolbarViewModel toolbar) = await OpenedAsync();
            LayoutKind kind = LayoutKind.FromName(name);

            toolbar.IsForceDirected.ShouldBeTrue();

            await f.FinishAsync(toolbar.SwitchLayoutCommand.ExecuteAsync(kind));

            f.View.Kind.ShouldBe(kind);
            toolbar.IsForceDirected.ShouldBeFalse();
            toolbar.IsHierarchical.ShouldBe(kind == LayoutKind.Hierarchical);
            toolbar.IsCircular.ShouldBe(kind == LayoutKind.Circular);
        });

    [ Fact ]
    public Task TheActiveButtonRunsItAgain()
        => HeadlessSession.RunAsync(async () =>
        {
            (DocumentFixture f, ToolbarViewModel toolbar) = await OpenedAsync();
            int runs = f.Harness.Runs.Count;

            await f.FinishAsync(toolbar.SwitchLayoutCommand.ExecuteAsync(LayoutKind.ForceDirected));

            f.Harness.Runs.Count.ShouldBe(runs + 1);
            toolbar.IsForceDirected.ShouldBeTrue();
        });

    [ Fact ]
    public Task SwitchingWorksWithNothingOpen()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            ToolbarViewModel toolbar = new(f.View, f.Tags);
            List<string?> changed = [];

            toolbar.PropertyChanged += (_, change) => changed.Add(change.PropertyName);

            await toolbar.SwitchLayoutCommand.ExecuteAsync(LayoutKind.Circular);

            toolbar.IsCircular.ShouldBeTrue();
            changed.ShouldContain(nameof(ToolbarViewModel.IsCircular));
            changed.ShouldContain(nameof(ToolbarViewModel.IsForceDirected));
        });

    [ Fact ]
    public Task OpeningAFileMovesTheHighlight()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            ToolbarViewModel toolbar = new(f.View, f.Tags);

            f.OpenResult = new OpenedGraph(new GraphDocument(TagGraph.From([ Alpha ], []), LayoutKind.Circular), []);

            toolbar.IsForceDirected.ShouldBeTrue();

            await f.RunAsync(f.Service.OpenCommand);

            toolbar.IsCircular.ShouldBeTrue();
            toolbar.IsForceDirected.ShouldBeFalse();
        });

    [ Fact ]
    public Task AClickDuringASlowLayoutCounts()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            ToolbarViewModel toolbar = new(f.View, f.Tags);

            Task loading = f.Service.LoadDemoCommand.ExecuteAsync(null);

            // As a click gives it: the command's own gate decides, which ExecuteAsync does not consult.
            System.Windows.Input.ICommand command = toolbar.SwitchLayoutCommand;

            command.Execute(LayoutKind.Circular);

            Task first = toolbar.SwitchLayoutCommand.ExecutionTask.ShouldNotBeNull();

            first.IsCompleted.ShouldBeFalse();
            command.CanExecute(LayoutKind.Hierarchical).ShouldBeTrue();

            command.Execute(LayoutKind.Hierarchical);

            Task second = toolbar.SwitchLayoutCommand.ExecutionTask.ShouldNotBeNull();

            f.Harness.Runs.Count.ShouldBe(3);
            f.View.Kind.ShouldBe(LayoutKind.Hierarchical);
            toolbar.IsHierarchical.ShouldBeTrue();

            await f.FinishAsync(loading);
            await f.FinishAsync(first);
            await f.FinishAsync(second);
        });

    [ Fact ]
    public Task TheMinusButtonGoesBelowHalf()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            ToolbarViewModel toolbar = new(f.View, f.Tags);

            f.View.Viewport = new GraphViewport(0.5, 0, 0);

            toolbar.ZoomOutCommand.Execute(null);

            toolbar.ZoomText.ShouldBe("43%");

            for (int press = 0; press < 30; press++)
            {
                toolbar.ZoomOutCommand.Execute(null);
            }

            toolbar.ZoomText.ShouldBe("10%");
            f.View.Viewport.Zoom.ShouldBe(GraphViewport.MinimumZoom);
        });

    [ Fact ]
    public Task ThePlusButtonStopsAtThreeHundredPercent()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            ToolbarViewModel toolbar = new(f.View, f.Tags);

            toolbar.ZoomInCommand.Execute(null);

            toolbar.ZoomText.ShouldBe("115%");

            for (int press = 0; press < 30; press++)
            {
                toolbar.ZoomInCommand.Execute(null);
            }

            toolbar.ZoomText.ShouldBe("300%");
        });

    [ Theory ]
    [ InlineData(1.0, "100%") ]
    [ InlineData(0.874, "87%") ]
    [ InlineData(0.875, "88%") ]
    [ InlineData(0.1, "10%") ]
    public Task TheZoomTextFollowsTheViewport(double zoom, string expected)
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            ToolbarViewModel toolbar = new(f.View, f.Tags);
            List<string?> changed = [];

            toolbar.PropertyChanged += (_, change) => changed.Add(change.PropertyName);

            f.View.Viewport = new GraphViewport(zoom, 5, 5);

            toolbar.ZoomText.ShouldBe(expected);
            changed.ShouldContain(nameof(ToolbarViewModel.ZoomText));
        });

    [ Fact ]
    public Task FitBringsTheGraphIntoView()
        => HeadlessSession.RunAsync(async () =>
        {
            (DocumentFixture f, ToolbarViewModel toolbar) = await OpenedAsync();

            f.View.Viewport = new GraphViewport(3, 900, 900);

            toolbar.FitCommand.Execute(null);

            GraphScene scene = f.View.Scene.ShouldNotBeNull();

            f.View.Viewport.ShouldBe(GraphViewport.From(FitCalculator.Fit(new FitRequest(scene.Positions, scene.Sizes, 1000, 600))));
        });
}
