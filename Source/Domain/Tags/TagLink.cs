namespace Erdmier.TagStudioTagEditor.Domain.Tags;

/// <summary>A child-to-parent link between two tags.</summary>
/// <param name="ChildId">The ID of the child tag.</param>
/// <param name="ParentId">The ID of the parent tag.</param>
public readonly record struct TagLink(int ChildId, int ParentId);
