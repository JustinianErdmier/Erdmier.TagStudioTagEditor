namespace Erdmier.TagStudioTagEditor.Presentation.Models;

/// <summary>A row of the tag editor's category visibility.</summary>
/// <param name="Id">The category's ID, or <see langword="null" /> for the tag being edited, which may not have one yet.</param>
/// <param name="Label">The category's display name, or the tag's own name marked as this tag.</param>
/// <param name="IsShown">Whether the tag shows under the category.</param>
public sealed record EditedCategory(int? Id, string Label, bool IsShown);
