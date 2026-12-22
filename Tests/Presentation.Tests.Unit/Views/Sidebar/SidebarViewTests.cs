using Avalonia.Automation;
using Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Views.Shell;

namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Views.Sidebar;

public sealed class SidebarViewTests
{
    private static readonly Tag Favourite = new() { Id = 1, Name = "Favorite" };
    private static readonly Tag Parent = new() { Id = 1000, Name = "my_parent_tag", IsCategory = true };
    private static readonly Tag Child = new() { Id = 1001, Name = "Child" };

    private static async Task<(DocumentFixture Fixture, MainWindow Window)> ShowAsync(TagGraph graph, int selected, ToastHostViewModel? toasts = null, Size? size = null)
    {
        DocumentFixture f = await DocumentFixture.CreateAsync();
        MainWindow window = ShellProbe.Show(f, toasts);

        if (size is { } wanted)
        {
            window.Width = wanted.Width;
            window.Height = wanted.Height;
        }

        HeadlessFrames.Settle();

        await f.ShowAsync(graph);
        HeadlessFrames.Settle();

        f.View.SelectedTagId = selected;
        HeadlessFrames.Settle();

        return (f, window);
    }

    private static TagGraph Family() => TagGraph.From([ Favourite, Parent, Child ], [ new TagLink(1001, 1000) ]);

    private static SidebarView Sidebar(Window window) => window.GetVisualDescendants().OfType<SidebarView>().Single();

    private static IEnumerable<T> Shown<T>(Window window) where T : Control => Sidebar(window).GetVisualDescendants().OfType<T>().Where(control => control.IsEffectivelyVisible);

    private static Button Named(Window window, string name) => Shown<Button>(window).Single(button => AutomationProperties.GetName(button) == name);

    private static void Click(Window window, Point point)
    {
        window.MouseMove(point);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        HeadlessFrames.Settle();
    }

    private static string Drawn(TextBlock text)
        => string.Concat(text.TextLayout.TextLines.SelectMany(line => line.TextRuns).Select(run => run.Text.ToString()));

    private static double RightEdge(Window window, Control control) => control.TranslatePoint(new Point(control.Bounds.Width, 0), window)!.Value.X;

    private static string?[] Words(Window window) => Shown<TextBlock>(window).Select(text => text.Text).ToArray();

    [ Fact ]
    public Task EveryPartOfATagIsShownInOrder()
        => HeadlessSession.RunAsync(async () =>
        {
            Tag[] tags =
            [
                new Tag { Id = 1000, Name = "Animals", IsCategory = true },
                new Tag { Id = 1001, Name = "Plants", IsCategory = true },
                new Tag { Id = 1002, Name = "Mammal", Shorthand = "M" },
                new Tag { Id = 1003, Name = "Cat", IsCategory = true, IsHidden = true, Shorthand = "C", Aliases = [ "Feline", "Moggy" ], DisambiguationId = 1002, ExclusionIds = [ 1001 ] },
                new Tag { Id = 1004, Name = "Tabby" }
            ];
            TagGraph graph = TagGraph.From(tags, [ new TagLink(1003, 1002), new TagLink(1003, 1001), new TagLink(1002, 1000), new TagLink(1004, 1003) ]);

            (DocumentFixture _, MainWindow window) = await ShowAsync(graph, 1003);

            Words(window).ShouldBe(
            [
                "Cat (M)", Strings.BadgeCategory, "Base name: Cat",
                Strings.LabelShorthand, "C",
                Strings.LabelAliases, "Feline", "Moggy",
                Strings.LabelParents, "Mammal (M)", Strings.BadgeDisamb, "Plants",
                Strings.LabelShowsUnder, "◆ Animals", "◆ Cat (M) (itself)",
                Strings.LabelHiddenFrom, "Plants",
                Strings.VisibilityNote,
                Strings.LabelChildren, "Tabby",
                Strings.EditTag, Strings.DeleteTag,
                Strings.HiddenNote
            ]);

            ShellProbe.Close(window);
        });

    [ Fact ]
    public Task ABareBuiltInTagShowsOnlyWhatItHas()
        => HeadlessSession.RunAsync(async () =>
        {
            (DocumentFixture _, MainWindow window) = await ShowAsync(Family(), 1);

            Words(window).ShouldBe(
            [
                "Favorite", Strings.BadgeBuiltIn,
                Strings.LabelParents, Strings.None,
                Strings.LabelShowsUnder, Strings.NoCategoryGroup,
                Strings.VisibilityNote,
                Strings.LabelChildren, Strings.None,
                Strings.EditTag, Strings.DeleteTag
            ]);

            // An empty list left in view would add its panel's spacing a second time.
            Shown<ItemsControl>(window).ShouldBeEmpty();

            ShellProbe.Close(window);
        });

