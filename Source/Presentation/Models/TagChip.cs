namespace Erdmier.TagStudioTagEditor.Presentation.Models;

/// <summary>A tag or a category named in the sidebar.</summary>
/// <param name="Id">The tag's ID.</param>
/// <param name="Label">The words on the chip.</param>
/// <param name="IsDisambiguating">Whether the tag is the parent that disambiguates the selected one.</param>
public sealed record TagChip(int Id, string Label, bool IsDisambiguating = false);
