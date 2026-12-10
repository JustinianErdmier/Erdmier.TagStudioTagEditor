namespace Erdmier.TagStudioTagEditor.Presentation.Common;

/// <summary>
/// Decides when a graph is laid out and what is on show meanwhile (SDD §4.8, §8.6). It is called on the UI thread only, and every <c>await</c> resumes there. Newer work cancels older
/// work, and the result of a run that has been superseded is dropped.
/// </summary>
/// <param name="sender">Sends the layout query.</param>
/// <param name="measurer">Measures the labels.</param>
/// <param name="timeProvider">The clock for the resize pause and the progress delay.</param>
/// <param name="logger">The logger.</param>
public sealed partial class LayoutCoordinator(ISender sender, ILabelMeasurer measurer, TimeProvider timeProvider, ILogger<LayoutCoordinator> logger) : ObservableObject
{
    private static readonly TimeSpan ResizePause = TimeSpan.FromMilliseconds(150);
    private static readonly TimeSpan ProgressDelay = TimeSpan.FromMilliseconds(300);

    private static readonly IReadOnlyDictionary<int, Point2> NoPositions = new Dictionary<int, Point2>();
    private static readonly IReadOnlyDictionary<TagLink, IReadOnlyList<Point2>> NoRoutes = new Dictionary<TagLink, IReadOnlyList<Point2>>();

    private readonly Dictionary<string, double> _widths = [];

    private TagGraph? _graph;

    // Changes whenever a document is opened or closed, so a run can tell that what it was for has gone.
    private int _document;
    private IReadOnlyDictionary<int, NodeSize> _sizes = new Dictionary<int, NodeSize>();

    // The kind of the positions on show; null when there are none, or they belong to another document.
    private LayoutKind? _shownKind;

    // What the last layout asked for depended on, finished or not; null when a graph has no tags.
    private LayoutSignature? _signature;

    // The layout still owed. It is never a run that has finished, been dropped or been replaced.
    private LayoutRun? _pending;

    // The last size the canvas reported, and the pause that waits to act on it; null when none is waiting.
    private double _width;
    private double _height;
    private CancellationTokenSource? _resizePause;

    private CancellationTokenSource? _progress;

    /// <summary>Gets the graph with its positions and routes, or <c>null</c> when nothing is open.</summary>
    [ ObservableProperty ]
    public partial GraphScene? Scene { get; private set; }

    /// <summary>Gets the layout in use.</summary>
    [ ObservableProperty ]
    public partial LayoutKind Kind { get; private set; } = LayoutKind.ForceDirected;

    /// <summary>Gets whether a layout has been awaited for 300 ms, counted from the first that is unfinished.</summary>
    [ ObservableProperty ]
    public partial bool IsArranging { get; private set; }

    /// <summary>Raised just after the <see cref="Scene" /> it applies to is set, when the view is to fit it.</summary>
    public event EventHandler? FitRequested;

    private bool HasSize => _width >= 1 && _height >= 1;

    /// <summary>Shows a graph, which blanks the canvas until its first layout, and lays it out afresh.</summary>
    /// <param name="graph">The graph.</param>
    /// <param name="kind">The layout to use, or <c>null</c> to keep the current one.</param>
    /// <returns>
    /// A task that ends when the layout is applied, dropped or not needed. It ends at once when there is no canvas size yet: the layout then belongs to the <see cref="ResizeAsync" /> that brings one.
    /// </returns>
    public Task OpenAsync(TagGraph graph, LayoutKind? kind)
    {
        CancelResizePause();
        _widths.Clear();
        _document++;

        if (kind is not null)
        {
            Kind = kind;
        }

        Measure(graph);
        _shownKind = null;
        Scene = new GraphScene(graph, Names(graph), _sizes, NoPositions, NoRoutes);

        return LayOutFresh(fit: true);
    }

    /// <summary>Shows nothing, and drops any layout still owed.</summary>
    public void Close()
    {
        CancelResizePause();
        SetPending(null);
        _widths.Clear();
        _document++;

        _graph = null;
        _signature = null;
        _shownKind = null;
        Scene = null;
    }

