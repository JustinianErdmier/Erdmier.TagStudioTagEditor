namespace Erdmier.TagStudioTagEditor.Presentation.Views.Shell;

/// <summary>The main window: chrome only. Content regions are <c>UserControl</c> + view-model pairs resolved by the <see cref="ViewLocator" />.</summary>
public sealed partial class MainWindow : Window
{
    /// <summary>Initialises the window from its XAML.</summary>
    public MainWindow() => InitializeComponent();

    private void OnExitClick(object? sender, RoutedEventArgs e) => Close();
}
