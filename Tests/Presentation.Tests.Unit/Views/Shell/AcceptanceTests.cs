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
            host.Window.GetVisualDescendants()
                .OfType<Button>()
                .Where(button => button.Classes.Contains("start") && button.IsEffectivelyVisible)
                .Select(button => button.Content)
                .ShouldBe([ "+ New Tag", "Open…", "Load Demo" ]);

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
    public Task As3EditsMoveWhatTheyShould()
        => HeadlessSession.RunAsync(async () =>
        {
            const int portrait = 1015;

            using AcceptanceHost host = new();

            host.UseRealEditor();
            host.ClickButton("Load Demo");

            await host.SettleAsync();

            // A zoom of the user's own, so that a fit would show.
            host.Window.MouseWheel(host.Canvas.TranslatePoint(new Point(400, 300), host.Window)!.Value, new Vector(0, 2));
            HeadlessFrames.Settle();

            host.Select(portrait);

            GraphViewport viewport = host.View.Viewport;
            Dictionary<int, Point2> positions = host.View.Scene.ShouldNotBeNull().Positions.ToDictionary();

            // An alias.
            host.Edit(portrait);
            host.Type(Strings.AliasesHint, "Likeness");

            await host.SaveEditorAsync();

            host.Documents.Graph.ById[portrait].Aliases.ShouldBe([ "Likeness" ]);
            host.View.Scene.ShouldNotBeNull().Positions.ToDictionary().ShouldBe(positions);
            host.View.Viewport.ShouldBe(viewport);

            // Is Hidden: only the tag's outline is drawn otherwise.
            NodeSize size = host.View.Scene.Sizes[portrait];
            Point centre = host.CentreOf(portrait);
            Rect box = new Rect(centre.X, centre.Y, 0, 0).Inflate(new Thickness(size.Width * viewport.Zoom / 2, size.Height * viewport.Zoom / 2));
            RenderedFrame before = CanvasFrame(host);

            host.Edit(portrait);
            host.ClickInDialog(host.Dialog.GetVisualDescendants().OfType<CheckBox>().Single(check => Equals(check.Content, Strings.IsHidden)));

            await host.SaveEditorAsync();

            host.Documents.Graph.ById[portrait].IsHidden.ShouldBeTrue();
            host.View.Scene.ShouldNotBeNull().Positions.ToDictionary().ShouldBe(positions);
            host.View.Viewport.ShouldBe(viewport);

            List<Point> changed = Differences(before, CanvasFrame(host), host);

            changed.ShouldNotBeEmpty();
            changed.ShouldAllBe(pixel => box.Inflate(3).Contains(pixel), "only the tag changes");
            changed.ShouldNotContain(pixel => box.Deflate(new Thickness(16, 7)).Contains(pixel), "its label and fill are as they were");

            // A rename, which widens the tag.
            host.Edit(portrait);
            host.Type(Strings.NameHint, "Portrait of a Person or an Animal");

            await host.SaveEditorAsync();

            GraphScene renamed = host.View.Scene.ShouldNotBeNull();

            renamed.Sizes[portrait].Width.ShouldBeGreaterThan(size.Width);
            renamed.Positions.ToDictionary().ShouldNotBe(positions);
            host.View.Viewport.ShouldBe(viewport);
        });

    // The window's pixels once the pointer is off every tag.
    private static RenderedFrame CanvasFrame(AcceptanceHost host)
    {
        host.Window.MouseMove(host.Canvas.TranslatePoint(new Point(5, 5), host.Window)!.Value);
        HeadlessFrames.Settle();

        return RenderedFrame.Of(host.Window);
    }

    // The pixels of the canvas that differ, left of the sidebar and the toasts over it.
    private static List<Point> Differences(RenderedFrame before, RenderedFrame after, AcceptanceHost host)
    {
        Point origin = host.Canvas.TranslatePoint(default, host.Window)!.Value;
        List<Point> changed = [];

        for (int y = (int) origin.Y; y < before.Height; y++)
        {
            for (int x = 0; x < before.Width - 320; x++)
            {
                if (before[x, y] != after[x, y])
                {
                    changed.Add(new Point(x, y));
                }
            }
        }

        return changed;
    }

    [ Fact ]
    public Task As4SelectingNearTheRightEdge()
        => HeadlessSession.RunAsync(async () =>
        {
            using AcceptanceHost host = new();

            host.UseRealEditor();
            host.ClickButton("Load Demo");

            await host.SettleAsync();

            // The rightmost tag, dragged with the middle button to near the canvas's right edge.
            (int id, _) = host.View.Scene.ShouldNotBeNull().Positions.MaxBy(position => position.Value.X);
            Point from = host.CentreOf(id);
            Point near = host.Canvas.TranslatePoint(new Point(host.Canvas.Bounds.Width - 60, host.Canvas.Bounds.Height / 2), host.Window)!.Value;

            host.Window.MouseMove(from);
            host.Window.MouseDown(from, MouseButton.Middle);
            host.Window.MouseMove(near, RawInputModifiers.MiddleMouseButton);
            host.Window.MouseUp(near, MouseButton.Middle);
            HeadlessFrames.Settle();

            host.CentreOf(id).X.ShouldBe(near.X, 0.5);

            // Twice where the tag was: the first click slides it clear, so the second lands on the sidebar.
            host.Window.MouseDown(near, MouseButton.Left);
            host.Window.MouseUp(near, MouseButton.Left);
            HeadlessFrames.Settle();

            host.View.SelectedTagId.ShouldBe(id);

            Point2 centre = host.View.Scene.Positions[id];
            double right = host.View.Viewport.ToScreen(new Point2(centre.X + host.View.Scene.Sizes[id].Width / 2, centre.Y)).X;

            right.ShouldBe(host.Canvas.Bounds.Width - GraphViewModel.SidebarWidth - 24, 0.5);

            host.Window.MouseDown(near, MouseButton.Left);
            host.Window.MouseUp(near, MouseButton.Left);
            HeadlessFrames.Settle();

            host.Dialog.Title.ShouldBe(Strings.EditTag);
            host.Dialog.GetVisualDescendants().OfType<TextBox>().Single(text => text.PlaceholderText == Strings.NameHint).Text.ShouldBe(host.Documents.Graph.ById[id].Name);

            DialogProbe.Press(host.Dialog, PhysicalKey.Escape);

            await host.SettleAsync();

            host.Documents.IsModified.ShouldBeFalse();
        });

    [ Fact ]
    public Task As5Disambiguation()
        => HeadlessSession.RunAsync(async () =>
        {
            // Landscape's parents are Location (shorthand Loc) and Nature; neither disambiguates it in the demo.
            const int landscape = 1012, location = 1003, nature = 1014;

            using AcceptanceHost host = new();

            host.UseRealEditor();
            host.ClickButton("Load Demo");

            await host.SettleAsync();

            host.Edit(landscape);

            RadioButton Radio(string parent)
                => host.Dialog.GetVisualDescendants()
                       .OfType<RadioButton>()
                       .Single(radio => radio.DataContext is EditedParent each && each.Label.StartsWith(parent, StringComparison.Ordinal));

            IEnumerable<string?> DialogTexts() => host.Dialog.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible).Select(text => text.Text);

            DialogTexts().ShouldNotContain(Strings.LabelPreview);

            host.ClickInDialog(Radio("Nature"));

            Radio("Nature").IsChecked.ShouldBe(true);
            DialogTexts().ShouldContain("Landscape (Nature)");

            host.ClickInDialog(Radio("Location"));

            Radio("Location").IsChecked.ShouldBe(true);
            Radio("Nature").IsChecked.ShouldBe(false);
            DialogTexts().ShouldContain("Landscape (Loc)");
            DialogTexts().ShouldNotContain("Landscape (Nature)");

            await host.SaveEditorAsync();

            Tag saved = host.Documents.Graph.ById[landscape];

            saved.DisambiguationId.ShouldBe(location);
            host.Documents.Graph.DisplayName(saved).ShouldBe("Landscape (Loc)");
            host.Documents.Graph.ParentsOf[landscape].ShouldBe([ location, nature ], ignoreOrder: true);
        });

    [ Fact ]
    public Task As7UnsavedChanges()
        => HeadlessSession.RunAsync(async () =>
        {
            using AcceptanceHost host = new();

            host.ClickButton("Load Demo");

            await host.SettleAsync();

            host.UseRealEditor();
            host.ClickButton("+ New Tag");
            HeadlessFrames.Settle();
            host.Type(Strings.NameHint, "Added");

            await host.SaveEditorAsync();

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
