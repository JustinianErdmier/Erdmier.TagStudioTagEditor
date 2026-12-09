namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Common;

/// <summary>Builds tags and graphs tersely for tests.</summary>
public static class Graphs
{
    /// <summary>Makes a tag whose name defaults to <c>T{id}</c>.</summary>
    public static Tag Tag(int id, string? name = null, bool category = false, int? disambiguation = null, params int[] excludes) => new()
    {
        Id = id,
        Name = name ?? $"T{id}",
        IsCategory = category,
        DisambiguationId = disambiguation,
        ExclusionIds = excludes
    };

    /// <summary>Builds a graph from the tags and the (child, parent) pairs.</summary>
    public static TagGraph Of(Tag[] tags, params (int Child, int Parent)[] links) =>
        TagGraph.From(tags, links.Select(link => new TagLink(link.Child, link.Parent)));
}
