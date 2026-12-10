namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.ViewModels.Graph;

public sealed class CanvasOverlayViewModelTests
{
    [ Fact ]
    public Task TheMessageFollowsTheDocument()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            CanvasOverlayViewModel overlay = new(f.Service);
            List<string?> changed = [];

            overlay.PropertyChanged += (_, change) => changed.Add(change.PropertyName);

            // Nothing open.
            overlay.IsVisible.ShouldBeTrue();
            overlay.Heading.ShouldBe("No graph open");
            overlay.Line.ShouldBe("Create a tag, open a saved tag graph (.json), or load the demo graph to explore.");

            // Open but empty.
            await f.RunAsync(f.Service.NewCommand);

            overlay.IsVisible.ShouldBeTrue();
            overlay.Heading.ShouldBe("This graph is empty");
            overlay.Line.ShouldBe("Add a tag to start building it, or open a saved tag graph (.json) instead.");
            changed.ShouldContain(nameof(CanvasOverlayViewModel.Heading));
            changed.ShouldContain(nameof(CanvasOverlayViewModel.Line));

            // A graph with tags.
            await f.RunAsync(f.Service.LoadDemoCommand);

            overlay.IsVisible.ShouldBeFalse();
            changed.ShouldContain(nameof(CanvasOverlayViewModel.IsVisible));

            // Back to nothing open.
            await f.RunAsync(f.Service.CloseCommand);

            overlay.IsVisible.ShouldBeTrue();
            overlay.Heading.ShouldBe("No graph open");
        });

    [ Fact ]
    public Task AnEditThatEmptiesTheGraphShowsTheEmptyMessage()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            CanvasOverlayViewModel overlay = new(f.Service);

            await f.RunAsync(f.Service.LoadDemoCommand);
            await f.FinishAsync(f.Service.EditAsync(TagGraph.Empty));

            overlay.IsVisible.ShouldBeTrue();
            overlay.Heading.ShouldBe("This graph is empty");
        });

    [ Fact ]
    public Task AnEditThatAddsTheFirstTagHidesTheMessage()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            CanvasOverlayViewModel overlay = new(f.Service);

            await f.RunAsync(f.Service.NewCommand);
            await f.FinishAsync(f.Service.EditAsync(TagGraph.From([ DocumentFixture.Alpha ], [])));

            overlay.IsVisible.ShouldBeFalse();
        });
}