    /// <summary>Shows an edited graph, and lays it out again if what a layout depends on has changed.</summary>
    /// <param name="graph">The graph after the edit.</param>
    /// <returns>
    /// A task that ends when the layout is applied, dropped or not needed. It ends at once when there is no canvas size yet: the layout then belongs to the <see cref="ResizeAsync" /> that brings one.
    /// </returns>
    public Task EditAsync(TagGraph graph)
    {
        if (_graph is not { } before)
        {
            return Task.CompletedTask;
        }

        IReadOnlyDictionary<int, NodeSize> sizesBefore = _sizes;
        GraphScene shown = Scene!;

        Measure(graph);

        if (graph.Tags.Count == 0)
        {
            SetPending(null);
            _signature = null;
            _shownKind = null;
            Scene = new GraphScene(graph, Names(graph), _sizes, NoPositions, NoRoutes);

            return Task.CompletedTask;
        }

        GraphScene edited = shown with { Graph = graph, Names = Names(graph), Sizes = _sizes };

        LayoutSignature signature = LayoutSignature.Of(graph, _sizes, Kind);

        if (_signature == signature)
        {
            Scene = edited;

            return Task.CompletedTask;
        }

        _signature = signature;

        LayoutRun? pending = _pending;
        bool wasEmpty = before.Tags.Count == 0;

        // Nothing on show means no layout has been applied yet, as when the first ended in an error, so this one is the first the user sees.
        bool fit = wasEmpty || _shownKind is null || pending is { Fit: true };
        bool warm = Kind == LayoutKind.ForceDirected && _shownKind == LayoutKind.ForceDirected && (pending is null || pending.Warm);

        HashSet<int>? affected = null;

        if (warm)
        {
            affected = [ ..LayoutChanges.Affected(before, sizesBefore, graph, _sizes) ];

            if (pending?.Affected is { } owed)
            {
                // A change an earlier warm run was to settle must not be forgotten; a tag since deleted has nothing left to settle.
                affected.UnionWith(owed.Where(graph.ById.ContainsKey));
            }
        }

        // The run is owed before the scene is published, so a handler that edits again finds it and builds on it; it is sent only if the handler left it owed.
        LayoutRun run = warm ? new LayoutRun(Kind, true, fit, affected, new CancellationTokenSource()) : new LayoutRun(Kind, false, fit, null, HasSize ? new CancellationTokenSource() : null);

        SetPending(run);

        Scene = edited;

        return Send(run);
    }

    /// <summary>Changes the layout, or runs the current one again, and fits the result.</summary>
    /// <param name="kind">The layout to use.</param>
    /// <returns>
    /// A task that ends when the layout is applied, dropped or not needed. It ends at once when there is no canvas size yet: the layout then belongs to the <see cref="ResizeAsync" /> that brings one.
    /// </returns>
    public Task SwitchToAsync(LayoutKind kind)
    {
        CancelResizePause();

        Kind = kind;

        return LayOutFresh(fit: true);
    }

    /// <summary>Notes the canvas's size. The first size acts at once; later ones act once none has followed for 150 ms.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>A task that ends when the layout it led to is applied, dropped or not needed.</returns>
    public async Task ResizeAsync(double width, double height)
    {
        if (width < 1 || height < 1 || (width == _width && height == _height))
        {
            return;
        }

        bool first = !HasSize;

        _width = width;
        _height = height;

        if (_graph is null || _graph.Tags.Count == 0)
        {
            return;
        }

        if (first)
        {
            // Only an open that found no size is waiting for one.
            if (_pending is { Cancellation: null } waiting)
            {
                await Start(waiting with { Cancellation = new CancellationTokenSource() });
            }

            return;
        }

        CancelResizePause();

        CancellationTokenSource pause = new();

        _resizePause = pause;

        try
        {
            await Task.Delay(ResizePause, timeProvider, pause.Token);
        }
        catch (OperationCanceledException) when (pause.IsCancellationRequested)
        {
            return;
        }

        if (pause.IsCancellationRequested)
        {
            return;
        }

        _resizePause = null;

        if (_graph is null || _graph.Tags.Count == 0)
        {
            return;
        }

        await LayOutFresh(fit: true);
    }

    private Task LayOutFresh(bool fit)
    {
        if (_graph is null || _graph.Tags.Count == 0)
        {
            _signature = null;
            SetPending(null);

            return Task.CompletedTask;
        }

        _signature = LayoutSignature.Of(_graph, _sizes, Kind);

        return Start(new LayoutRun(Kind, false, fit, null, HasSize ? new CancellationTokenSource() : null));
    }

