namespace Erdmier.TagStudioTagEditor.Presentation.ViewModels.Graph;

/// <summary>The context menu of the selected tag (SDD §7.4): its items run the tag commands.</summary>
public sealed class GraphContextMenuViewModel : ViewModelBase
{
    /// <summary>Initialises the view model for the XAML designer, which never runs a command.</summary>
    public GraphContextMenuViewModel() : this(new TagCommands())
    {
    }

    /// <summary>Initialises the view model.</summary>
    /// <param name="tags">The commands on tags.</param>
    [ ActivatorUtilitiesConstructor ]
    public GraphContextMenuViewModel(TagCommands tags)
        => Tags = tags;

    /// <summary>Gets the commands on tags.</summary>
    public TagCommands Tags { get; }
}
