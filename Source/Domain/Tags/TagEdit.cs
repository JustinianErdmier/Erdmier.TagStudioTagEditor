namespace Erdmier.TagStudioTagEditor.Domain.Tags;

/// <summary>The outcome of an edit: the new graph and the tag the edit concerned.</summary>
/// <param name="Graph">The graph after the edit.</param>
/// <param name="TagId">The ID of the tag that was created, updated or deleted.</param>
public sealed record TagEdit(TagGraph Graph, int TagId);
