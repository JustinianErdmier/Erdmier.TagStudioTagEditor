namespace Erdmier.TagStudioTagEditor.Presentation.Common;

/// <summary>Asks the user questions that need a window of their own: the prompts, the tag editor and the file pickers (SDD §6.2, §7.6, §9.4).</summary>
public interface IDialogService
{
    /// <summary>Asks whether to discard unsaved changes.</summary>
    /// <param name="canSave">Whether the prompt's Save button can be pressed.</param>
    /// <returns>The user's answer; <see cref="DiscardChoice.Cancel" /> if the prompt was closed without one.</returns>
    Task<DiscardChoice> AskToDiscardAsync(bool canSave);

    /// <summary>Shows the tag editor for a tag of a graph, or for a new one.</summary>
    /// <param name="graph">The graph.</param>
    /// <param name="tagId">The ID of the tag to edit, or <see langword="null" /> for a new tag.</param>
    /// <param name="parentId">The parent a new tag starts with, or <see langword="null" /> for none.</param>
    /// <returns>The saved values, or <see langword="null" /> if the editor was cancelled.</returns>
    Task<TagDraft?> EditTagAsync(TagGraph graph, int? tagId, int? parentId = null);

    /// <summary>Asks whether to delete a tag.</summary>
    /// <param name="displayName">The tag's display name.</param>
    /// <returns><see langword="true" /> only if the user pressed Delete.</returns>
    Task<bool> ConfirmDeleteAsync(string displayName);

    /// <summary>Asks which graph file to open.</summary>
    /// <returns>The chosen file, or <see langword="null" /> if the user cancelled.</returns>
    Task<GraphLocation?> PickFileToOpenAsync();

    /// <summary>Asks where to save a graph.</summary>
    /// <param name="currentFileName">The name of the file the graph came from, to suggest again; <see langword="null" /> to suggest the store's default name.</param>
    /// <returns>The chosen file, or <see langword="null" /> if the user cancelled.</returns>
    Task<GraphLocation?> PickFileToSaveAsync(string? currentFileName);
}
