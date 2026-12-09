namespace Erdmier.TagStudioTagEditor.Application.Features.Editing.DeleteTag;

/// <summary>Deletes a tag and every reference to it.</summary>
/// <param name="Graph">The graph holding the tag.</param>
/// <param name="TagId">The ID of the tag to delete.</param>
public sealed record DeleteTagCommand(TagGraph Graph, int TagId) : ICommand<ErrorOr<TagEdit>>;
