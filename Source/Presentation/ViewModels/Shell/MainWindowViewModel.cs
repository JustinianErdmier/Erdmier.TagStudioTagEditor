namespace Erdmier.TagStudioTagEditor.Presentation.ViewModels.Shell;

/// <summary>The main window's state. Its regions gain their own view models as the milestones add them (SDD §9.6).</summary>
public sealed partial class MainWindowViewModel : ViewModelBase
{
    /// <summary>The window title while no graph is open (SDD §9.1).</summary>
    public const string StartTitle = "TagStudio — Tag Graph View";

    /// <summary>The window title.</summary>
    [ ObservableProperty ]
    public partial string Title { get; set; } = StartTitle;
}