    [ Fact ]
    public Task ClickingAChipSelectsItsTag()
        => HeadlessSession.RunAsync(async () =>
        {
            (DocumentFixture f, MainWindow window) = await ShowAsync(Family(), 1001);

            Button chip = Named(window, "my_parent_tag");

            Drawn(chip.GetVisualDescendants().OfType<TextBlock>().Single()).ShouldBe("my_parent_tag");

            Click(window, DialogProbe.CentreOf(window, chip));

            f.View.SelectedTagId.ShouldBe(1000);

            Click(window, DialogProbe.CentreOf(window, Named(window, "Child")));

            f.View.SelectedTagId.ShouldBe(1001);

            ShellProbe.Close(window);
        });

    private static GraphCanvas Canvas(Window window) => window.GetVisualDescendants().OfType<GraphCanvas>().Single();

    // A parent's chip, seen from the child, and a child's chip, seen from the parent.
    [ Theory ]
    [ InlineData(1001, "my_parent_tag", 1000) ]
    [ InlineData(1000, "Child", 1001) ]
    public Task ClickingAChipHandsTheKeysToTheCanvas(int selected, string label, int chosen)
        => HeadlessSession.RunAsync(async () =>
        {
            (DocumentFixture f, MainWindow window) = await ShowAsync(Family(), selected);

            Click(window, DialogProbe.CentreOf(window, Named(window, label)));

            f.View.SelectedTagId.ShouldBe(chosen);
            Canvas(window).IsFocused.ShouldBeTrue();

            DialogProbe.Press(window, PhysicalKey.Delete);
            HeadlessFrames.Settle();

            await f.Dialogs.Received(1).ConfirmDeleteAsync(label);

            ShellProbe.Close(window);
        });

    [ Fact ]
    public Task DeletingFromTheSidebarHandsTheKeysToTheCanvas()
        => HeadlessSession.RunAsync(async () =>
        {
            (DocumentFixture f, MainWindow window) = await ShowAsync(Family(), 1001);
            DialogService dialogs = new(() => window, Substitute.For<Application.Common.Abstractions.IGraphStore>());

            f.Dialogs.ConfirmDeleteAsync(Arg.Any<string>()).Returns(call => dialogs.ConfirmDeleteAsync(call.Arg<string>()));

            Click(window, DialogProbe.CentreOf(window, Shown<Button>(window).Single(button => Equals(button.Content, Strings.DeleteTag))));
            DialogProbe.Click(window.OwnedWindows.ShouldHaveSingleItem(), Strings.DeleteConfirm);
            await f.FinishAsync(f.Tags.DeleteTagCommand.ExecutionTask!);
            HeadlessFrames.Settle();

            f.Service.Graph.ById.ContainsKey(1001).ShouldBeFalse();
            Canvas(window).IsFocused.ShouldBeTrue();

            ShellProbe.Close(window);
        });

    // Enter presses a chip as it goes down, Space as it comes up. Neither press may go on to open the editor.
    [ Theory ]
    [ InlineData(PhysicalKey.Enter) ]
    [ InlineData(PhysicalKey.Space) ]
    public Task PressingAChipHandsTheKeysToTheCanvas(PhysicalKey key)
        => HeadlessSession.RunAsync(async () =>
        {
            (DocumentFixture f, MainWindow window) = await ShowAsync(Family(), 1001);

            Named(window, "my_parent_tag").Focus(NavigationMethod.Tab);
            window.KeyPressQwerty(key, RawInputModifiers.None);
            HeadlessFrames.Settle();
            // The repeat of a held key.
            window.KeyPressQwerty(key, RawInputModifiers.None);
            HeadlessFrames.Settle();
            window.KeyReleaseQwerty(key, RawInputModifiers.None);
            HeadlessFrames.Settle();

            f.View.SelectedTagId.ShouldBe(1000);
            Canvas(window).IsFocused.ShouldBeTrue();
            await f.Dialogs.DidNotReceive().EditTagAsync(Arg.Any<TagGraph>(), Arg.Any<int?>(), Arg.Any<int?>());

            DialogProbe.Press(window, PhysicalKey.Enter);
            HeadlessFrames.Settle();

            await f.Dialogs.Received(1).EditTagAsync(Arg.Any<TagGraph>(), 1000, null);

            ShellProbe.Close(window);
        });

