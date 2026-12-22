namespace Erdmier.TagStudioTagEditor.Presentation.Views.Graph;

/// <summary>The context menu of a tag on the canvas (SDD §7.4). Avalonia gives it the arrow keys, <c>Esc</c> and the menu key, and keeps it on the screen.</summary>
public sealed partial class GraphContextMenuView : ContextMenu
{
    /// <summary>Initialises the menu from its XAML.</summary>
    public GraphContextMenuView() => InitializeComponent();

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(ContextMenu);
}
