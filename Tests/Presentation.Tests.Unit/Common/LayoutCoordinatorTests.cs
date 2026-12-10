namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Common;

public sealed class LayoutCoordinatorTests
{
    // Widths are 10 per letter: "Alpha" is 82 wide, "Al" is 52, and "A" is 50 (the minimum).
    private static readonly Tag Alpha = new() { Id = 1000, Name = "Alpha" };
    private static readonly Tag Beta = new() { Id = 1001, Name = "Beta" };
    private static readonly Tag Gamma = new() { Id = 1002, Name = "Gamma" };
    private static readonly Tag Delta = new() { Id = 1003, Name = "Delta" };

    private static TagGraph Graph(params Tag[] tags) => TagGraph.From(tags, []);

    // Alpha is a child of Beta; Gamma is a child of Delta.
    private static TagGraph TwoPairs(Tag? alpha = null)
        => TagGraph.From([ alpha ?? Alpha, Beta, Gamma, Delta ], [ new TagLink(Alpha.Id, Beta.Id), new TagLink(Gamma.Id, Delta.Id) ]);

    private static TimeSpan Ms(int milliseconds) => TimeSpan.FromMilliseconds(milliseconds);

    // Opening

    [ Fact ]
    public Task OpeningRunsAFreshLayoutAndFits()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);

            Task opening = harness.Coordinator.OpenAsync(TwoPairs(), null);

            harness.Runs.Count.ShouldBe(1);
            harness.Runs[0].Request.Kind.ShouldBe(LayoutKind.ForceDirected);
            harness.Runs[0].Request.Previous.ShouldBeNull();
            harness.Runs[0].Request.Affected.ShouldBeNull();
            harness.Runs[0].Request.CanvasWidth.ShouldBe(1000);
            harness.Runs[0].Request.CanvasHeight.ShouldBe(600);
            harness.Runs[0].Request.Sizes[Alpha.Id].ShouldBe(new NodeSize(82, 30));
            harness.Coordinator.Scene.ShouldNotBeNull().Positions.ShouldBeEmpty();
            harness.FitScenes.ShouldBeEmpty();

            await harness.CompleteAsync(0);

            opening.IsCompletedSuccessfully.ShouldBeTrue();
            harness.FitScenes.Count.ShouldBe(1);
            harness.FitScenes[0].ShouldBeSameAs(harness.Coordinator.Scene);
            harness.Coordinator.Scene!.Positions.Count.ShouldBe(4);
        });

    [ Fact ]
    public Task ASizeIsAtLeastFiftyWide()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);

            _ = harness.Coordinator.OpenAsync(Graph(new Tag { Id = 1000, Name = "A" }), null);

            harness.Runs[0].Request.Sizes[1000].ShouldBe(new NodeSize(50, 30));
        });

    [ Fact ]
    public Task OpeningKeepsTheKindWhenTheFileNamesNone()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);

            _ = harness.Coordinator.OpenAsync(TwoPairs(), LayoutKind.Hierarchical);
            await harness.CompleteAsync(0);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);

            harness.Runs[1].Request.Kind.ShouldBe(LayoutKind.Hierarchical);
            harness.Coordinator.Kind.ShouldBe(LayoutKind.Hierarchical);
        });

    [ Fact ]
    public Task OpeningWaitsForACanvasSize()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();

            Task opening = harness.Coordinator.OpenAsync(TwoPairs(), null);

            harness.Runs.ShouldBeEmpty();
            harness.Coordinator.Scene.ShouldNotBeNull();
            opening.IsCompletedSuccessfully.ShouldBeTrue();

            Task resizing = harness.Coordinator.ResizeAsync(800, 500);

            harness.Runs.Count.ShouldBe(1);
            harness.Runs[0].Request.CanvasWidth.ShouldBe(800);

            await harness.CompleteAsync(0);

            resizing.IsCompletedSuccessfully.ShouldBeTrue();
            harness.FitScenes.Count.ShouldBe(1);
        });

    [ Fact ]
    public Task AnEmptyGraphRunsNoLayout()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);

            Task opening = harness.Coordinator.OpenAsync(TagGraph.Empty, null);

            opening.IsCompletedSuccessfully.ShouldBeTrue();
            harness.Runs.ShouldBeEmpty();
            harness.Coordinator.Scene.ShouldNotBeNull().Positions.ShouldBeEmpty();
        });

    [ Fact ]
    public Task ClosingClearsTheScene()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.CompleteAsync(0);

            harness.Coordinator.Close();

            harness.Coordinator.Scene.ShouldBeNull();
            harness.Coordinator.IsArranging.ShouldBeFalse();
        });

    [ Fact ]
    public Task OpeningAnotherGraphShowsNoOldPositions()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.CompleteAsync(0);

            TagGraph other = Graph(Alpha, Beta);
            _ = harness.Coordinator.OpenAsync(other, null);

            harness.Coordinator.Scene!.Graph.ShouldBeSameAs(other);
            harness.Coordinator.Scene.Positions.ShouldBeEmpty();
            harness.Coordinator.Scene.Routes.ShouldBeEmpty();
        });

    // Edits

    [ Fact ]
    public Task AnAliasRunsNoLayoutButUpdatesTheScene()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.CompleteAsync(0);
            GraphScene before = harness.Coordinator.Scene!;

            TagGraph edited = TwoPairs(Alpha with { Aliases = [ "First" ] });
            Task editing = harness.Coordinator.EditAsync(edited);

            editing.IsCompletedSuccessfully.ShouldBeTrue();
            harness.Runs.Count.ShouldBe(1);
            harness.Coordinator.Scene!.Graph.ShouldBeSameAs(edited);
            harness.Coordinator.Scene.Positions.ShouldBeSameAs(before.Positions);
            harness.Coordinator.Scene.Routes.ShouldBeSameAs(before.Routes);
        });

    [ Fact ]
    public Task ARenameRunsAWarmLayoutWithoutFit()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.CompleteAsync(0);
            GraphScene before = harness.Coordinator.Scene!;

            TagGraph edited = TwoPairs(Alpha with { Name = "Al" });
            Task editing = harness.Coordinator.EditAsync(edited);

            harness.Runs.Count.ShouldBe(2);
            harness.Runs[1].Request.Kind.ShouldBe(LayoutKind.ForceDirected);
            harness.Runs[1].Request.Previous.ShouldBeSameAs(before.Positions);
            harness.Runs[1].Request.Affected.ShouldNotBeNull().OrderBy(id => id).ToArray().ShouldBe([ Alpha.Id, Beta.Id ]);
            harness.Runs[1].Request.Sizes[Alpha.Id].Width.ShouldBe(52);

            await harness.CompleteAsync(1);

            editing.IsCompletedSuccessfully.ShouldBeTrue();
            harness.FitScenes.Count.ShouldBe(1);
        });

    [ Fact ]
    public Task AnEditToHierarchicalRunsFreshWithoutFit()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), LayoutKind.Hierarchical);
            await harness.CompleteAsync(0);

            _ = harness.Coordinator.EditAsync(TwoPairs(Alpha with { Name = "Al" }));

            harness.Runs.Count.ShouldBe(2);
            harness.Runs[1].Request.Previous.ShouldBeNull();
            harness.Runs[1].Request.Affected.ShouldBeNull();

            await harness.CompleteAsync(1);

            harness.FitScenes.Count.ShouldBe(1);
        });

    [ Fact ]
    public Task TheFirstTagFits()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TagGraph.Empty, null);

            _ = harness.Coordinator.EditAsync(Graph(Alpha));

            harness.Runs.Count.ShouldBe(1);
            harness.Runs[0].Request.Previous.ShouldBeNull();

            await harness.CompleteAsync(0);

            harness.FitScenes.Count.ShouldBe(1);
        });

    [ Fact ]
    public Task DeletingTheLastTagClearsThePositions()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(Graph(Alpha), null);
            await harness.CompleteAsync(0);

            Task editing = harness.Coordinator.EditAsync(TagGraph.Empty);

            editing.IsCompletedSuccessfully.ShouldBeTrue();
            harness.Runs.Count.ShouldBe(1);
            harness.Coordinator.Scene.ShouldNotBeNull().Positions.ShouldBeEmpty();
            harness.Coordinator.Scene.Routes.ShouldBeEmpty();
        });

    [ Fact ]
    public Task DeletingTheLastTagDropsAPendingLayout()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            Task opening = harness.Coordinator.OpenAsync(Graph(Alpha), null);

            _ = harness.Coordinator.EditAsync(TagGraph.Empty);

            harness.Runs[0].Token.IsCancellationRequested.ShouldBeTrue();

            await harness.CompleteAsync(0);

            opening.IsCompletedSuccessfully.ShouldBeTrue();
            harness.Coordinator.Scene!.Positions.ShouldBeEmpty();
            harness.FitScenes.ShouldBeEmpty();
        });

    [ Fact ]
    public Task AnEditKeepsPositionsUntilTheNewLayout()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.CompleteAsync(0);
            IReadOnlyDictionary<int, Point2> before = harness.Coordinator.Scene!.Positions;

            _ = harness.Coordinator.EditAsync(TwoPairs(Alpha with { Name = "Al" }));

            harness.Coordinator.Scene!.Positions.ShouldBeSameAs(before);
            harness.Coordinator.Scene.Names[Alpha.Id].ShouldBe("Al");
            harness.Coordinator.Scene.Sizes[Alpha.Id].Width.ShouldBe(52);

            await harness.CompleteAsync(1);

            harness.Coordinator.Scene!.Positions.ShouldNotBeSameAs(before);
            harness.Coordinator.Scene.Positions[Alpha.Id].ShouldBe(new Point2(Alpha.Id * 10, 1));
        });

    // Superseding

    [ Fact ]
    public Task AStaleResultIsDropped()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            Task opening = harness.Coordinator.OpenAsync(TwoPairs(), null);
            Task switching = harness.Coordinator.SwitchToAsync(LayoutKind.Circular);

            harness.Runs[0].Token.IsCancellationRequested.ShouldBeTrue();

            await harness.CompleteAsync(0);

            opening.IsCompletedSuccessfully.ShouldBeTrue();
            switching.IsCompleted.ShouldBeFalse();
            harness.Coordinator.Scene!.Positions.ShouldBeEmpty();
            harness.FitScenes.ShouldBeEmpty();

            await harness.CompleteAsync(1);

            switching.IsCompletedSuccessfully.ShouldBeTrue();
            harness.Coordinator.Scene!.Positions[Alpha.Id].Y.ShouldBe(1);
        });

    [ Fact ]
    public Task AnEditDuringAWarmRunKeepsItsAffectedTags()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.CompleteAsync(0);
            IReadOnlyDictionary<int, Point2> shown = harness.Coordinator.Scene!.Positions;

            _ = harness.Coordinator.EditAsync(TwoPairs(Alpha with { Name = "Al" }));
            _ = harness.Coordinator.EditAsync(TagGraph.From([ Alpha with { Name = "Al" }, Beta, Gamma with { Name = "Ga" }, Delta ], TwoPairs().Links));

            harness.Runs.Count.ShouldBe(3);
            harness.Runs[1].Token.IsCancellationRequested.ShouldBeTrue();
            harness.Runs[2].Request.Previous.ShouldBeSameAs(shown);
            harness.Runs[2].Request.Affected.ShouldNotBeNull().OrderBy(id => id).ToArray().ShouldBe([ Alpha.Id, Beta.Id, Gamma.Id, Delta.Id ]);

            await harness.CompleteAsync(2);

            harness.FitScenes.Count.ShouldBe(1);
        });

    [ Fact ]
    public Task AnEditDuringAFreshRunIsFreshAndFits()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);

            _ = harness.Coordinator.EditAsync(TwoPairs(Alpha with { Name = "Al" }));

            harness.Runs.Count.ShouldBe(2);
            harness.Runs[0].Token.IsCancellationRequested.ShouldBeTrue();
            harness.Runs[1].Request.Previous.ShouldBeNull();
            harness.Runs[1].Request.Affected.ShouldBeNull();

            await harness.CompleteAsync(1);

            harness.FitScenes.Count.ShouldBe(1);
        });

    [ Fact ]
    public Task AnEditAfterSwitchingIsNotWarmFromAnotherLayout()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), LayoutKind.Hierarchical);
            await harness.CompleteAsync(0);
            _ = harness.Coordinator.SwitchToAsync(LayoutKind.ForceDirected);

            _ = harness.Coordinator.EditAsync(TwoPairs(Alpha with { Name = "Al" }));

            harness.Runs.Count.ShouldBe(3);
            harness.Runs[2].Request.Kind.ShouldBe(LayoutKind.ForceDirected);
            harness.Runs[2].Request.Previous.ShouldBeNull();
            harness.Runs[2].Request.Affected.ShouldBeNull();

            await harness.CompleteAsync(2);

            harness.FitScenes.Count.ShouldBe(2);
        });

    [ Fact ]
    public Task AnEditAfterSwitchingIsWarmOnceTheNewLayoutIsOnShow()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), LayoutKind.Hierarchical);
            await harness.CompleteAsync(0);
            _ = harness.Coordinator.SwitchToAsync(LayoutKind.ForceDirected);
            await harness.CompleteAsync(1);

            _ = harness.Coordinator.EditAsync(TwoPairs(Alpha with { Name = "Al" }));

            harness.Runs[2].Request.Previous.ShouldBeSameAs(harness.Coordinator.Scene!.Positions);
            harness.Runs[2].Request.Affected.ShouldNotBeNull();
        });

    [ Fact ]
    public Task ClosingDuringARunDropsIt()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            Task opening = harness.Coordinator.OpenAsync(TwoPairs(), null);

            harness.Coordinator.Close();

            harness.Runs[0].Token.IsCancellationRequested.ShouldBeTrue();

            await harness.CompleteAsync(0);

            opening.IsCompletedSuccessfully.ShouldBeTrue();
            harness.Coordinator.Scene.ShouldBeNull();
            harness.FitScenes.ShouldBeEmpty();
        });

    // Switching and resizing

    [ Fact ]
    public Task SwitchingRunsFreshAndFits()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.CompleteAsync(0);

            Task switching = harness.Coordinator.SwitchToAsync(LayoutKind.Circular);

            harness.Coordinator.Kind.ShouldBe(LayoutKind.Circular);
            harness.Runs[1].Request.Kind.ShouldBe(LayoutKind.Circular);
            harness.Runs[1].Request.Previous.ShouldBeNull();

            await harness.CompleteAsync(1);

            switching.IsCompletedSuccessfully.ShouldBeTrue();
            harness.FitScenes.Count.ShouldBe(2);
        });

    [ Fact ]
    public Task SwitchingToTheSameKindRunsAgain()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.CompleteAsync(0);

            _ = harness.Coordinator.SwitchToAsync(LayoutKind.ForceDirected);

            harness.Runs.Count.ShouldBe(2);
            harness.Runs[1].Request.Previous.ShouldBeNull();

            await harness.CompleteAsync(1);

            harness.FitScenes.Count.ShouldBe(2);
        });

    [ Fact ]
    public Task AResizeWaitsForAPause()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.CompleteAsync(0);

            Task resizing = harness.Coordinator.ResizeAsync(900, 600);
            await harness.AdvanceAsync(Ms(149));

            harness.Runs.Count.ShouldBe(1);

            await harness.AdvanceAsync(Ms(1));

            harness.Runs.Count.ShouldBe(2);
            harness.Runs[1].Request.Previous.ShouldBeNull();
            harness.Runs[1].Request.CanvasWidth.ShouldBe(900);

            await harness.CompleteAsync(1);

            resizing.IsCompletedSuccessfully.ShouldBeTrue();
            harness.FitScenes.Count.ShouldBe(2);
        });

    [ Fact ]
    public Task ResizingTwiceRunsOnce()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.CompleteAsync(0);

            Task first = harness.Coordinator.ResizeAsync(900, 600);
            await harness.AdvanceAsync(Ms(100));
            _ = harness.Coordinator.ResizeAsync(800, 600);
            await harness.AdvanceAsync(Ms(100));

            harness.Runs.Count.ShouldBe(1);
            first.IsCompletedSuccessfully.ShouldBeTrue();

            await harness.AdvanceAsync(Ms(50));

            harness.Runs.Count.ShouldBe(2);
            harness.Runs[1].Request.CanvasWidth.ShouldBe(800);
        });

    [ Fact ]
    public Task ACanvasOfNoSizeIsIgnored()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();

            await harness.Coordinator.ResizeAsync(0, 600);
            await harness.Coordinator.ResizeAsync(1000, 0.5);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);

            harness.Runs.ShouldBeEmpty();

            _ = harness.Coordinator.ResizeAsync(1000, 600);

            harness.Runs.Count.ShouldBe(1);

            await harness.CompleteAsync(0);
            _ = harness.Coordinator.ResizeAsync(0, 0);
            await harness.AdvanceAsync(Ms(1000));

            harness.Runs.Count.ShouldBe(1);
        });

    [ Fact ]
    public Task TheSameSizeIsIgnored()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.CompleteAsync(0);

            _ = harness.Coordinator.ResizeAsync(1000, 600);
            await harness.AdvanceAsync(Ms(1000));

            harness.Runs.Count.ShouldBe(1);
        });

    [ Fact ]
    public Task ASizeWithNothingOpenIsOnlyRemembered()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);

            Task resizing = harness.Coordinator.ResizeAsync(900, 500);
            await harness.AdvanceAsync(Ms(500));

            resizing.IsCompletedSuccessfully.ShouldBeTrue();
            harness.Runs.ShouldBeEmpty();

            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);

            harness.Runs[0].Request.CanvasWidth.ShouldBe(900);
        });

    [ Fact ]
    public Task ClosingBeforeAResizeFiresRunsNothing()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.CompleteAsync(0);

            Task resizing = harness.Coordinator.ResizeAsync(900, 600);
            harness.Coordinator.Close();
            await harness.AdvanceAsync(Ms(500));

            resizing.IsCompletedSuccessfully.ShouldBeTrue();
            harness.Runs.Count.ShouldBe(1);
            harness.Coordinator.Scene.ShouldBeNull();
        });

    [ Fact ]
    public Task OpeningBeforeAResizeFiresUsesTheNewSizeOnce()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.CompleteAsync(0);

            _ = harness.Coordinator.ResizeAsync(900, 600);
            _ = harness.Coordinator.OpenAsync(Graph(Alpha, Beta), null);

            harness.Runs.Count.ShouldBe(2);
            harness.Runs[1].Request.CanvasWidth.ShouldBe(900);

            await harness.AdvanceAsync(Ms(500));

            harness.Runs.Count.ShouldBe(2);
        });

    [ Fact ]
    public Task SwitchingBeforeAResizeFiresUsesTheNewSizeOnce()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.CompleteAsync(0);

            _ = harness.Coordinator.ResizeAsync(900, 600);
            _ = harness.Coordinator.SwitchToAsync(LayoutKind.Circular);

            harness.Runs.Count.ShouldBe(2);
            harness.Runs[1].Request.CanvasWidth.ShouldBe(900);

            await harness.AdvanceAsync(Ms(500));

            harness.Runs.Count.ShouldBe(2);
        });

    [ Fact ]
    public Task AnEditBeforeAResizeFiresIsLaidOutAgainWhenItDoes()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.CompleteAsync(0);

            _ = harness.Coordinator.ResizeAsync(900, 600);
            _ = harness.Coordinator.EditAsync(TwoPairs(Alpha with { Name = "Al" }));
            await harness.CompleteAsync(1);
            await harness.AdvanceAsync(Ms(150));

            harness.Runs.Count.ShouldBe(3);
            harness.Runs[2].Request.Previous.ShouldBeNull();
            harness.Runs[2].Request.Graph.ById[Alpha.Id].Name.ShouldBe("Al");

            await harness.CompleteAsync(2);

            harness.FitScenes.Count.ShouldBe(2);
        });

    // Progress

    [ Fact ]
    public Task ProgressAppearsAfterThreeHundredMilliseconds()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);

            await harness.AdvanceAsync(Ms(299));

            harness.Coordinator.IsArranging.ShouldBeFalse();

            await harness.AdvanceAsync(Ms(1));

            harness.Coordinator.IsArranging.ShouldBeTrue();

            await harness.CompleteAsync(0);

            harness.Coordinator.IsArranging.ShouldBeFalse();
        });

    [ Fact ]
    public Task AQuickLayoutShowsNoProgress()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            List<bool> seen = [];
            harness.Coordinator.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(LayoutCoordinator.IsArranging))
                {
                    seen.Add(harness.Coordinator.IsArranging);
                }
            };
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.AdvanceAsync(Ms(100));

            await harness.CompleteAsync(0);
            await harness.AdvanceAsync(Ms(1000));

            seen.ShouldBeEmpty();
            harness.Coordinator.IsArranging.ShouldBeFalse();
        });

    [ Fact ]
    public Task ANewerRunDoesNotRestartTheWait()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.AdvanceAsync(Ms(200));
            _ = harness.Coordinator.SwitchToAsync(LayoutKind.Circular);

            await harness.AdvanceAsync(Ms(99));

            harness.Coordinator.IsArranging.ShouldBeFalse();

            await harness.AdvanceAsync(Ms(1));

            harness.Coordinator.IsArranging.ShouldBeTrue();
        });

    // Failure

    [ Fact ]
    public Task AnErrorLeavesTheSceneAsItIs()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.CompleteAsync(0);
            GraphScene before = harness.Coordinator.Scene!;

            Task switching = harness.Coordinator.SwitchToAsync(LayoutKind.Circular);
            await harness.FailAsync(1);

            switching.IsCompletedSuccessfully.ShouldBeTrue();
            harness.Coordinator.Scene.ShouldBeSameAs(before);
            harness.Coordinator.IsArranging.ShouldBeFalse();
        });

    [ Fact ]
    public Task AnUnexpectedExceptionReachesTheCaller()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            Task opening = harness.Coordinator.OpenAsync(TwoPairs(), null);

            harness.Runs[0].Completion.SetException(new InvalidOperationException("boom"));

            await Should.ThrowAsync<InvalidOperationException>(() => opening);
            harness.Coordinator.IsArranging.ShouldBeFalse();
        });

    // Fixes after review

    private static LayoutHarness CallBackOnFirstLayout(LayoutHarness harness, Action callBack)
    {
        bool called = false;

        harness.Coordinator.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(LayoutCoordinator.Scene) && !called && harness.Coordinator.Scene is { Positions.Count: > 0 })
            {
                called = true;
                callBack();
            }
        };

        return harness;
    }

    [ Fact ]
    public Task AnEditFromASceneHandlerIsNotLost()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            CallBackOnFirstLayout(harness, () => _ = harness.Coordinator.EditAsync(TwoPairs(Alpha with { Name = "Al" })));
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);

            await harness.CompleteAsync(0);

            harness.Runs.Count.ShouldBe(2);
            harness.Runs[1].Token.IsCancellationRequested.ShouldBeFalse();
            harness.Runs[1].Request.Previous.ShouldNotBeNull();
            harness.FitScenes.Count.ShouldBe(1);

            await harness.CompleteAsync(1);

            harness.Coordinator.Scene!.Positions[Alpha.Id].Y.ShouldBe(1);
        });

    [ Fact ]
    public Task AnOpenFromASceneHandlerIsNotLost()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            TagGraph other = Graph(Alpha, Beta);
            CallBackOnFirstLayout(harness, () => _ = harness.Coordinator.OpenAsync(other, null));
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);

            await harness.CompleteAsync(0);

            harness.Coordinator.Scene!.Graph.ShouldBeSameAs(other);
            harness.Coordinator.Scene.Positions.ShouldBeEmpty();
            harness.Runs.Count.ShouldBe(2);
            harness.Runs[1].Token.IsCancellationRequested.ShouldBeFalse();
            harness.FitScenes.ShouldBeEmpty();

            await harness.CompleteAsync(1);

            harness.FitScenes.Count.ShouldBe(1);
        });

    [ Fact ]
    public Task ACloseFromASceneHandlerRaisesNoFit()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            CallBackOnFirstLayout(harness, () => harness.Coordinator.Close());
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);

            await harness.CompleteAsync(0);

            harness.Coordinator.Scene.ShouldBeNull();
            harness.FitScenes.ShouldBeEmpty();
        });

    [ Fact ]
    public Task AnEditAfterAFailedFirstLayoutFits()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.FailAsync(0);

            Task aliasing = harness.Coordinator.EditAsync(TwoPairs(Alpha with { Aliases = [ "First" ] }));

            aliasing.IsCompletedSuccessfully.ShouldBeTrue();
            harness.Runs.Count.ShouldBe(1);

            _ = harness.Coordinator.EditAsync(TwoPairs(Alpha with { Name = "Al" }));

            harness.Runs.Count.ShouldBe(2);
            harness.Runs[1].Request.Previous.ShouldBeNull();

            await harness.CompleteAsync(1);

            harness.FitScenes.Count.ShouldBe(1);
        });

    [ Fact ]
    public Task OpeningDuringARunDoesNotRestartTheWaitOrFlicker()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            List<bool> seen = [];
            harness.Coordinator.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(LayoutCoordinator.IsArranging))
                {
                    seen.Add(harness.Coordinator.IsArranging);
                }
            };
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.AdvanceAsync(Ms(200));
            _ = harness.Coordinator.OpenAsync(Graph(Alpha, Beta), null);

            await harness.AdvanceAsync(Ms(99));

            seen.ShouldBeEmpty();

            await harness.AdvanceAsync(Ms(1));

            seen.ShouldBe([ true ]);
        });

    [ Fact ]
    public Task ANameIsMeasuredOnceUntilTheDocumentChanges()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.CompleteAsync(0);

            _ = harness.Coordinator.EditAsync(TwoPairs(Alpha with { Name = "Al" }));
            _ = harness.Coordinator.EditAsync(TwoPairs(Alpha with { Name = "Al", Aliases = [ "First" ] }));

            harness.Measurer.Received(1).WidthOf("Beta");
            harness.Measurer.Received(1).WidthOf("Alpha");
            harness.Measurer.Received(1).WidthOf("Al");

            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);

            harness.Measurer.Received(2).WidthOf("Beta");
        });

    [ Fact ]
    public Task AnErrorIsLoggedAsAWarning()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);

            await harness.FailAsync(0);

            harness.Logger.Entries.Count.ShouldBe(1);
            harness.Logger.Entries[0].Level.ShouldBe(LogLevel.Warning);
            harness.Logger.Entries[0].Message.ShouldNotContain("Alpha");
        });

    [ Fact ]
    public Task ATagDeletedSinceDropsOutOfTheOwedAffectedTags()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.CompleteAsync(0);

            _ = harness.Coordinator.EditAsync(TagGraph.From([ Alpha, Beta, Gamma with { Name = "Ga" }, Delta ], TwoPairs().Links));
            _ = harness.Coordinator.EditAsync(TagGraph.From([ Alpha, Beta, Delta ], [ new TagLink(Alpha.Id, Beta.Id) ]));

            IReadOnlySet<int> affected = harness.Runs[2].Request.Affected.ShouldNotBeNull();

            affected.ShouldNotContain(Gamma.Id);
            affected.ShouldContain(Delta.Id);
        });

    [ Fact ]
    public Task AnArrangingHandlerThatClosesIsNotOverwrittenByTheStaleScene()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.AdvanceAsync(Ms(300));

            harness.Coordinator.IsArranging.ShouldBeTrue();

            harness.Coordinator.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(LayoutCoordinator.IsArranging) && !harness.Coordinator.IsArranging)
                {
                    harness.Coordinator.Close();
                }
            };

            await harness.CompleteAsync(0);

            harness.Coordinator.Scene.ShouldBeNull();
            harness.Coordinator.IsArranging.ShouldBeFalse();
            harness.FitScenes.ShouldBeEmpty();
        });

    [ Fact ]
    public Task TheSceneIsOnShowBeforeArrangingEnds()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(TwoPairs(), null);
            await harness.AdvanceAsync(Ms(300));

            List<string?> order = [];

            harness.Coordinator.PropertyChanged += (_, args) => order.Add(args.PropertyName);

            await harness.CompleteAsync(0);

            order.ShouldBe([ nameof(LayoutCoordinator.Scene), nameof(LayoutCoordinator.IsArranging) ]);
        });

    [ Fact ]
    public Task AnEditMadeFromAnEditsSceneHandlerSupersedesIt()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            TagGraph second = Graph(Alpha, Beta, Gamma);
            TagGraph third = Graph(Alpha, Beta, Delta);

            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(Graph(Alpha, Beta), null);
            await harness.CompleteAsync(0);

            bool called = false;

            harness.Coordinator.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(LayoutCoordinator.Scene) && !called && ReferenceEquals(harness.Coordinator.Scene?.Graph, second))
                {
                    called = true;
                    _ = harness.Coordinator.EditAsync(third);
                }
            };

            _ = harness.Coordinator.EditAsync(second);

            called.ShouldBeTrue();
            harness.Coordinator.Scene!.Graph.ShouldBeSameAs(third);
            harness.Runs.Count.ShouldBe(2);
            harness.Runs[1].Request.Graph.ShouldBeSameAs(third);
            harness.Runs[1].Token.IsCancellationRequested.ShouldBeFalse();

            await harness.CompleteAsync(1);

            harness.Coordinator.Scene!.Graph.ShouldBeSameAs(third);
        });

    [ Fact ]
    public Task AnEditMadeFromAnEditsSceneHandlerKeepsTheTagsTheFirstEditAffected()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            TagGraph second = Graph(Alpha, Beta, Gamma);
            TagGraph third = Graph(Alpha, Beta, Gamma, Delta);

            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(Graph(Alpha, Beta), null);
            await harness.CompleteAsync(0);

            bool called = false;

            harness.Coordinator.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(LayoutCoordinator.Scene) && !called && ReferenceEquals(harness.Coordinator.Scene?.Graph, second))
                {
                    called = true;
                    _ = harness.Coordinator.EditAsync(third);
                }
            };

            _ = harness.Coordinator.EditAsync(second);

            harness.Runs.Count.ShouldBe(2);

            IReadOnlySet<int> affected = harness.Runs[1].Request.Affected.ShouldNotBeNull();

            affected.ShouldContain(Gamma.Id);
            affected.ShouldContain(Delta.Id);
        });

    [ Fact ]
    public Task AnEditThatChangesNothingMadeFromAnEditsSceneHandlerStillLaysOut()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            TagGraph second = Graph(Alpha, Beta, Gamma);

            // The same layout inputs as the second, in another graph: an alias does not change what a layout depends on.
            TagGraph third = Graph(Alpha, Beta, Gamma with { Aliases = [ "Third" ] });

            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(Graph(Alpha, Beta), null);
            await harness.CompleteAsync(0);

            bool called = false;

            harness.Coordinator.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(LayoutCoordinator.Scene) && !called && ReferenceEquals(harness.Coordinator.Scene?.Graph, second))
                {
                    called = true;
                    _ = harness.Coordinator.EditAsync(third);
                }
            };

            _ = harness.Coordinator.EditAsync(second);

            called.ShouldBeTrue();
            harness.Runs.Count.ShouldBe(2);
            harness.Runs[1].Request.Graph.ShouldBeSameAs(third);
            harness.Runs[1].Token.IsCancellationRequested.ShouldBeFalse();

            await harness.CompleteAsync(1);

            harness.Coordinator.Scene!.Graph.ShouldBeSameAs(third);
            harness.Coordinator.Scene.Positions.Count.ShouldBe(3);
        });

    [ Fact ]
    public Task ACloseMadeFromAnEditsSceneHandlerStartsNoLayout()
        => HeadlessSession.RunAsync(async () =>
        {
            LayoutHarness harness = new();
            TagGraph second = Graph(Alpha, Beta, Gamma);

            await harness.Coordinator.ResizeAsync(1000, 600);
            _ = harness.Coordinator.OpenAsync(Graph(Alpha, Beta), null);
            await harness.CompleteAsync(0);

            harness.Coordinator.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(LayoutCoordinator.Scene) && ReferenceEquals(harness.Coordinator.Scene?.Graph, second))
                {
                    harness.Coordinator.Close();
                }
            };

            _ = harness.Coordinator.EditAsync(second);

            harness.Coordinator.Scene.ShouldBeNull();
            harness.Runs.Count.ShouldBe(1);
        });
}