    [ Fact ]
    public Task BuiltInTagsCannotBeDeletedHere()
        => HeadlessSession.RunAsync(async () =>
        {
            (DocumentFixture f, MainWindow window) = await ShowAsync(Family(), 1);

            Button delete = Shown<Button>(window).Single(button => Equals(button.Content, Strings.DeleteTag));

            delete.IsEffectivelyEnabled.ShouldBeFalse();
            ToolTip.GetTip(delete).ShouldBe(Strings.BuiltInTip);

            ToolTip.SetShowDelay(delete, 0);
            window.MouseMove(DialogProbe.CentreOf(window, delete));
            HeadlessFrames.Settle();

            ToolTip.GetIsOpen(delete).ShouldBeTrue();

            f.View.SelectedTagId = 1001;
            HeadlessFrames.Settle();

            delete.IsEffectivelyEnabled.ShouldBeTrue();
            ToolTip.GetTip(delete).ShouldBeNull();

            ShellProbe.Close(window);
        });

    [ Fact ]
    public Task EditTagOpensTheEditor()
        => HeadlessSession.RunAsync(async () =>
        {
            (DocumentFixture f, MainWindow window) = await ShowAsync(Family(), 1001);

            Click(window, DialogProbe.CentreOf(window, Shown<Button>(window).Single(button => Equals(button.Content, Strings.EditTag))));

            await f.Dialogs.Received(1).EditTagAsync(Arg.Any<TagGraph>(), 1001, null);

            ShellProbe.Close(window);
        });

    [ Fact ]
    public Task TheSidebarDoesNotResizeTheCanvas()
        => HeadlessSession.RunAsync(async () =>
        {
            (DocumentFixture f, MainWindow window) = await ShowAsync(Family(), 1001);

            GraphCanvas canvas = window.GetVisualDescendants().OfType<GraphCanvas>().Single();
            Size shownSize = canvas.Bounds.Size;

            Sidebar(window).Bounds.Width.ShouldBe(270);
            RightEdge(window, Sidebar(window)).ShouldBe(RightEdge(window, canvas));

            f.View.SelectedTagId = null;
            HeadlessFrames.Settle();

            Sidebar(window).IsEffectivelyVisible.ShouldBeFalse();
            canvas.Bounds.Size.ShouldBe(shownSize);

            ShellProbe.Close(window);
        });

    [ Fact ]
    public Task TheSidebarKeepsThePointer()
        => HeadlessSession.RunAsync(async () =>
        {
            (DocumentFixture f, MainWindow window) = await ShowAsync(Family(), 1001);

            GraphViewport before = f.View.Viewport;
            Control sidebar = Sidebar(window);

            // Its empty foot, its border and a line of text.
            Point[] points =
            [
                sidebar.TranslatePoint(new Point(135, sidebar.Bounds.Height - 5), window)!.Value,
                sidebar.TranslatePoint(new Point(0.5, sidebar.Bounds.Height / 2), window)!.Value,
                DialogProbe.CentreOf(window, Shown<TextBlock>(window).First())
            ];

            foreach (Point point in points)
            {
                Click(window, point);

                window.MouseWheel(point, new Vector(0, 1));
                window.MouseWheel(point, new Vector(0, -3));
                HeadlessFrames.Settle();

                f.View.SelectedTagId.ShouldBe(1001);
                f.View.Viewport.ShouldBe(before);
            }

            ShellProbe.Close(window);
        });

    [ Fact ]
    public Task ALongTagScrolls()
        => HeadlessSession.RunAsync(async () =>
        {
            string longName = string.Join(' ', Enumerable.Repeat("considerably", 8)) + new string('x', 60);

            Tag[] children = Enumerable.Range(2000, 40).Select(id => new Tag { Id = id, Name = $"Child {id}" }).ToArray();
            Tag owner = new() { Id = 1000, Name = longName, Shorthand = longName, Aliases = [ longName ] };
            Tag parent = new() { Id = 1001, Name = longName };
            TagGraph graph = TagGraph.From([ owner, parent, .. children ], [ new TagLink(1000, 1001), .. children.Select(child => new TagLink(child.Id, 1000)) ]);

            (DocumentFixture _, MainWindow window) = await ShowAsync(graph, 1000, size: new Size(960, 600));

            ScrollViewer scroller = Shown<ScrollViewer>(window).Single();

            scroller.Extent.Height.ShouldBeGreaterThan(scroller.Viewport.Height);
            scroller.Extent.Width.ShouldBeLessThanOrEqualTo(scroller.Viewport.Width);

            double edge = RightEdge(window, Sidebar(window));

            foreach (TextBlock text in Shown<TextBlock>(window))
            {
                RightEdge(window, text).ShouldBeLessThanOrEqualTo(edge);
                text.TextLayout.Width.ShouldBeLessThanOrEqualTo(text.Bounds.Width + 0.5, text.Text);
            }

            Button last = Named(window, "Child 2039");

            last.BringIntoView();
            HeadlessFrames.Settle();

            Point centre = DialogProbe.CentreOf(window, last);

            centre.Y.ShouldBeLessThan(window.ClientSize.Height);
            (window.InputHitTest(centre) as Visual).ShouldNotBeNull().GetSelfAndVisualAncestors().ShouldContain(last);

            ShellProbe.Close(window);
        });

