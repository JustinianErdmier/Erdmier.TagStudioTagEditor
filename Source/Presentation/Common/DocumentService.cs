namespace Erdmier.TagStudioTagEditor.Presentation.Common;

/// <summary>
/// The open document (SDD §6.4): whether a graph is open, where it is stored, and whether it has unsaved changes. It runs the File menu's commands and the edits, one at a time,
/// and puts every failed command in a toast. It belongs to the UI thread.
/// </summary>
/// <param name="sender">Sends the open, save and demo requests.</param>
/// <param name="dialogs">Asks the user the questions that need a window.</param>
/// <param name="toasts">Shows the outcome.</param>
/// <param name="view">The canvas's view model, which shows the graph.</param>
/// <param name="logger">The logger.</param>
public sealed partial class DocumentService(ISender sender, IDialogService dialogs, IToastService toasts, GraphViewModel view, ILogger<DocumentService> logger) : ObservableObject
{
    // What the open document came with and must be saved with; null when it came from nowhere or from the JSON store.
    private IPreservedData? _preserved;

    /// <summary>Gets whether a graph is open.</summary>
    [ ObservableProperty ]
    [ NotifyCanExecuteChangedFor(nameof(CloseCommand)) ]
    public partial bool IsOpen { get; private set; }

    /// <summary>Gets whether the graph has changed since it was opened, loaded or last saved.</summary>
    [ ObservableProperty ]
    public partial bool IsModified { get; private set; }

    /// <summary>
    /// Gets whether a command or an edit is running, with its prompt, file picker or editor. No command, edit or <see cref="ConfirmLeaveAsync" /> starts until it ends.
    /// </summary>
    [ ObservableProperty ]
    [ NotifyCanExecuteChangedFor(nameof(NewCommand)) ]
    [ NotifyCanExecuteChangedFor(nameof(OpenCommand)) ]
    [ NotifyCanExecuteChangedFor(nameof(SaveCommand)) ]
    [ NotifyCanExecuteChangedFor(nameof(SaveAsCommand)) ]
    [ NotifyCanExecuteChangedFor(nameof(CloseCommand)) ]
    [ NotifyCanExecuteChangedFor(nameof(LoadDemoCommand)) ]
    public partial bool IsBusy { get; private set; }

    /// <summary>Gets where the graph is stored, or <c>null</c> when it is untitled or nothing is open.</summary>
    [ ObservableProperty ]
    [ NotifyPropertyChangedFor(nameof(FileName)) ]
    public partial GraphLocation? Location { get; private set; }

    /// <summary>Gets the graph, or <see cref="TagGraph.Empty" /> when nothing is open.</summary>
    [ ObservableProperty ]
    [ NotifyCanExecuteChangedFor(nameof(SaveCommand)) ]
    [ NotifyCanExecuteChangedFor(nameof(SaveAsCommand)) ]
    public partial TagGraph Graph { get; private set; } = TagGraph.Empty;

    /// <summary>Gets the name of the file in <see cref="Location" />, or <c>null</c> when the graph is untitled.</summary>
    public string? FileName => Location is { } location ? Path.GetFileName(location.Path) : null;

    /// <summary>
    /// Runs an edit: hands it <see cref="Graph" />, shows the graph it gives back and marks it modified. With nothing open it opens an untitled graph that holds the edit. Every
    /// change to the graph comes through here. Does nothing while <see cref="IsBusy" />.
    /// </summary>
    /// <param name="edit">
    /// Given the graph, or <see cref="TagGraph.Empty" /> with nothing open, gives the graph after the edit. <c>null</c>, or the graph it was given, changes nothing. It may hold an
    /// editor open for as long as the user takes.
    /// </param>
    /// <returns>A task that ends when the layout is applied, dropped or not needed.</returns>
    public Task EditAsync(Func<TagGraph, Task<TagGraph?>> edit)
        => ExclusiveAsync(async () =>
        {
            if (await edit(Graph) is not { } graph || ReferenceEquals(graph, Graph))
            {
                return Task.CompletedTask;
            }

            Task layout = IsOpen ? view.EditAsync(graph) : view.OpenAsync(new GraphDocument(graph, null));

            Change(graph, Location, _preserved, isOpen: true, isModified: true);

            return layout;
        });

