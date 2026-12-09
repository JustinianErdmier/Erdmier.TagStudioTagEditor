namespace Erdmier.TagStudioTagEditor.Application.Features.Editing.CreateTag;

/// <summary>Adds a tag to a graph.</summary>
/// <param name="Graph">The graph to add the tag to.</param>
/// <param name="Draft">The new tag's values.</param>
public sealed record CreateTagCommand(TagGraph Graph, TagDraft Draft) : ICommand<ErrorOr<TagEdit>>;