    // Two tags with enough children each to scroll the sidebar.
    private static TagGraph TwoTallTags(string name = "First")
    {
        Tag[] children = Enumerable.Range(2000, 40).Select(id => new Tag { Id = id, Name = $"Child {id}" }).ToArray();

        return TagGraph.From([ new Tag { Id = 1000, Name = name }, new Tag { Id = 1001, Name = "Second" }, .. children ],
                             children.SelectMany(child => new[] { new TagLink(child.Id, 1000), new TagLink(child.Id, 1001) }));
    }

    private static ScrollViewer ScrollToTheFoot(Window window)
    {
        ScrollViewer scroller = Shown<ScrollViewer>(window).Single();

        scroller.ScrollToEnd();
        HeadlessFrames.Settle();

        scroller.Offset.Y.ShouldBeGreaterThan(0);

        return scroller;
    }

    [ Fact ]
    public Task AnotherTagIsShownFromTheTop()
        => HeadlessSession.RunAsync(async () =>
        {
            (DocumentFixture f, MainWindow window) = await ShowAsync(TwoTallTags(), 1000);

            ScrollViewer scroller = ScrollToTheFoot(window);

            f.View.SelectedTagId = 1001;
            HeadlessFrames.Settle();

            scroller.Offset.Y.ShouldBe(0);

            ShellProbe.Close(window);
        });

    [ Fact ]
    public Task AnEditOfTheSameTagKeepsThePlace()
        => HeadlessSession.RunAsync(async () =>
        {
            (DocumentFixture f, MainWindow window) = await ShowAsync(TwoTallTags(), 1000);

            ScrollViewer scroller = ScrollToTheFoot(window);
            Vector place = scroller.Offset;

            await f.ShowAsync(TwoTallTags("Renamed"));
            HeadlessFrames.Settle();

            Shown<TextBlock>(window).ShouldContain(text => text.Text == "Renamed");
            scroller.Offset.ShouldBe(place);

            ShellProbe.Close(window);
        });

    [ Fact ]
    public Task AToastLiesOverTheSidebar()
        => HeadlessSession.RunAsync(async () =>
        {
            ToastHostViewModel toasts = new(new ManualTimeProvider());

            (DocumentFixture _, MainWindow window) = await ShowAsync(Family(), 1001, toasts);

            toasts.Show(ToastKind.Success, "message");
            HeadlessFrames.Settle();

            Border toast = window.GetVisualDescendants().OfType<Border>().Single(border => border.Classes.Contains("toast"));
            Point centre = DialogProbe.CentreOf(window, toast);

            centre.X.ShouldBeGreaterThan(RightEdge(window, Sidebar(window)) - 270);
            (window.InputHitTest(centre) as Visual).ShouldNotBeNull().GetSelfAndVisualAncestors().ShouldContain(toast);

            ShellProbe.Close(window);
        });

    [ Fact ]
    public Task SelectingOnTheCanvasUnderTheSidebarPansTheTagClear()
        => HeadlessSession.RunAsync(async () =>
        {
            (DocumentFixture f, MainWindow window) = await ShowAsync(Family(), 1001);

            GraphCanvas canvas = window.GetVisualDescendants().OfType<GraphCanvas>().Single();
            GraphScene scene = f.View.Scene.ShouldNotBeNull();
            // The harness puts each tag at ten times its ID, so only the built-in tag stands clear of the others.
            Point2 centre = scene.Positions[1];
            double width = canvas.Bounds.Width;

            f.View.SelectedTagId = null;
            f.View.Viewport = new GraphViewport(1, width - 100 - centre.X, 200 - centre.Y);
            HeadlessFrames.Settle();

            Click(window, canvas.TranslatePoint(new Point(width - 100, 200), window)!.Value);

            f.View.SelectedTagId.ShouldBe(1);
            canvas.Viewport.ShouldBe(f.View.Viewport);
            canvas.Viewport.ToScreen(new Point2(centre.X + scene.Sizes[1].Width / 2, centre.Y)).X.ShouldBe(width - 294, 1e-9);

            ShellProbe.Close(window);
        });
}
