namespace Erdmier.TagStudioTagEditor.Presentation.ViewModels.Graph;

/// <summary>
/// The graph canvas's state (SDD §9.1): the scene the <see cref="LayoutCoordinator" /> keeps, where the graph sits on the screen, and which tag is selected or hovered. It belongs to the UI
/// thread.
/// </summary>
public sealed partial class GraphViewModel : ViewModelBase
{
    /// <summary>The width of the details sidebar, which lies over the canvas's right edge while a tag is selected.</summary>
    public const double SidebarWidth = 270;

    // The gap a newly selected tag is left clear of the sidebar by.
    private const double SidebarClearance = 24;

    private readonly LayoutCoordinator _coordinator;

    // The canvas's last size; nothing can be fitted to it until the canvas has been laid out.
    private Size _size;

    /// <summary>Initialises the view model for the XAML designer; it never lays anything out.</summary>
    public GraphViewModel() : this(new LayoutCoordinator(null!, null!, TimeProvider.System, null!))
    {
    }

    /// <summary>Initialises the view model.</summary>
    /// <param name="coordinator">Lays the graph out and keeps the scene.</param>
    [ ActivatorUtilitiesConstructor ]
    public GraphViewModel(LayoutCoordinator coordinator)
    {
        _coordinator = coordinator;

        coordinator.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName is nameof(LayoutCoordinator.Scene) or nameof(LayoutCoordinator.IsArranging) or nameof(LayoutCoordinator.Kind))
            {
                OnPropertyChanged(change.PropertyName);
            }
        };

        coordinator.FitRequested += (_, _) => Fit();
    }

    /// <summary>Raised when the canvas asks to edit the selected tag.</summary>
    public event EventHandler? EditRequested;

    /// <summary>Raised when the canvas asks to delete the selected tag.</summary>
    public event EventHandler? DeleteRequested;

    /// <summary>Raised when the canvas should take the keyboard focus, so that the keys act on the selected tag.</summary>
    public event EventHandler? CanvasFocusRequested;

    /// <summary>Gets the graph with its positions and routes, or <c>null</c> when nothing is open.</summary>
    public GraphScene? Scene => _coordinator.Scene;

    /// <summary>Gets whether a layout has taken long enough for the progress bar to show.</summary>
    public bool IsArranging => _coordinator.IsArranging;

    /// <summary>Gets the layout in use.</summary>
    public LayoutKind Kind => _coordinator.Kind;

    // The width of canvas the sidebar leaves to be seen; never nothing, as a canvas narrower than the sidebar still has to be fitted to.
    private double VisibleWidth => SelectedTagId is null ? _size.Width : Math.Max(1, _size.Width - SidebarWidth);

    /// <summary>Gets or sets where the graph sits on the screen.</summary>
    [ ObservableProperty ]
    public partial GraphViewport Viewport { get; set; } = GraphViewport.Default;

    /// <summary>Gets or sets the selected tag's ID, or <c>null</c> when none is.</summary>
    [ ObservableProperty ]
    public partial int? SelectedTagId { get; set; }

    /// <summary>Gets or sets the hovered tag's ID, or <c>null</c> when none is.</summary>
    [ ObservableProperty ]
    public partial int? HoveredTagId { get; set; }

    /// <summary>Asks to edit the selected tag; whoever can edit listens to <see cref="EditRequested" />.</summary>
    public void RequestEdit() => EditRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Asks to delete the selected tag; whoever can delete listens to <see cref="DeleteRequested" />.</summary>
    public void RequestDelete() => DeleteRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Asks for the canvas to take the keyboard focus; its view listens to <see cref="CanvasFocusRequested" />.</summary>
    public void RequestCanvasFocus() => CanvasFocusRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Opens a document: nothing is selected or hovered, and the graph is laid out and fitted. A graph with no tags has nothing to fit, so the view goes back to its start.</summary>
    /// <param name="document">The document.</param>
    /// <returns>A task that ends when the layout is applied, dropped or not needed.</returns>
    public Task OpenAsync(GraphDocument document)
    {
        SelectedTagId = null;
        HoveredTagId = null;

        if (document.Graph.Tags.Count == 0)
        {
            Viewport = GraphViewport.Default;
        }

        return _coordinator.OpenAsync(document.Graph, document.Layout);
    }

    /// <summary>Shows nothing: no selection, no hover, and the view back at its start.</summary>
    public void Close()
    {
        SelectedTagId = null;
        HoveredTagId = null;
        Viewport = GraphViewport.Default;

        _coordinator.Close();
    }

    /// <summary>Shows an edited graph, keeping the view. A selected or hovered tag that has gone from the graph is let go.</summary>
    /// <param name="graph">The graph after the edit.</param>
    /// <returns>A task that ends when the layout is applied, dropped or not needed.</returns>
    public Task EditAsync(TagGraph graph)
    {
        if (SelectedTagId is { } selected && !graph.ById.ContainsKey(selected))
        {
            SelectedTagId = null;
        }

        if (HoveredTagId is { } hovered && !graph.ById.ContainsKey(hovered))
        {
            HoveredTagId = null;
        }

        return _coordinator.EditAsync(graph);
    }

    /// <summary>Changes the layout, or runs the current one again; the result is fitted.</summary>
    /// <param name="kind">The layout to use.</param>
    /// <returns>A task that ends when the layout is applied, dropped or not needed.</returns>
    public Task SwitchToAsync(LayoutKind kind) => _coordinator.SwitchToAsync(kind);

    /// <summary>Brings every placed tag of the graph into view, clear of the sidebar while it is open.</summary>
    public void Fit()
    {
        if (Scene is not { } scene || _size.Width < 1 || _size.Height < 1)
        {
            return;
        }

        Dictionary<int, Point2> placed = scene.Positions.Where(position => scene.Graph.ById.ContainsKey(position.Key)).ToDictionary();

        Viewport = GraphViewport.From(FitCalculator.Fit(new FitRequest(placed, scene.Sizes, VisibleWidth, _size.Height)));
    }

    /// <summary>Zooms about the centre of what the sidebar leaves of the canvas, so the graph point there stays put. Nothing changes before the canvas has a size, or at a zoom limit.</summary>
    /// <param name="factor">What to multiply the zoom by.</param>
    public void ZoomBy(double factor)
    {
        if (_size.Width < 1 || _size.Height < 1)
        {
            return;
        }

        Viewport = Viewport.ZoomedBy(factor, new Point2(VisibleWidth / 2, _size.Height / 2));
    }

    // Every way of selecting comes through here: a tag that the sidebar would cover is panned just clear of it (SDD §7.3). Nothing is panned back.
    partial void OnSelectedTagIdChanged(int? value)
    {
        if (value is not { } id
            || Scene is not { } scene
            || _size.Width < 1
            || !scene.Positions.TryGetValue(id, out Point2 centre)
            || !scene.Sizes.TryGetValue(id, out NodeSize size))
        {
            return;
        }

        double right = Viewport.ToScreen(new Point2(centre.X + size.Width / 2, centre.Y)).X;
        double limit = _size.Width - SidebarWidth - SidebarClearance;

        if (right > limit)
        {
            Viewport = Viewport.PannedBy(limit - right, 0);
        }
    }

    // Every size is passed on, and none is dropped for a layout still running: the coordinator cancels the stale ones.
    [ RelayCommand(AllowConcurrentExecutions = true) ]
    private async Task ResizeAsync(Size size)
    {
        // A minimised window reports no size; the last real one is kept for a fit.
        if (size.Width >= 1 && size.Height >= 1)
        {
            _size = size;
        }

        await _coordinator.ResizeAsync(size.Width, size.Height);
    }
}
