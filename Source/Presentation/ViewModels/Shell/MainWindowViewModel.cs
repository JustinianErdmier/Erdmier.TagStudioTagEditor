namespace Erdmier.TagStudioTagEditor.Presentation.ViewModels.Shell;

/// <summary>The main window's state. Its regions have their own view models (SDD §9.2); this one holds them and words the title (SDD §9.1).</summary>
public sealed class MainWindowViewModel : ViewModelBase
{
    /// <summary>Initialises the view model for the XAML designer, which never runs a command.</summary>
    public MainWindowViewModel() : this(new ToastHostViewModel())
    {
    }

    private MainWindowViewModel(ToastHostViewModel toasts) : this(DesignDocument.Create(toasts), toasts)
    {
    }

    private MainWindowViewModel((DocumentService Documents, GraphViewModel View) design, ToastHostViewModel toasts) : this(design.Documents, design.View, toasts)
    {
    }

    private MainWindowViewModel(DocumentService documents, GraphViewModel graph, ToastHostViewModel toasts) : this(documents, graph, new TagCommands(documents, graph, null!, null!, toasts), toasts)
    {
    }

    private MainWindowViewModel(DocumentService documents, GraphViewModel graph, TagCommands tags, ToastHostViewModel toasts)
        : this(documents, graph, new MenuBarViewModel(documents), new ToolbarViewModel(graph, tags), new CanvasOverlayViewModel(documents, tags), new SidebarViewModel(documents, graph, tags), new GraphContextMenuViewModel(tags), toasts)
    {
    }

    /// <summary>Initialises the view model.</summary>
    /// <param name="documents">The open document, which the title follows and the window's closing asks.</param>
    /// <param name="graph">The graph canvas's view model.</param>
    /// <param name="menuBar">The menu bar's view model.</param>
    /// <param name="toolbar">The toolbar's view model.</param>
    /// <param name="overlay">The start message's view model.</param>
    /// <param name="sidebar">The details sidebar's view model.</param>
    /// <param name="contextMenu">The canvas's context menu's view model.</param>
    /// <param name="toasts">The toast stack's view model.</param>
    [ ActivatorUtilitiesConstructor ]
    public MainWindowViewModel(DocumentService documents, GraphViewModel graph, MenuBarViewModel menuBar, ToolbarViewModel toolbar, CanvasOverlayViewModel overlay, SidebarViewModel sidebar, GraphContextMenuViewModel contextMenu, ToastHostViewModel toasts)
    {
        Documents = documents;
        Graph = graph;
        MenuBar = menuBar;
        Toolbar = toolbar;
        Overlay = overlay;
        Sidebar = sidebar;
        ContextMenu = contextMenu;
        Toasts = toasts;

        documents.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName is nameof(DocumentService.IsOpen) or nameof(DocumentService.FileName) or nameof(DocumentService.IsModified))
            {
                OnPropertyChanged(nameof(Title));
            }
        };
    }

    /// <summary>Gets the open document.</summary>
    public DocumentService Documents { get; }

    /// <summary>Gets the graph canvas's view model.</summary>
    public GraphViewModel Graph { get; }

    /// <summary>Gets the menu bar's view model.</summary>
    public MenuBarViewModel MenuBar { get; }

    /// <summary>Gets the toolbar's view model.</summary>
    public ToolbarViewModel Toolbar { get; }

    /// <summary>Gets the start message's view model.</summary>
    public CanvasOverlayViewModel Overlay { get; }

    /// <summary>Gets the details sidebar's view model.</summary>
    public SidebarViewModel Sidebar { get; }

    /// <summary>Gets the canvas's context menu's view model.</summary>
    public GraphContextMenuViewModel ContextMenu { get; }

    /// <summary>Gets the toast stack's view model.</summary>
    public ToastHostViewModel Toasts { get; }

    /// <summary>Gets the window title: the app's name, then the file's name or "Untitled" once a graph is open, then a bullet while there are unsaved changes.</summary>
    public string Title
    {
        get
        {
            if (!Documents.IsOpen)
            {
                return Strings.AppTitle;
            }

            string title = string.Format(CultureInfo.CurrentCulture, Strings.TitleWithFile, Strings.AppTitle, Documents.FileName ?? Strings.Untitled);

            return Documents.IsModified ? string.Format(CultureInfo.CurrentCulture, Strings.TitleModified, title) : title;
        }
    }
}
