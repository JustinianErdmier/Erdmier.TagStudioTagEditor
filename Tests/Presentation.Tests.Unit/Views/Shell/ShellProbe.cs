namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Views.Shell;

/// <summary>Shows the main window over a <see cref="DocumentFixture" /> and finds the File menu's items.</summary>
internal static class ShellProbe
{
    /// <summary>Shows a main window whose view models are the fixture's.</summary>
    public static MainWindow Show(DocumentFixture fixture, ToastHostViewModel? toasts = null)
    {
        toasts ??= new ToastHostViewModel(new ManualTimeProvider());

        MainWindow window = new() { DataContext = new MainWindowViewModel(fixture.Service, fixture.View, new MenuBarViewModel(fixture.Service), new ToolbarViewModel(fixture.View, fixture.Tags), new CanvasOverlayViewModel(fixture.Service, fixture.Tags), new SidebarViewModel(fixture.Service, fixture.View, fixture.Tags), new GraphContextMenuViewModel(fixture.Tags), toasts) };

        window.Show();
        Dispatcher.UIThread.RunJobs();

        return window;
    }

    /// <summary>Closes the window as the user would, and lets what that asks run.</summary>
    public static void Close(MainWindow window)
    {
        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Opens the File menu and returns the item whose header is <paramref name="header" />. A menu's items exist only once its popup is open.</summary>
    public static MenuItem Item(MainWindow window, string header)
    {
        MenuItem file = window.GetVisualDescendants().OfType<MenuItem>().First(item => Equals(item.Header, Strings.MenuFile));

        file.IsSubMenuOpen = true;
        Dispatcher.UIThread.RunJobs();

        return file.GetVisualDescendants().OfType<MenuItem>().Concat(file.Items.OfType<MenuItem>()).First(item => Equals(item.Header, header));
    }

    /// <summary>Presses a menu item with the mouse.</summary>
    public static void Click(MainWindow window, MenuItem item)
    {
        Point point = item.TranslatePoint(new Point(item.Bounds.Width / 2, item.Bounds.Height / 2), window)!.Value;

        window.MouseMove(point);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);

        Dispatcher.UIThread.RunJobs();
    }
}
