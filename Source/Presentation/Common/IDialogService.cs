namespace Erdmier.TagStudioTagEditor.Presentation.Common;

/// <summary>Asks the user questions that need a window of their own: the discard prompt and the file pickers (SDD §6.2, §9.4).</summary>
public interface IDialogService
{
    /// <summary>Asks whether to discard unsaved changes.</summary>
    /// <param name="canSave">Whether the prompt's Save button can be pressed.</param>
    /// <returns>The user's answer; <see cref="DiscardChoice.Cancel" /> if the prompt was closed without one.</returns>
    Task<DiscardChoice> AskToDiscardAsync(bool canSave);

    /// <summary>Asks which graph file to open.</summary>
    /// <returns>The chosen file, or <see langword="null" /> if the user cancelled.</returns>
    Task<GraphLocation?> PickFileToOpenAsync();

    /// <summary>Asks where to save a graph.</summary>
    /// <param name="currentFileName">The name of the file the graph came from, to suggest again; <see langword="null" /> to suggest the store's default name.</param>
    /// <returns>The chosen file, or <see langword="null" /> if the user cancelled.</returns>
    Task<GraphLocation?> PickFileToSaveAsync(string? currentFileName);
}
