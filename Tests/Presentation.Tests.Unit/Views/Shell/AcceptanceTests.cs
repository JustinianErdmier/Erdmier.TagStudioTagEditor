using Erdmier.TagStudioTagEditor.Domain.Tags;

namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Views.Shell;

public sealed class AcceptanceTests
{
    [ Fact ]
    public Task As1StartUp()
        => HeadlessSession.RunAsync(async () =>
        {
            using AcceptanceHost host = new();

            await host.SettleAsync();

            host.Texts().ShouldContain("No graph open");
            host.Window.GetVisualDescendants().OfType<Button>().Select(button => button.Content).ShouldContain("Open…");
            host.Window.GetVisualDescendants().OfType<Button>().Select(button => button.Content).ShouldContain("Load Demo");

            // + New Tag waits for milestone 7, so the start screen has the two buttons and not the three the scenario names.
            host.Window.GetVisualDescendants().OfType<Button>().Count(button => button.Classes.Contains("start")).ShouldBe(2);

            ShellProbe.Item(host.Window, Strings.MenuClose).IsEffectivelyEnabled.ShouldBeFalse();
            ShellProbe.Item(host.Window, Strings.MenuSave).IsEffectivelyEnabled.ShouldBeFalse();
            ShellProbe.Item(host.Window, Strings.MenuSaveAs).IsEffectivelyEnabled.ShouldBeFalse();
        });

    [ Fact ]
    public Task As2LoadDemo()
        => HeadlessSession.RunAsync(async () =>
        {
            using AcceptanceHost host = new();

            host.ClickButton("Load Demo");

            await host.SettleAsync();

            GraphScene scene = host.View.Scene.ShouldNotBeNull();
            GraphCanvas canvas = host.Window.GetVisualDescendants().OfType<GraphCanvas>().Single();

            scene.Graph.Tags.Count.ShouldBe(28);
            scene.Graph.Links.Count.ShouldBe(28);
            host.Texts().ShouldContain("28 tags · 28 relationships");
            host.Texts().ShouldNotContain("No graph open");

            // Fitted: every tag's whole box is on the canvas.
            foreach ((int id, Point2 centre) in scene.Positions)
            {
                NodeSize size = scene.Sizes[id];
                Point2 topLeft = host.View.Viewport.ToScreen(new Point2(centre.X - size.Width / 2, centre.Y - size.Height / 2));
                Point2 bottomRight = host.View.Viewport.ToScreen(new Point2(centre.X + size.Width / 2, centre.Y + size.Height / 2));

                topLeft.X.ShouldBeGreaterThanOrEqualTo(0);
                topLeft.Y.ShouldBeGreaterThanOrEqualTo(0);
                bottomRight.X.ShouldBeLessThanOrEqualTo(canvas.Bounds.Width);
                bottomRight.Y.ShouldBeLessThanOrEqualTo(canvas.Bounds.Height);
            }
        });

    [ Fact ]
    public Task As7UnsavedChanges()
        => HeadlessSession.RunAsync(async () =>
        {
            using AcceptanceHost host = new();

            host.ClickButton("Load Demo");

            await host.SettleAsync();

            // Nothing in the app edits yet (milestone 7), so the edit comes through the service as an editor will send it.
            await host.Documents.EditAsync(graph => Task.FromResult<TagGraph?>(TagGraph.From(graph.Tags.Append(new Tag { Id = 5000, Name = "Added" }), graph.Links)));
            await host.SettleAsync();

            host.Documents.IsModified.ShouldBeTrue();

            host.Dialogs.AskToDiscardAsync(Arg.Any<bool>()).Returns(Task.FromResult(DiscardChoice.Cancel));
            host.Chord(PhysicalKey.N, RawInputModifiers.Control);

            await host.SettleAsync();

            await host.Dialogs.Received(1).AskToDiscardAsync(true);
            host.Documents.IsModified.ShouldBeTrue();
            host.Documents.Graph.Tags.Count.ShouldBe(29);

            host.Dialogs.PickFileToSaveAsync(Arg.Any<string?>()).Returns(Task.FromResult<GraphLocation?>(new GraphLocation(host.PathOf("edited.json"))));
            host.Chord(PhysicalKey.S, RawInputModifiers.Control);

            await host.SettleAsync();

            host.Documents.IsModified.ShouldBeFalse();
            File.Exists(host.PathOf("edited.json")).ShouldBeTrue();

            host.Chord(PhysicalKey.N, RawInputModifiers.Control);

            await host.SettleAsync();

            await host.Dialogs.Received(1).AskToDiscardAsync(Arg.Any<bool>());
            host.Documents.Graph.Tags.Count.ShouldBe(0);
            host.Texts().ShouldContain("This graph is empty");
        });

