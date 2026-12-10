namespace Erdmier.TagStudioTagEditor.Presentation.ViewModels.Shell;

/// <summary>The main window's state. Its regions gain their own view models as the milestones add them (SDD §9.6).</summary>
public sealed partial class MainWindowViewModel : ViewModelBase
{
    /// <summary>The window title while no graph is open (SDD §9.1).</summary>
    public const string StartTitle = "TagStudio — Tag Editor";

    private readonly ISender _sender;
    private readonly ILogger<MainWindowViewModel> _logger;

    /// <summary>Initialises the view model for the XAML designer, which never runs its commands.</summary>
    public MainWindowViewModel() : this(new GraphViewModel(), null!, Microsoft.Extensions.Logging.Abstractions.NullLogger<MainWindowViewModel>.Instance)
    {
    }

    /// <summary>Initialises the view model.</summary>
    /// <param name="graph">The graph canvas's view model.</param>
    /// <param name="sender">Sends the queries.</param>
    /// <param name="logger">The logger.</param>
    [ ActivatorUtilitiesConstructor ]
    public MainWindowViewModel(GraphViewModel graph, ISender sender, ILogger<MainWindowViewModel> logger)
    {
        Graph = graph;
        _sender = sender;
        _logger = logger;
    }

    /// <summary>Gets the graph canvas's view model.</summary>
    public GraphViewModel Graph { get; }

    /// <summary>The window title.</summary>
    [ ObservableProperty ]
    public partial string Title { get; set; } = StartTitle;

    [ RelayCommand ]
    private async Task LoadDemoAsync()
    {
        ErrorOr<GraphDocument> loaded = await _sender.Send(new LoadDemoGraphQuery());

        if (loaded.IsError)
        {
            _logger.LogError("Loading the demo graph failed with {ErrorCode}", loaded.FirstError.Code);

            return;
        }

        await Graph.OpenAsync(loaded.Value);
    }
}
