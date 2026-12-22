using Avalonia.Controls.Presenters;

namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Views.Graph;

public sealed class CanvasOverlayViewTests
{
    private static Window Show(DocumentFixture f, out CanvasOverlayView overlay, out GraphView graph)
    {
        graph = new GraphView { DataContext = f.View };
        overlay = new CanvasOverlayView { DataContext = new CanvasOverlayViewModel(f.Service, f.Tags) };

        Window window = new() { Width = 800, Height = 600, Content = new Panel { Children = { graph, overlay } } };

        window.Show();

        HeadlessFrames.Settle();

        return window;
    }

    private static Button ButtonLabelled(Visual root, string label) => root.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, label));

    private static Point CentreOf(Control control, Window window) => control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;

    private static List<string?> TextsOf(Visual root) => root.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text).ToList();

    [ Fact ]
    public Task TheMessageIsCentredAndNoWiderThan360()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            Window window = Show(f, out CanvasOverlayView overlay, out _);

            List<string?> texts = TextsOf(overlay);

            texts.ShouldContain("No graph open");
            texts.ShouldContain("Create a tag, open a saved tag graph (.json), or load the demo graph to explore.");

            Button open = ButtonLabelled(overlay, "Open…");
            Button demo = ButtonLabelled(overlay, "Load Demo");
            Border box = overlay.FindControl<Border>("Message").ShouldNotBeNull();

            box.Bounds.Width.ShouldBeLessThanOrEqualTo(360);

            Point centre = CentreOf(box, window);

            centre.X.ShouldBe(400, 1);
            centre.Y.ShouldBe(300, 1);
            demo.Bounds.Left.ShouldBeGreaterThan(open.Bounds.Right - 1);

            window.Close();
        });

    [ Fact ]
    public Task TheMessageFollowsTheDocument()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            Window window = Show(f, out CanvasOverlayView overlay, out _);

            overlay.IsEffectivelyVisible.ShouldBeTrue();

            await f.RunAsync(f.Service.NewCommand);
            HeadlessFrames.Settle();

            overlay.IsEffectivelyVisible.ShouldBeTrue();
            TextsOf(overlay).ShouldContain("This graph is empty");

            await f.RunAsync(f.Service.LoadDemoCommand);
            HeadlessFrames.Settle();

            overlay.IsEffectivelyVisible.ShouldBeFalse();
            overlay.GetVisualDescendants().OfType<Button>().ShouldAllBe(button => !button.IsEffectivelyVisible);

            await f.RunAsync(f.Service.CloseCommand);
            HeadlessFrames.Settle();

            overlay.IsEffectivelyVisible.ShouldBeTrue();
            TextsOf(overlay).ShouldContain("No graph open");

            window.Close();
        });

    [ Fact ]
    public Task TheMessageLetsClicksThrough()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            Window window = Show(f, out CanvasOverlayView overlay, out GraphView graph);

            HeadlessFrames.Settle();

            window.InputHitTest(new Point(20, 20)).ShouldBeSameAs(graph.Surface);
            window.InputHitTest(new Point(780, 580)).ShouldBeSameAs(graph.Surface);
            window.InputHitTest(CentreOf(ButtonLabelled(overlay, "Open…"), window)).ShouldNotBeSameAs(graph.Surface);

            // Once the message has gone, the whole canvas is clickable.
            await f.RunAsync(f.Service.LoadDemoCommand);
            HeadlessFrames.Settle();

            window.InputHitTest(new Point(400, 300)).ShouldBeSameAs(graph.Surface);

            window.Close();
        });

    [ Fact ]
    public Task NewTagIsOnTheToolbarAndTheStartScreen()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            Window window = Show(f, out CanvasOverlayView overlay, out _);
            Button newTag = ButtonLabelled(overlay, "+ New Tag");

            overlay.GetVisualDescendants().OfType<Button>().First().ShouldBeSameAs(newTag);
            CentreOf(newTag, window).X.ShouldBeLessThan(CentreOf(ButtonLabelled(overlay, "Open…"), window).X);

            ContentPresenter presenter = newTag.GetVisualDescendants().OfType<ContentPresenter>().Single(part => part.Name == "PART_ContentPresenter");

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

    private static void ShouldBePrimary(ContentPresenter presenter)
    {
        Color Resource(string key) => ((ISolidColorBrush)Avalonia.Application.Current!.FindResource(key)!).Color;

        ((ISolidColorBrush)presenter.Background!).Color.ShouldBe(Resource("PrimaryButtonFillBrush"));
        ((ISolidColorBrush)presenter.BorderBrush!).Color.ShouldBe(Resource("PrimaryButtonBorderBrush"));
        ((ISolidColorBrush)presenter.Foreground!).Color.ShouldBe(Resource("PrimaryButtonTextBrush"));
    }

    [ Fact ]
    public Task TheButtonsRunTheDocumentCommands()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            Window window = Show(f, out CanvasOverlayView overlay, out _);
            Point open = CentreOf(ButtonLabelled(overlay, "Open…"), window);

            window.MouseDown(open, MouseButton.Left);
            window.MouseUp(open, MouseButton.Left);

            await f.Dialogs.Received(1).PickFileToOpenAsync();

            f.Service.IsOpen.ShouldBeTrue();

            // Start again from nothing for the demo button.
            await f.RunAsync(f.Service.CloseCommand);
            HeadlessFrames.Settle();

            Point demo = CentreOf(ButtonLabelled(overlay, "Load Demo"), window);

            window.MouseDown(demo, MouseButton.Left);
            window.MouseUp(demo, MouseButton.Left);

            f.Service.IsOpen.ShouldBeTrue();
            f.Service.Graph.Tags.ShouldBe([ DocumentFixture.Alpha ]);

            window.Close();
        });
}