    [ Fact ]
    public Task As8SaveAndReopen()
        => HeadlessSession.RunAsync(async () =>
        {
            using AcceptanceHost host = new();
            GraphLocation file = new(host.PathOf("round-trip.json"));

            host.ClickButton("Load Demo");

            await host.SettleAsync();

            host.ClickButton("Hierarchical");

            await host.SettleAsync();

            TagGraph saved = host.Documents.Graph;
            Dictionary<int, Point2> positions = host.View.Scene.ShouldNotBeNull().Positions.ToDictionary();

            host.View.Kind.ShouldBe(LayoutKind.Hierarchical);

            host.Dialogs.PickFileToSaveAsync(Arg.Any<string?>()).Returns(Task.FromResult<GraphLocation?>(file));
            host.Chord(PhysicalKey.S, RawInputModifiers.Control | RawInputModifiers.Shift);

            await host.SettleAsync();

            File.Exists(file.Path).ShouldBeTrue();

            host.ClickItem(Strings.MenuClose);

            await host.SettleAsync();

            host.Documents.IsOpen.ShouldBeFalse();
            host.Texts().ShouldContain("No graph open");

            host.Dialogs.PickFileToOpenAsync().Returns(Task.FromResult<GraphLocation?>(file));
            host.Chord(PhysicalKey.O, RawInputModifiers.Control);

            await host.SettleAsync();

            TagGraph reopened = host.Documents.Graph;

            Describe(reopened).ShouldBe(Describe(saved));
            host.View.Kind.ShouldBe(LayoutKind.Hierarchical);
            host.View.Scene.ShouldNotBeNull().Positions.ToDictionary().ShouldBe(positions);
        });

    // Tags hold lists, which records compare by reference, so each graph is compared as text.
    private static List<string> Describe(TagGraph graph)
        => graph.Tags.OrderBy(tag => tag.Id)
                .Select(tag => $"{tag.Id}|{tag.Name}|{tag.Shorthand}|{string.Join(',', tag.Aliases)}|{tag.IsCategory}|{tag.IsHidden}|{tag.DisambiguationId}|{string.Join(',', tag.ExclusionIds)}")
                .Concat(graph.Links.OrderBy(link => link.ChildId).ThenBy(link => link.ParentId).Select(link => $"{link.ChildId}>{link.ParentId}"))
                .ToList();

    [ Fact ]
    public Task As9ARefusedFile()
        => HeadlessSession.RunAsync(async () =>
        {
            using AcceptanceHost host = new();

            host.ClickButton("Load Demo");

            await host.SettleAsync();

            TagGraph before = host.Documents.Graph;
            GraphScene scene = host.View.Scene.ShouldNotBeNull();

            await File.WriteAllTextAsync(host.PathOf("not-a-graph.json"), "{}", TestContext.Current.CancellationToken);

            host.Dialogs.PickFileToOpenAsync().Returns(Task.FromResult<GraphLocation?>(new GraphLocation(host.PathOf("not-a-graph.json"))));
            host.Chord(PhysicalKey.O, RawInputModifiers.Control);

            await host.SettleAsync();

            Toast refusal = host.Toasts.Toasts.Last();

            refusal.Kind.ShouldBe(ToastKind.Error);
            refusal.Message.ShouldContain("This isn't a tag graph file");
            host.Documents.Graph.ShouldBeSameAs(before);
            host.View.Scene.ShouldBeSameAs(scene);
            host.Texts().ShouldContain("28 tags · 28 relationships");
        });
}
