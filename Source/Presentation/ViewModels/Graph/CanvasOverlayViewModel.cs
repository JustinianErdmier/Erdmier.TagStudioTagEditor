namespace Erdmier.TagStudioTagEditor.Presentation.ViewModels.Graph;

/// <summary>The message over the canvas while nothing is open or the graph has no tags (SDD §7.1), with the buttons that start a graph. It belongs to the UI thread.</summary>
public sealed class CanvasOverlayViewModel : ViewModelBase
{
    /// <summary>Initialises the view model for the XAML designer, which never runs a command.</summary>
    public CanvasOverlayViewModel()
        : this(new DocumentService(null!, null!, new ToastHostViewModel(), new GraphViewModel(), Microsoft.Extensions.Logging.Abstractions.NullLogger<DocumentService>.Instance), new TagCommands())
    {
    }

    /// <summary>Initialises the view model.</summary>
    /// <param name="documents">The open document, whose state picks the message and whose commands the buttons run.</param>
    /// <param name="tags">The commands that change tags.</param>
    [ ActivatorUtilitiesConstructor ]
    public CanvasOverlayViewModel(DocumentService documents, TagCommands tags)
    {
        Documents = documents;
        Tags = tags;

        documents.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName is nameof(DocumentService.IsOpen) or nameof(DocumentService.Graph))
            {
                OnPropertyChanged(nameof(IsVisible));
                OnPropertyChanged(nameof(Heading));
                OnPropertyChanged(nameof(Line));
            }
        };
    }

    /// <summary>Gets the open document.</summary>
    public DocumentService Documents { get; }

    /// <summary>Gets the commands that change tags.</summary>
    public TagCommands Tags { get; }

    /// <summary>Gets whether the message shows: when nothing is open, or the graph has no tags.</summary>
    public bool IsVisible => !Documents.IsOpen || Documents.Graph.Tags.Count == 0;

    /// <summary>Gets the message's heading.</summary>
    public string Heading => Documents.IsOpen ? Strings.EmptyGraphHeading : Strings.NothingOpenHeading;

    /// <summary>Gets the message's line under the heading.</summary>
    public string Line => Documents.IsOpen ? Strings.EmptyGraphLine : Strings.NothingOpenLine;
}
