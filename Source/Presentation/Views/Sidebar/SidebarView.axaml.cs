namespace Erdmier.TagStudioTagEditor.Presentation.Views.Sidebar;

/// <summary>The selected tag's details over the canvas's right edge (SDD §7.5).</summary>
public sealed partial class SidebarView : UserControl
{
    // The ID of the tag the details were last of.
    private int? _shown;

    /// <summary>Initialises the view from its XAML.</summary>
    public SidebarView()
    {
        InitializeComponent();
    }

    // Another tag is read from its name down; an edit of the same tag leaves the reader where they were.
    private void OnDetailsChanged(object? sender, EventArgs e)
    {
        int? id = (sender as Control)?.DataContext is TagDetails details ? details.Id : null;

        if (id != _shown)
        {
            _shown = id;
            Scroller.Offset = default;
        }
    }
}
