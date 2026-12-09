namespace Erdmier.TagStudioTagEditor.Application.Features.Editing.UpdateTag;

/// <summary>Replaces a tag's fields and parent links.</summary>
/// <param name="Graph">The graph holding the tag.</param>
/// <param name="TagId">The ID of the tag to change.</param>
/// <param name="Draft">The tag's new values.</param>
public sealed record UpdateTagCommand(TagGraph Graph, int TagId, TagDraft Draft) : ICommand<ErrorOr<TagEdit>>;
