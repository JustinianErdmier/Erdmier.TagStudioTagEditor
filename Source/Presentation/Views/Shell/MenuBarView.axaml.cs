namespace Erdmier.TagStudioTagEditor.Presentation.Views.Shell;

/// <summary>The File menu on the left of the menu bar and the counts on its right.</summary>
public sealed partial class MenuBarView : UserControl
{
    /// <summary>Initialises the view from its XAML.</summary>
    public MenuBarView() => InitializeComponent();

    // The window's closing logic asks about unsaved changes, so Exit has nothing to ask itself.
    private void OnExitClick(object? sender, RoutedEventArgs e) => (TopLevel.GetTopLevel(this) as Window)?.Close();
}
