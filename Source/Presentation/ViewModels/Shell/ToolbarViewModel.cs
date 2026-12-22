namespace Erdmier.TagStudioTagEditor.Presentation.ViewModels.Shell;

/// <summary>The toolbar (SDD §9.3): the layout buttons, the zoom controls and New Tag. It belongs to the UI thread.</summary>
public sealed partial class ToolbarViewModel : ViewModelBase
{
    private readonly GraphViewModel _graph;

    /// <summary>Initialises the view model for the XAML designer, which never runs a command.</summary>
    public ToolbarViewModel() : this(new GraphViewModel(), new TagCommands())
    {
    }

    /// <summary>Initialises the view model.</summary>
    /// <param name="graph">The canvas's view model, whose layout and viewport the toolbar shows and changes.</param>
    /// <param name="tags">The commands that change tags.</param>
    [ ActivatorUtilitiesConstructor ]
    public ToolbarViewModel(GraphViewModel graph, TagCommands tags)
    {
        _graph = graph;
        Tags = tags;

        graph.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName == nameof(GraphViewModel.Kind))
            {
                OnPropertyChanged(nameof(IsForceDirected));
                OnPropertyChanged(nameof(IsHierarchical));
                OnPropertyChanged(nameof(IsCircular));
            }
            else if (change.PropertyName == nameof(GraphViewModel.Viewport))
            {
                OnPropertyChanged(nameof(ZoomText));
            }
        };
    }

    /// <summary>Gets the commands that change tags.</summary>
    public TagCommands Tags { get; }

    /// <summary>Gets whether Force-Directed is the layout in use.</summary>
    public bool IsForceDirected => _graph.Kind == LayoutKind.ForceDirected;

    /// <summary>Gets whether Hierarchical is the layout in use.</summary>
    public bool IsHierarchical => _graph.Kind == LayoutKind.Hierarchical;

    /// <summary>Gets whether Circular is the layout in use.</summary>
    public bool IsCircular => _graph.Kind == LayoutKind.Circular;

    /// <summary>Gets the zoom as a percentage, rounded half away from zero.</summary>
    public string ZoomText => string.Format(CultureInfo.CurrentCulture, Strings.ZoomPercent, (int) Math.Round(_graph.Viewport.Zoom * 100, MidpointRounding.AwayFromZero));

    // A click while an earlier layout runs counts: the coordinator cancels the stale one.
    [ RelayCommand(AllowConcurrentExecutions = true) ]
    private Task SwitchLayoutAsync(LayoutKind kind) => _graph.SwitchToAsync(kind);

    [ RelayCommand ]
    private void ZoomIn() => _graph.ZoomBy(GraphViewport.ButtonIn);

    [ RelayCommand ]
    private void ZoomOut() => _graph.ZoomBy(GraphViewport.ButtonOut);

    [ RelayCommand ]
    private void Fit() => _graph.Fit();
}
