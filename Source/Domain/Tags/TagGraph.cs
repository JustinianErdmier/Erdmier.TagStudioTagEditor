namespace Erdmier.TagStudioTagEditor.Domain.Tags;

/// <summary>An immutable tag graph: tags, child-to-parent links and the indexes over them.</summary>
public sealed class TagGraph
{
    private TagGraph(IReadOnlyList<Tag> tags, IReadOnlyList<TagLink> links)
    {
        Tags = tags;
        Links = links;
        ById = tags.ToDictionary(tag => tag.Id);
        ParentsOf = links.ToLookup(link => link.ChildId, link => link.ParentId);
        ChildrenOf = links.ToLookup(link => link.ParentId, link => link.ChildId);
    }

    /// <summary>A graph with no tags and no links.</summary>
    public static TagGraph Empty { get; } = new([], []);

    /// <summary>The tags, in insertion order.</summary>
    public IReadOnlyList<Tag> Tags { get; }

    /// <summary>The links, in insertion order and without duplicates.</summary>
    public IReadOnlyList<TagLink> Links { get; }

    /// <summary>The tags by ID.</summary>
    public IReadOnlyDictionary<int, Tag> ById { get; }

    /// <summary>Child ID to parent IDs; empty for an unknown ID.</summary>
    public ILookup<int, int> ParentsOf { get; }

    /// <summary>Parent ID to child IDs; empty for an unknown ID.</summary>
    public ILookup<int, int> ChildrenOf { get; }

    /// <summary>Builds a graph, normalising every tag and silently dropping duplicate links.</summary>
    /// <param name="tags">The tags, in the order they should keep.</param>
    /// <param name="links">The child-to-parent links, in the order they should keep.</param>
    /// <returns>The graph. It holds its own copies of the inputs.</returns>
    /// <exception cref="ArgumentException">
    /// A tag ID is duplicated or negative, a name is blank, a link names a missing tag or links a tag to itself, or a disambiguating ID is not one of the tag's
    /// parents. Stale exclusions are legal and are not checked.
    /// </exception>
    public static TagGraph From(IEnumerable<Tag> tags, IEnumerable<TagLink> links)
    {
        Tag[]     normalised = tags.Select(tag => tag.Normalised()).ToArray();
        TagLink[] distinct   = links.Distinct().ToArray();

        HashSet<int> ids = [];

        foreach (Tag tag in normalised)
        {
            if (tag.Id < 0)
            {
                throw new ArgumentException($"Tag ID {tag.Id} is negative.", nameof(tags));
            }

            if (!ids.Add(tag.Id))
            {
                throw new ArgumentException($"Tag ID {tag.Id} appears more than once.", nameof(tags));
            }

            if (tag.Name.Length == 0)
            {
                throw new ArgumentException($"Tag {tag.Id} has a blank name.", nameof(tags));
            }
        }

        foreach (TagLink link in distinct)
        {
            if (!ids.Contains(link.ChildId) || !ids.Contains(link.ParentId))
            {
                throw new ArgumentException($"Link {link.ChildId} to {link.ParentId} names a tag that does not exist.", nameof(links));
            }

            if (link.ChildId == link.ParentId)
            {
                throw new ArgumentException($"Tag {link.ChildId} is linked to itself.", nameof(links));
            }
        }

        HashSet<TagLink> linkSet = [ ..distinct ];

        foreach (Tag tag in normalised)
        {
            if (tag.DisambiguationId is int parentId && !linkSet.Contains(new TagLink(tag.Id, parentId)))
            {
                throw new ArgumentException($"Tag {tag.Id} is disambiguated by {parentId}, which is not one of its parents.", nameof(tags));
            }
        }

        return new TagGraph(normalised, distinct);
    }

    /// <summary>The name shown for a tag: <c>Name (Shorthand or parent name)</c> with a disambiguating parent, otherwise the name.</summary>
    /// <param name="tag">A tag of this graph.</param>
    /// <returns>The display name.</returns>
    public string DisplayName(Tag tag)
    {
        if (tag.DisambiguationId is int parentId && ById.TryGetValue(parentId, out Tag? parent))
        {
            return $"{tag.Name} ({(parent.Shorthand.Length > 0 ? parent.Shorthand : parent.Name)})";
        }

        return tag.Name;
    }
}