    // Makes the run the one owed, and sends it if there is a canvas to lay out for.
    private Task Start(LayoutRun run)
    {
        SetPending(run);

        return Send(run);
    }

    // Sends the run, built from the graph and sizes now current, unless it has been superseded or is waiting for a canvas size.
    private Task Send(LayoutRun run)
    {
        if (run.Cancellation is null || !ReferenceEquals(_pending, run))
        {
            return Task.CompletedTask;
        }

        LayoutRequest request = new(_graph!, _sizes, _width, _height, run.Kind, run.Warm ? Scene!.Positions : null, run.Warm ? run.Affected : null);

        return RunAsync(run, request);
    }

    private async Task RunAsync(LayoutRun run, LayoutRequest request)
    {
        CancellationTokenSource cancellation = run.Cancellation!;

        try
        {
            ErrorOr<LayoutResult> result = await sender.Send(new ArrangeGraphQuery(request), cancellation.Token);

            // A sender is free to ignore the token, so whether this run is still wanted is settled here.
            if (!ReferenceEquals(_pending, run))
            {
                return;
            }

            if (result.IsError)
            {
                logger.LogWarning("A layout failed: {ErrorCode}", result.FirstError.Code);

                return;
            }

            // All state is settled before anything is raised, so a handler that calls back in finds the coordinator as it will stay. This run is over, so it is let go
            // of without cancelling its own token.
            int document = _document;
            GraphScene laidOut = Scene! with { Positions = result.Value.Positions, Routes = result.Value.Routes };

            _shownKind = run.Kind;
            _pending = null;

            // The wait for the progress bar is over, but the bar stays until the scene is on show: a handler of the scene that closes, opens or edits is then the last word.
            _progress?.Cancel();
            _progress = null;

            Scene = laidOut;
            IsArranging = false;

            // A handler may have closed the document or opened another, whose positions this fit has nothing to do with.
            if (run.Fit && document == _document && Scene is not null)
            {
                FitRequested?.Invoke(this, EventArgs.Empty);
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            // Superseded or closed: not an error.
        }
        finally
        {
            if (ReferenceEquals(_pending, run))
            {
                SetPending(null);
            }

            cancellation.Dispose();
        }
    }

    // Replaces the layout owed, cancelling the old one, and keeps the progress wait running from the first run still unfinished.
    private void SetPending(LayoutRun? run)
    {
        LayoutRun? old = _pending;

        _pending = run;

        if (old is not null && !ReferenceEquals(old, run))
        {
            old.Cancellation?.Cancel();
        }

        if (run?.Cancellation is null)
        {
            StopProgress();

            return;
        }

        if (_progress is null)
        {
            CancellationTokenSource progress = new();

            _progress = progress;
            _ = WatchAsync(progress);
        }
    }

    private async Task WatchAsync(CancellationTokenSource progress)
    {
        try
        {
            await Task.Delay(ProgressDelay, timeProvider, progress.Token);
        }
        catch (OperationCanceledException) when (progress.IsCancellationRequested)
        {
            return;
        }

        if (!progress.IsCancellationRequested)
        {
            IsArranging = true;
        }
    }

    private void StopProgress()
    {
        _progress?.Cancel();
        _progress = null;
        IsArranging = false;
    }

    private void CancelResizePause()
    {
        _resizePause?.Cancel();
        _resizePause = null;
    }

    // Works out every tag's display name and size, measuring each name once until the document closes or another opens.
    private void Measure(TagGraph graph)
    {
        Dictionary<int, NodeSize> sizes = [];

        foreach (Tag tag in graph.Tags)
        {
            string name = graph.DisplayName(tag);

            if (!_widths.TryGetValue(name, out double width))
            {
                width = measurer.WidthOf(name);
                _widths[name] = width;
            }

            sizes[tag.Id] = new NodeSize(Math.Max(50, width + 32), 30);
        }

        _graph = graph;
        _sizes = sizes;
    }

    private static Dictionary<int, string> Names(TagGraph graph) => graph.Tags.ToDictionary(tag => tag.Id, graph.DisplayName);
}
