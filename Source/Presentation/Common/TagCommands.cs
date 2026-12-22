using System.ComponentModel;


namespace Erdmier.TagStudioTagEditor.Presentation.Common;

/// <summary>
/// The commands that create, edit and delete tags (SDD §7.6). Each is one edit of the <see cref="DocumentService" />, its dialogue included, so none starts while another
/// command or edit runs. It belongs to the UI thread.
/// </summary>
public sealed partial class TagCommands : ObservableObject
{
    private readonly DocumentService _documents;
    private readonly GraphViewModel _view;
    private readonly IDialogService _dialogs;
    private readonly ISender _sender;
    private readonly IToastService _toasts;

    /// <summary>Initialises the commands for the XAML designer, which never runs one.</summary>
    public TagCommands() : this(DesignDocument.Create())
    {
    }

    private TagCommands((DocumentService Documents, GraphViewModel View) design) : this(design.Documents, design.View, null!, null!, new ToastHostViewModel())
    {
    }

    /// <summary>Initialises the commands.</summary>
    /// <param name="documents">The open document, which runs each edit.</param>
    /// <param name="view">The canvas's view model, which says which tag is selected.</param>
    /// <param name="dialogs">Shows the tag editor and the delete prompt.</param>
    /// <param name="sender">Sends the editing requests.</param>
    /// <param name="toasts">Shows the outcome.</param>
    public TagCommands(DocumentService documents, GraphViewModel view, IDialogService dialogs, ISender sender, IToastService toasts)
    {
        _documents = documents;
        _view = view;
        _dialogs = dialogs;
        _sender = sender;
        _toasts = toasts;

        // All three live as long as the app, so nothing unsubscribes.
        documents.PropertyChanged += OnDocumentChanged;
        view.PropertyChanged += OnViewChanged;
        view.EditRequested += (_, _) => Run(EditTagCommand);
        view.DeleteRequested += (_, _) => Run(DeleteTagCommand);
    }

    /// <summary>Gets whether the selected tag is built in, which is why it cannot be deleted.</summary>
    public bool IsBuiltInSelected => _view.SelectedTagId is <= Tag.HighestBuiltInId;

    // What the canvas asks for is run as a button would run it: only if the command can.
    private static void Run(IAsyncRelayCommand command)
    {
        if (command.CanExecute(null))
        {
            command.Execute(null);
        }
    }

    // Concurrent executions are allowed, and IsBusy guards instead, so that the layout an edit waits for does not disable the next one.
    [ RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(CanStart)) ]
    private Task NewTagAsync() => _documents.EditAsync(graph => CreateAsync(graph, parentId: null));

    [ RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(CanEdit)) ]
    private Task EditTagAsync()
        => _documents.EditAsync(async graph =>
        {
            if (Selected(graph) is not { } tag || await _dialogs.EditTagAsync(graph, tag.Id) is not { } draft)
            {
                return null;
            }

            return Outcome(await _sender.Send(new UpdateTagCommand(graph, tag.Id, draft)), ToastKind.Success, Strings.ToastUpdated, draft.Name.Trim());
        });

    [ RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(CanEdit)) ]
    private Task AddChildTagAsync()
        => _documents.EditAsync(async graph => Selected(graph) is { } parent ? await CreateAsync(graph, parent.Id) : null);

    [ RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(CanDelete)) ]
    private Task DeleteTagAsync()
        => _documents.EditAsync(async graph =>
        {
            if (Selected(graph) is not { } tag || !await _dialogs.ConfirmDeleteAsync(graph.DisplayName(tag)))
            {
                return null;
            }

            TagGraph? after = Outcome(await _sender.Send(new DeleteTagCommand(graph, tag.Id)), ToastKind.Warning, Strings.ToastDeleted, tag.Name);

            // The sidebar's button goes with the tag, which would leave the keyboard nowhere.
            if (after is not null)
            {
                _view.RequestCanvasFocus();
            }

            return after;
        });

    private async Task<TagGraph?> CreateAsync(TagGraph graph, int? parentId)
    {
        if (await _dialogs.EditTagAsync(graph, tagId: null, parentId) is not { } draft)
        {
            return null;
        }

        return Outcome(await _sender.Send(new CreateTagCommand(graph, draft)), ToastKind.Success, Strings.ToastCreated, draft.Name.Trim());
    }

    // The graph after the edit, or nothing when the slice refused it; its handler has logged why.
    private TagGraph? Outcome(ErrorOr<TagEdit> edit, ToastKind kind, string message, string name)
    {
        if (edit.IsError)
        {
            _toasts.Show(ToastKind.Error, Strings.EditFailed);

            return null;
        }

        _toasts.Show(kind, string.Format(CultureInfo.CurrentCulture, message, name));

        return edit.Value.Graph;
    }

    private Tag? Selected(TagGraph graph) => _view.SelectedTagId is { } id ? graph.ById.GetValueOrDefault(id) : null;

    private bool CanStart() => !_documents.IsBusy;

    private bool CanEdit() => CanStart() && _view.SelectedTagId is not null;

    private bool CanDelete() => CanStart() && _view.SelectedTagId is > Tag.HighestBuiltInId;

    private void OnDocumentChanged(object? sender, PropertyChangedEventArgs change)
    {
        if (change.PropertyName == nameof(DocumentService.IsBusy))
        {
            NewTagCommand.NotifyCanExecuteChanged();
            NotifySelectionCommands();
        }
    }

    private void OnViewChanged(object? sender, PropertyChangedEventArgs change)
    {
        if (change.PropertyName == nameof(GraphViewModel.SelectedTagId))
        {
            NotifySelectionCommands();
            OnPropertyChanged(nameof(IsBuiltInSelected));
        }
    }

    private void NotifySelectionCommands()
    {
        EditTagCommand.NotifyCanExecuteChanged();
        AddChildTagCommand.NotifyCanExecuteChanged();
        DeleteTagCommand.NotifyCanExecuteChanged();
    }
}
