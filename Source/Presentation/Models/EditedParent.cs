namespace Erdmier.TagStudioTagEditor.Presentation.Models;

/// <summary>A parent in the tag editor: one the tag has, or one the search offers.</summary>
/// <param name="Id">The parent's ID.</param>
/// <param name="Label">The parent's name, with its shorthand when it has one.</param>
/// <param name="IsDisambiguating">Whether the parent disambiguates the tag.</param>
public sealed record EditedParent(int Id, string Label, bool IsDisambiguating);
