namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Common;

/// <summary>Makes the edits the layout tests apply to a graph, through the graph's own operations.</summary>
public static class GraphEdits
{
    /// <summary>Changes one tag through <see cref="TagGraph.Update" />, keeping everything about it that the change does not touch.</summary>
    /// <param name="graph">The graph before.</param>
    /// <param name="tagId">The tag to change.</param>
    /// <param name="change">Takes the tag's current values and returns the new ones.</param>
    /// <returns>The graph after.</returns>
    public static TagGraph Update(TagGraph graph, int tagId, Func<TagDraft, TagDraft> change)
    {
        Tag tag = graph.ById[tagId];

        TagDraft draft = new()
        {
            Name = tag.Name,
            Shorthand = tag.Shorthand,
            Aliases = tag.Aliases,
            IsCategory = tag.IsCategory,
            IsHidden = tag.IsHidden,
            DisambiguationId = tag.DisambiguationId,
            ExclusionIds = tag.ExclusionIds,
            ParentIds = graph.ParentsOf[tagId].ToArray()
        };

        return graph.Update(tagId, change(draft)).Value.Graph;
    }

    /// <summary>Renames a tag.</summary>
    public static TagGraph Rename(TagGraph graph, int tagId, string name) => Update(graph, tagId, draft => draft with { Name = name });

    /// <summary>Sets a tag's Is Category.</summary>
    public static TagGraph SetCategory(TagGraph graph, int tagId, bool isCategory) => Update(graph, tagId, draft => draft with { IsCategory = isCategory });

    /// <summary>Adds a tag under a parent.</summary>
    public static TagGraph AddChild(TagGraph graph, int parentId, string name) =>
        graph.Create(new TagDraft { Name = name, ParentIds = [ parentId ] }).Value.Graph;

    /// <summary>Deletes a tag.</summary>
    public static TagGraph Delete(TagGraph graph, int tagId) => graph.Delete(tagId).Value.Graph;
}
