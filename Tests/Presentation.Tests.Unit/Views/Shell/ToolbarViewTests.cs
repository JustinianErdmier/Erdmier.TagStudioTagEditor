using Avalonia.Automation;
using Avalonia.Controls.Presenters;

namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Views.Shell;

public sealed class ToolbarViewTests
{
    private static Window Show(ToolbarViewModel viewModel, out ToolbarView view, Control? below = null)
    {
        view = new ToolbarView { DataContext = viewModel };

        DockPanel dock = new();

        DockPanel.SetDock(view, Dock.Top);
        dock.Children.Add(view);

        // The last child fills what is left, so the bar keeps its own height.
        dock.Children.Add(below ?? new Border());

        Window window = new() { Width = 800, Height = 400, Content = dock };

        window.Show();

        HeadlessFrames.Settle();

        return window;
    }

    private static Button ButtonLabelled(Visual root, string label) => root.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, label));

    private static Point CentreOf(Control control, Window window) => control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;

    private static Color Resource(string key) => ((ISolidColorBrush)Avalonia.Application.Current!.FindResource(key)!).Color;

    private static ContentPresenter PresenterOf(Button button) => button.GetVisualDescendants().OfType<ContentPresenter>().Single(presenter => presenter.Name == "PART_ContentPresenter");

    [ Fact ]
    public Task TheBarIsFortyFourHighAndHoldsEveryControl()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            Window window = Show(new ToolbarViewModel(f.View, f.Tags), out ToolbarView view);

            view.Bounds.Height.ShouldBe(44);

            foreach (string label in new[] { "Force-Directed", "Hierarchical", "Circular", "−", "+", "Fit" })
            {
                ButtonLabelled(view, label).IsVisible.ShouldBeTrue();
            }

            view.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text).ShouldContain("Layout:");
            view.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text).ShouldContain("100%");

            window.Close();
        });

    [ Fact ]
    public Task ClickingALayoutButtonSwitchesAndMovesTheHighlight()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            Window window = Show(new ToolbarViewModel(f.View, f.Tags), out ToolbarView view);
            Button circular = ButtonLabelled(view, "Circular");

            Button forceDirected = ButtonLabelled(view, "Force-Directed");

            forceDirected.Classes.Contains("active").ShouldBeTrue();
            circular.Classes.Contains("active").ShouldBeFalse();

            window.MouseDown(CentreOf(circular, window), MouseButton.Left);
            window.MouseUp(CentreOf(circular, window), MouseButton.Left);

            HeadlessFrames.Settle();

            f.View.Kind.ShouldBe(LayoutKind.Circular);
            circular.Classes.Contains("active").ShouldBeTrue();
            forceDirected.Classes.Contains("active").ShouldBeFalse();

            window.Close();
        });

    [ Fact ]
    public Task OnlyTheActiveButtonOffersToRunAgain()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            Window window = Show(new ToolbarViewModel(f.View, f.Tags), out ToolbarView view);

            ToolTip.GetTip(ButtonLabelled(view, "Force-Directed")).ShouldBe(Strings.RerunLayoutTip);
            ToolTip.GetTip(ButtonLabelled(view, "Circular")).ShouldBeNull();

            window.Close();
        });

    [ Theory ]
    [ InlineData("Force-Directed") ]
    [ InlineData("Circular") ]
    public Task TheActiveButtonKeepsItsColourWhenHovered(string label)
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            ToolbarViewModel toolbar = new(f.View, f.Tags);
            Window window = Show(toolbar, out ToolbarView view);

            if (label == "Circular")
            {
                await toolbar.SwitchLayoutCommand.ExecuteAsync(LayoutKind.Circular);
            }

            Button button = ButtonLabelled(view, label);

            window.MouseMove(CentreOf(button, window));

            HeadlessFrames.Settle();

            button.IsPointerOver.ShouldBeTrue();

            ContentPresenter presenter = PresenterOf(button);

            ((ISolidColorBrush)presenter.Background!).Color.ShouldBe(Resource("ActiveLayoutFillBrush"));
            ((ISolidColorBrush)presenter.BorderBrush!).Color.ShouldBe(Resource("ActiveLayoutBorderBrush"));
            ((ISolidColorBrush)presenter.Foreground!).Color.ShouldBe(Resource("ActiveLayoutTextBrush"));

            window.Close();
        });

    [ Fact ]
    public Task TheActiveButtonKeepsItsColourWhenPressed()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            Window window = Show(new ToolbarViewModel(f.View, f.Tags), out ToolbarView view);
            Button button = ButtonLabelled(view, "Force-Directed");
            Point centre = CentreOf(button, window);

            window.MouseMove(centre);
            window.MouseDown(centre, MouseButton.Left);

            HeadlessFrames.Settle();

            button.IsPressed.ShouldBeTrue();

            ContentPresenter presenter = PresenterOf(button);

            ((ISolidColorBrush)presenter.Background!).Color.ShouldBe(Resource("ActiveLayoutFillBrush"));
            ((ISolidColorBrush)presenter.BorderBrush!).Color.ShouldBe(Resource("ActiveLayoutBorderBrush"));

            window.MouseUp(centre, MouseButton.Left);
            window.Close();
        });

    [ Fact ]
    public Task AnInactiveButtonHasTheControlColours()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            Window window = Show(new ToolbarViewModel(f.View, f.Tags), out ToolbarView view);
            ContentPresenter presenter = PresenterOf(ButtonLabelled(view, "Circular"));

            ((ISolidColorBrush)presenter.Background!).Color.ShouldBe(Resource("ControlFillBrush"));
            ((ISolidColorBrush)presenter.BorderBrush!).Color.ShouldBe(Resource("ControlBorderBrush"));
            ((ISolidColorBrush)presenter.Foreground!).Color.ShouldBe(Resource("ControlTextBrush"));

            window.Close();
        });

    [ Fact ]
    public Task NewTagIsOnTheToolbarAndTheStartScreen()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            Window window = Show(new ToolbarViewModel(f.View, f.Tags), out ToolbarView view);
            Button newTag = ButtonLabelled(view, "+ New Tag");

            // Last in the bar, after a separator.
            CentreOf(newTag, window).X.ShouldBeGreaterThan(CentreOf(ButtonLabelled(view, "Fit"), window).X);
            view.GetVisualDescendants().OfType<Button>().Last().ShouldBeSameAs(newTag);

            Border separator = view.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "NewTagSeparator");

            separator.Bounds.Width.ShouldBe(1);
            CentreOf(separator, window).X.ShouldBeGreaterThan(CentreOf(ButtonLabelled(view, "Fit"), window).X);
            CentreOf(separator, window).X.ShouldBeLessThan(CentreOf(newTag, window).X);

            ContentPresenter presenter = PresenterOf(newTag);

            ShouldBePrimary(presenter);

            window.MouseMove(CentreOf(newTag, window));
            HeadlessFrames.Settle();

            newTag.IsPointerOver.ShouldBeTrue();
            ShouldBePrimary(presenter);

            window.MouseDown(CentreOf(newTag, window), MouseButton.Left);
            window.MouseUp(CentreOf(newTag, window), MouseButton.Left);

            await f.Dialogs.Received(1).EditTagAsync(Arg.Any<TagGraph>(), null, null);

            window.Close();
        });

    [ Fact ]
    public Task NewTagIsDisabledWhileADialogueIsOpen()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            Window window = Show(new ToolbarViewModel(f.View, f.Tags), out ToolbarView view);
            Button newTag = ButtonLabelled(view, "+ New Tag");
            TaskCompletionSource<TagDraft?> editor = new();

            f.Dialogs.EditTagAsync(Arg.Any<TagGraph>(), Arg.Any<int?>(), Arg.Any<int?>()).Returns(editor.Task);

            newTag.IsEffectivelyEnabled.ShouldBeTrue();

            Task editing = f.Tags.NewTagCommand.ExecuteAsync(null);

            HeadlessFrames.Settle();

            newTag.IsEffectivelyEnabled.ShouldBeFalse();

            editor.SetResult(null);
            await f.FinishAsync(editing);
            HeadlessFrames.Settle();

            newTag.IsEffectivelyEnabled.ShouldBeTrue();

            window.Close();
        });

    private static void ShouldBePrimary(ContentPresenter presenter)
    {
        ((ISolidColorBrush)presenter.Background!).Color.ShouldBe(Resource("PrimaryButtonFillBrush"));
        ((ISolidColorBrush)presenter.BorderBrush!).Color.ShouldBe(Resource("PrimaryButtonBorderBrush"));
        ((ISolidColorBrush)presenter.Foreground!).Color.ShouldBe(Resource("PrimaryButtonTextBrush"));
    }

    [ Fact ]
    public Task SymbolButtonsHaveNames()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            Window window = Show(new ToolbarViewModel(f.View, f.Tags), out ToolbarView view);
            Button minus = ButtonLabelled(view, "−");
            Button plus = ButtonLabelled(view, "+");

            AutomationProperties.GetName(minus).ShouldBe("Zoom out");
            AutomationProperties.GetName(plus).ShouldBe("Zoom in");
            ToolTip.GetTip(minus).ShouldBe("Zoom out");
            ToolTip.GetTip(plus).ShouldBe("Zoom in");
            ToolTip.GetTip(ButtonLabelled(view, "Fit")).ShouldBe("Fit the whole graph in view");

            window.Close();
        });

    [ Fact ]
    public Task TheZoomButtonsAndTheWheelMoveThePercentage()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            ToolbarViewModel toolbar = new(f.View, f.Tags);
            GraphView graph = new() { DataContext = f.View };
            Window window = Show(toolbar, out ToolbarView view, graph);

            TextBlock percentage = view.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == "100%");

            window.MouseDown(CentreOf(ButtonLabelled(view, "+"), window), MouseButton.Left);
            window.MouseUp(CentreOf(ButtonLabelled(view, "+"), window), MouseButton.Left);

            HeadlessFrames.Settle();

            percentage.Text.ShouldBe("115%");

            window.MouseWheel(new Point(400, 250), new Vector(0, 1));

            HeadlessFrames.Settle();

            percentage.Text.ShouldBe("124%");

            window.Close();
        });
}
