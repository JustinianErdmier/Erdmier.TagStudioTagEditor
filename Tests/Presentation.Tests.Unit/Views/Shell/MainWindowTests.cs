using Avalonia.VisualTree;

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

                    foreach (Point2 centre in scene.Positions.Values)
                    {
                        Point2 screen = viewModel.Graph.Viewport.ToScreen(centre);

                        screen.X.ShouldBeInRange(0, canvas.Bounds.Width);
                        screen.Y.ShouldBeInRange(0, canvas.Bounds.Height);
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