    /// <summary>Asks about unsaved changes, if there are any, as the window's close button and Exit must.</summary>
    /// <returns><c>true</c> when the app may go on, <c>false</c> when the user cancelled, a save failed or a command or an edit is running.</returns>
    public async Task<bool> ConfirmLeaveAsync()
    {
        if (IsBusy)
        {
            return false;
        }

        IsBusy = true;

        try
        {
            return await LeaveAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [ RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(CanStart)) ]
    private Task NewAsync()
        => ExclusiveAsync(async () =>
        {
            if (!await LeaveAsync())
            {
                return Task.CompletedTask;
            }

            Task layout = Replace(new GraphDocument(TagGraph.Empty, null), null);

            toasts.Show(ToastKind.Success, Strings.ToastNew);

            return layout;
        });

    [ RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(CanStart)) ]
    private Task OpenAsync()
        => ExclusiveAsync(async () =>
        {
            if (!await LeaveAsync())
            {
                return Task.CompletedTask;
            }

            if (await dialogs.PickFileToOpenAsync() is not { } picked)
            {
                return Task.CompletedTask;
            }

            string name = Path.GetFileName(picked.Path);
            ErrorOr<OpenedGraph> opened = await sender.Send(new OpenGraphCommand(picked));

            if (opened.IsError)
            {
                toasts.Show(ToastKind.Error, DocumentText.OpenFailed(opened.FirstError, name));

                return Task.CompletedTask;
            }

            Task layout = Replace(opened.Value.Document, picked);

            toasts.Show(ToastKind.Success, string.Format(CultureInfo.CurrentCulture, Strings.ToastOpened, name, Graph.Tags.Count));

            if (opened.Value.Repairs.Count > 0)
            {
                toasts.Show(ToastKind.Warning, DocumentText.Repairs(opened.Value.Repairs));
            }

            return layout;
        });

    [ RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(CanSave)) ]
    private Task SaveAsync() => ExclusiveAsync(async () =>
    {
        await SaveCoreAsync(askWhere: false);

        return Task.CompletedTask;
    });

    [ RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(CanSave)) ]
    private Task SaveAsAsync() => ExclusiveAsync(async () =>
    {
        await SaveCoreAsync(askWhere: true);

        return Task.CompletedTask;
    });

    [ RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(CanClose)) ]
    private Task CloseAsync()
        => ExclusiveAsync(async () =>
        {
            if (!await LeaveAsync())
            {
                return Task.CompletedTask;
            }

            view.Close();
            Change(TagGraph.Empty, null, null, isOpen: false, isModified: false);

            toasts.Show(ToastKind.Success, Strings.ToastClosed);

            return Task.CompletedTask;
        });

    [ RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(CanStart)) ]
    private Task LoadDemoAsync()
        => ExclusiveAsync(async () =>
        {
            if (!await LeaveAsync())
            {
                return Task.CompletedTask;
            }

            ErrorOr<GraphDocument> loaded = await sender.Send(new LoadDemoGraphQuery());

            if (loaded.IsError)
            {
                logger.LogError("Loading the demo graph failed with {ErrorCode}", loaded.FirstError.Code);
                toasts.Show(ToastKind.Error, Strings.DemoFailed);

                return Task.CompletedTask;
            }

            Task layout = Replace(loaded.Value, null);

            toasts.Show(ToastKind.Success, Strings.ToastDemo);

            return layout;
        });

    private bool CanStart() => !IsBusy;

    private bool CanSave() => !IsBusy && Graph.Tags.Count > 0;

    private bool CanClose() => !IsBusy && IsOpen;

    // Runs one command or edit to the point where the document has changed. The layout it started is awaited after the gate opens, so a slow layout never blocks the menu but its
    // exceptions still surface. The gate is taken before the first await, and given back even if the command or the edit throws.
    private async Task ExclusiveAsync(Func<Task<Task>> command)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;

        Task layout;

        try
        {
            layout = await command();
        }
        finally
        {
            IsBusy = false;
        }

        await layout;
    }

    // Asks when there are unsaved changes. Saving here is part of the command already running, so it does not take the gate again.
    private async Task<bool> LeaveAsync()
    {
        if (!IsModified)
        {
            return true;
        }

        bool canSave = Graph.Tags.Count > 0;

        return await dialogs.AskToDiscardAsync(canSave) switch
        {
            DiscardChoice.Discard => true,
            DiscardChoice.Save    => canSave && await SaveCoreAsync(askWhere: false),
            _                     => false
        };
    }

    private async Task<bool> SaveCoreAsync(bool askWhere)
    {
        GraphLocation? target = Location;

        if (askWhere || target is null)
        {
            target = await dialogs.PickFileToSaveAsync(FileName);

            if (target is null)
            {
                return false;
            }
        }

        ErrorOr<Success> saved = await sender.Send(new SaveGraphCommand(new GraphDocument(Graph, view.Kind, _preserved), target));

        if (saved.IsError)
        {
            toasts.Show(ToastKind.Error, DocumentText.SaveFailed(saved.FirstError));

            return false;
        }

        Location = target;
        IsModified = false;

        toasts.Show(ToastKind.Success, string.Format(CultureInfo.CurrentCulture, Strings.ToastSaved, FileName));

        return true;
    }

    private Task Replace(GraphDocument document, GraphLocation? location)
    {
        Task layout = view.OpenAsync(document);

        Change(document.Graph, location, document.Preserved, isOpen: true, isModified: false);

        return layout;
    }

    // Every change to the document is made here, with no await between its parts.
    private void Change(TagGraph graph, GraphLocation? location, IPreservedData? preserved, bool isOpen, bool isModified)
    {
        _preserved = preserved;

        Graph = graph;
        Location = location;
        IsModified = isModified;
        IsOpen = isOpen;
    }
}
