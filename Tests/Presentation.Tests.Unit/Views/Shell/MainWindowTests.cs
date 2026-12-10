using System.Reflection;

using Avalonia.VisualTree;

using Erdmier.TagStudioTagEditor.Application.Features.Documents.LoadDemoGraph;
using Erdmier.TagStudioTagEditor.Infrastructure.Storage;
using Erdmier.TagStudioTagEditor.Presentation.Composition;

namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Views.Shell;

public sealed class MainWindowTests
{
    private static readonly Point OnTheCanvas = new(600, 400);

    [ Fact ]
    public Task OpensWithTheStartTitle()
        => HeadlessSession.RunAsync(() =>
        {
            MainWindow window = new()
            {
                DataContext = new MainWindowViewModel()
            };

            window.Show();

            window.IsVisible.ShouldBeTrue();
            window.Title.ShouldBe(MainWindowViewModel.StartTitle);

            window.Close();
        });

    [ Fact ]
    public Task LoadDemoShowsTheGraph()
        => HeadlessSession.RunAsync(async () =>
        {
            // The real services over a folder of the test's own, so the owner's log is never written to.
            string folder = Path.Combine(Path.GetTempPath(), "TagStudioTagEditorTests-" + Guid.NewGuid().ToString("N"));

            try
            {
                using (ServiceProvider services = PresentationCompositionRoot.BuildServiceProvider(new AppDataPaths(folder)))
                {
                    MainWindowViewModel viewModel = services.GetRequiredService<MainWindowViewModel>();
                    MainWindow window = new() { DataContext = viewModel };

                    window.Show();
                    Dispatcher.UIThread.RunJobs();

                    await viewModel.LoadDemoCommand.ExecuteAsync(null);

                    GraphScene scene = viewModel.Graph.Scene.ShouldNotBeNull();
                    GraphCanvas canvas = window.GetVisualDescendants().OfType<GraphCanvas>().Single();

                    scene.Positions.Count.ShouldBe(28);
                    canvas.Bounds.Width.ShouldBeGreaterThan(0);

                    // Every tag's whole box is on the canvas, not only its centre.
                    foreach ((int id, Point2 centre) in scene.Positions)
                    {
                        NodeSize size = scene.Sizes[id];
                        Point2 topLeft = viewModel.Graph.Viewport.ToScreen(new Point2(centre.X - size.Width / 2, centre.Y - size.Height / 2));
                        Point2 bottomRight = viewModel.Graph.Viewport.ToScreen(new Point2(centre.X + size.Width / 2, centre.Y + size.Height / 2));

                        topLeft.X.ShouldBeGreaterThanOrEqualTo(0);
                        topLeft.Y.ShouldBeGreaterThanOrEqualTo(0);
                        bottomRight.X.ShouldBeLessThanOrEqualTo(canvas.Bounds.Width);
                        bottomRight.Y.ShouldBeLessThanOrEqualTo(canvas.Bounds.Height);
                    }

                    canvas.Scene.ShouldBeSameAs(scene);

                    window.Close();
                }
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, recursive: true);
                }
            }
        });

    [ Fact ]
    public Task AFailedLoadIsLoggedAtError()
        => HeadlessSession.RunAsync(async () =>
        {
            ISender sender = Substitute.For<ISender>();
            RecordingLogger<MainWindowViewModel> logger = new();
            ErrorOr<GraphDocument> failed = Error.Failure("Demo.Missing", "The demo is missing.");

            sender.Send(Arg.Any<LoadDemoGraphQuery>(), Arg.Any<CancellationToken>()).Returns(new ValueTask<ErrorOr<GraphDocument>>(failed));

            MainWindowViewModel viewModel = new(new GraphViewModel(), sender, logger);

            await viewModel.LoadDemoCommand.ExecuteAsync(null);

            logger.Entries.Count.ShouldBe(1);
            logger.Entries[0].Level.ShouldBe(LogLevel.Error);
            viewModel.Graph.Scene.ShouldBeNull();
        });

    // Alt+left-drag pans the canvas; the Alt that comes up after it must not open the File menu and take the focus.
    [ Fact ]
    public Task ReleasingTheMouseThenAltLeavesTheMenuClosed()
        => HeadlessSession.RunAsync(() =>
        {
            (MainWindow window, Menu menu) = ShowWindow();

            window.KeyPress(Key.LeftAlt, RawInputModifiers.Alt, PhysicalKey.AltLeft, null);
            window.MouseDown(OnTheCanvas, MouseButton.Left, RawInputModifiers.Alt);
            window.MouseMove(OnTheCanvas + new Point(30, 10), RawInputModifiers.Alt | RawInputModifiers.LeftMouseButton);
            window.MouseUp(OnTheCanvas + new Point(30, 10), MouseButton.Left, RawInputModifiers.Alt);
            window.KeyRelease(Key.LeftAlt, RawInputModifiers.None, PhysicalKey.AltLeft, null);

            menu.IsOpen.ShouldBeFalse();

            window.Close();
        });

    [ Fact ]
    public Task ReleasingAltThenTheMouseLeavesTheMenuClosed()
        => HeadlessSession.RunAsync(() =>
        {
            (MainWindow window, Menu menu) = ShowWindow();

            window.KeyPress(Key.LeftAlt, RawInputModifiers.Alt, PhysicalKey.AltLeft, null);
            window.MouseDown(OnTheCanvas, MouseButton.Left, RawInputModifiers.Alt);
            window.KeyRelease(Key.LeftAlt, RawInputModifiers.LeftMouseButton, PhysicalKey.AltLeft, null);
            window.MouseUp(OnTheCanvas, MouseButton.Left, RawInputModifiers.None);

            menu.IsOpen.ShouldBeFalse();

            window.Close();
        });

    // Alt+Tab away: the window never sees Alt come up. What follows must not leave the next tap of Alt swallowed.
    [ Fact ]
    public Task DeactivatingTheWindowForgetsAnAltThatWentDown()
        => HeadlessSession.RunAsync(() =>
        {
            (MainWindow window, Menu menu) = ShowWindow();

            window.KeyPress(Key.LeftAlt, RawInputModifiers.Alt, PhysicalKey.AltLeft, null);
            window.MouseDown(OnTheCanvas, MouseButton.Left, RawInputModifiers.Alt);
            window.MouseUp(OnTheCanvas, MouseButton.Left, RawInputModifiers.Alt);

            // What the platform reports when the user switches to another window; headless windows cannot lose activation, so the handler is called as the platform would.
            typeof(WindowBase).GetMethod("HandleDeactivated", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(window, null);

            window.KeyPress(Key.LeftAlt, RawInputModifiers.Alt, PhysicalKey.AltLeft, null);
            window.KeyRelease(Key.LeftAlt, RawInputModifiers.None, PhysicalKey.AltLeft, null);

            menu.IsOpen.ShouldBeTrue();

            window.Close();
        });

    [ Fact ]
    public Task AClickWithoutAltIsNotAnAltClick()
        => HeadlessSession.RunAsync(() =>
        {
            (MainWindow window, Menu menu) = ShowWindow();

            // Alt went down and its release was lost; a later click has no Alt in it.
            window.KeyPress(Key.LeftAlt, RawInputModifiers.Alt, PhysicalKey.AltLeft, null);
            window.MouseDown(OnTheCanvas, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(OnTheCanvas, MouseButton.Left, RawInputModifiers.None);
            window.KeyRelease(Key.LeftAlt, RawInputModifiers.None, PhysicalKey.AltLeft, null);

            menu.IsOpen.ShouldBeTrue();

            window.Close();
        });

    [ Fact ]
    public Task ATapOfAltOpensTheMenu()
        => HeadlessSession.RunAsync(() =>
        {
            (MainWindow window, Menu menu) = ShowWindow();

            window.KeyPress(Key.LeftAlt, RawInputModifiers.Alt, PhysicalKey.AltLeft, null);
            window.KeyRelease(Key.LeftAlt, RawInputModifiers.None, PhysicalKey.AltLeft, null);

            menu.IsOpen.ShouldBeTrue();

            window.Close();
        });

    private static (MainWindow Window, Menu Menu) ShowWindow()
    {
        MainWindow window = new() { DataContext = new MainWindowViewModel() };

        window.Show();
        Dispatcher.UIThread.RunJobs();

        return (window, window.GetVisualDescendants().OfType<Menu>().Single());
    }
}
