using System.ComponentModel;

using Microsoft.Extensions.Logging.Abstractions;

namespace Erdmier.TagStudioTagEditor.Presentation.ViewModels.Sidebar;

/// <summary>The details of the selected tag (SDD §7.5). It belongs to the UI thread.</summary>
public sealed partial class SidebarViewModel : ViewModelBase
{
    private readonly DocumentService _documents;
    private readonly GraphViewModel _view;

    /// <summary>Initialises the view model for the XAML designer, which never runs a command.</summary>
    public SidebarViewModel()
        : this(new DocumentService(null!, null!, new ToastHostViewModel(), new GraphViewModel(), NullLogger<DocumentService>.Instance), new GraphViewModel(), new TagCommands())
    {
    }

    /// <summary>Initialises the view model.</summary>
    /// <param name="documents">The open document, whose graph the details come from.</param>
    /// <param name="view">The canvas's view model, which says which tag is selected.</param>
    /// <param name="tags">The commands behind the sidebar's buttons.</param>
    [ ActivatorUtilitiesConstructor ]
    public SidebarViewModel(DocumentService documents, GraphViewModel view, TagCommands tags)
    {
        _documents = documents;
        _view = view;
        Tags = tags;

        // All three live as long as the app, so nothing unsubscribes.
        documents.PropertyChanged += OnDocumentChanged;
        view.PropertyChanged += OnViewChanged;

        Refresh();
    }

    /// <summary>Gets the selected tag's details, or <see langword="null" /> when nothing is selected and the sidebar is hidden.</summary>
    [ ObservableProperty ]
    public partial TagDetails? Details { get; private set; }

    /// <summary>Gets the tag commands.</summary>
    public TagCommands Tags { get; }

    private void OnDocumentChanged(object? sender, PropertyChangedEventArgs change)
    {
        if (change.PropertyName == nameof(DocumentService.Graph))
        {
            Refresh();
        }
    }

    private void OnViewChanged(object? sender, PropertyChangedEventArgs change)
    {
        if (change.PropertyName == nameof(GraphViewModel.SelectedTagId))
        {
            Refresh();
        }
    }

    // An edit changes the selection and the document's graph one after the other, so the selected tag may not be in the graph for a moment.
    private void Refresh()
        => Details = _view.SelectedTagId is { } id && _documents.Graph.ById.TryGetValue(id, out Tag? tag) ? TagDetails.Of(_documents.Graph, tag) : null;

    // A chip's row is made afresh for the tag it selects, which would leave the keyboard nowhere.
    [ RelayCommand ]
    private void Select(int id)
    {
        _view.SelectedTagId = id;
        _view.RequestCanvasFocus();
    }
}
