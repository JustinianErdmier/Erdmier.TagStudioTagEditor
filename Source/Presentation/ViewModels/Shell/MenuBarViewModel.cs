namespace Erdmier.TagStudioTagEditor.Presentation.ViewModels.Shell;

/// <summary>The menu bar (SDD §9.1): the File menu, which runs the document's commands, and the counts of tags and relationships.</summary>
public sealed class MenuBarViewModel : ViewModelBase
{
    /// <summary>Initialises the view model for the XAML designer, which never runs its commands.</summary>
    public MenuBarViewModel() : this(new DocumentService(null!, null!, new ToastHostViewModel(), new GraphViewModel(), Microsoft.Extensions.Logging.Abstractions.NullLogger<DocumentService>.Instance))
    {
    }

    /// <summary>Initialises the view model.</summary>
    /// <param name="documents">The open document, whose commands the File menu runs.</param>
    [ ActivatorUtilitiesConstructor ]
    public MenuBarViewModel(DocumentService documents)
    {
        Documents = documents;

        documents.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName == nameof(DocumentService.Graph))
            {
                OnPropertyChanged(nameof(Counts));
            }
        };
    }

    /// <summary>Gets the open document.</summary>
    public DocumentService Documents { get; }

    /// <summary>Gets the number of tags and relationships in the graph, worded for the right of the bar.</summary>
    public string Counts => string.Format(CultureInfo.CurrentCulture, Strings.Counts, Documents.Graph.Tags.Count, Documents.Graph.Links.Count);
}
