namespace Erdmier.TagStudioTagEditor.Domain.Tags;

/// <summary>An immutable tag graph: tags, child-to-parent links and the indexes over them.</summary>
public sealed class TagGraph
{
    private readonly Lazy<IReadOnlyDictionary<int, TagCategories>> _categories;

    private TagGraph(IReadOnlyList<Tag> tags, IReadOnlyList<TagLink> links)
    {
        Tags = tags;
        Links = links;
        ById = tags.ToDictionary(tag => tag.Id);
        ParentsOf = links.ToLookup(link => link.ChildId, link => link.ParentId);
        ChildrenOf = links.ToLookup(link => link.ParentId, link => link.ChildId);
        _categories = new Lazy<IReadOnlyDictionary<int, TagCategories>>(
            () => Tags.ToDictionary(tag => tag.Id, tag => TagCategoriser.GetTagCategories(tag, ById, ParentsOf)));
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
        return Build(tags.Select(tag => tag.Normalised()), links);
    }

    // Checks and builds from tags that are already normalised, so an edit can keep the instances it did not change.
    private static TagGraph Build(IEnumerable<Tag> normalisedTags, IEnumerable<TagLink> links)
    {
        Tag[]            normalised = normalisedTags.ToArray();
        HashSet<TagLink> linkSet = [];
        TagLink[]        distinct = links.Where(linkSet.Add).ToArray();

        HashSet<int> ids = [];

        foreach (Tag tag in normalised)
        {
            if (tag.Id < 0)
            {
                throw new ArgumentException($"Tag ID {tag.Id} is negative.", "tags");
            }

            if (!ids.Add(tag.Id))
            {
                throw new ArgumentException($"Tag ID {tag.Id} appears more than once.", "tags");
            }

            if (tag.Name.Length == 0)
            {
                throw new ArgumentException($"Tag {tag.Id} has a blank name.", "tags");
            }
        }

        foreach (TagLink link in distinct)
        {
            if (!ids.Contains(link.ChildId) || !ids.Contains(link.ParentId))
            {
                throw new ArgumentException($"Link {link.ChildId} to {link.ParentId} names a tag that does not exist.", "links");
            }

            if (link.ChildId == link.ParentId)
            {
                throw new ArgumentException($"Tag {link.ChildId} is linked to itself.", "links");
            }
        }

        foreach (Tag tag in normalised)
        {
            if (tag.DisambiguationId is int parentId && !linkSet.Contains(new TagLink(tag.Id, parentId)))
            {
                throw new ArgumentException($"Tag {tag.Id} is disambiguated by {parentId}, which is not one of its parents.", "tags");
            }
        }

        return new TagGraph(normalised, distinct);
    }

    /// <summary>Adds a tag. It gets <c>max(999, highest ID) + 1</c>, or the lowest unused ID from 1000 up when that would overflow.</summary>
    /// <param name="draft">The tag's values.</param>
    /// <returns>The new graph and the new tag's ID, or <c>Tag.NameRequired</c> or <c>Tag.NotFound</c> (a missing parent).</returns>
    public ErrorOr<TagEdit> Create(TagDraft draft)
    {
        int id = NextId();

        return Apply(id, draft, Links);
    }

    /// <summary>Replaces a tag's fields and its parent links. The tag keeps its place in <see cref="Tags" />; its new links go at the end of <see cref="Links" />.</summary>
    /// <param name="tagId">The ID of the tag to change.</param>
    /// <param name="draft">The tag's new values.</param>
    /// <returns>The new graph, or <c>Tag.NotFound</c> (an unknown tag or a missing parent) and <c>Tag.NameRequired</c>, checked as unknown tag, blank name, missing parent.</returns>
    public ErrorOr<TagEdit> Update(int tagId, TagDraft draft)
    {
        if (!ById.ContainsKey(tagId))
        {
            return TagErrors.NotFound(tagId);
        }

        return Apply(tagId, draft, Links.Where(link => link.ChildId != tagId));
    }

    /// <summary>Deletes a tag, its links in both directions, and every reference to it (R-5, R-6).</summary>
    /// <param name="tagId">The ID of the tag to delete.</param>
    /// <returns>The new graph, or <c>Tag.BuiltIn</c> for IDs 0 to 998, or <c>Tag.NotFound</c> (also for a negative ID). The built-in check comes first.</returns>
    public ErrorOr<TagEdit> Delete(int tagId)
    {
        if (tagId is >= 0 and <= Tag.HighestBuiltInId)
        {
            return TagErrors.BuiltIn(tagId);
        }

        if (!ById.ContainsKey(tagId))
        {
            return TagErrors.NotFound(tagId);
        }

        IEnumerable<Tag> remaining = Tags
            .Where(tag => tag.Id != tagId)
            .Select(tag => tag.DisambiguationId == tagId || tag.ExclusionIds.Contains(tagId)
                ? tag with
                {
                    DisambiguationId = tag.DisambiguationId == tagId ? null : tag.DisambiguationId,
                    ExclusionIds = tag.ExclusionIds.Where(id => id != tagId).ToArray()
                }
                : tag);

        return new TagEdit(Build(remaining, Links.Where(link => link.ChildId != tagId && link.ParentId != tagId)), tagId);
    }

    private ErrorOr<TagEdit> Apply(int id, TagDraft draft, IEnumerable<TagLink> keptLinks)
    {
        if (string.IsNullOrWhiteSpace(draft.Name))
        {
            return TagErrors.NameRequired;
        }

        HashSet<int> seen = [];
        int[]        parents = draft.ParentIds.Where(parentId => parentId != id && seen.Add(parentId)).ToArray();

        foreach (int parentId in parents)
        {
            if (!ById.ContainsKey(parentId))
            {
                return TagErrors.NotFound(parentId);
            }
        }

        Tag tag = new Tag
        {
            Id = id,
            Name = draft.Name,
            Shorthand = draft.Shorthand,
            Aliases = draft.Aliases,
            IsCategory = draft.IsCategory,
            IsHidden = draft.IsHidden,
            DisambiguationId = draft.DisambiguationId is int disambiguationId && seen.Contains(disambiguationId) ? disambiguationId : null,
            ExclusionIds = draft.ExcludesItself ? [ ..draft.ExclusionIds, id ] : draft.ExclusionIds
        }.Normalised();

        IEnumerable<Tag> allTags = ById.ContainsKey(id) ? Tags.Select(existing => existing.Id == id ? tag : existing) : Tags.Append(tag);
        IEnumerable<TagLink> allLinks = keptLinks.Concat(parents.Select(parentId => new TagLink(id, parentId)));

        return new TagEdit(Build(allTags, allLinks), id);
    }

    private int NextId()
    {
        int highest = Tags.Count == 0 ? 0 : Tags.Max(tag => tag.Id);

        if (highest < int.MaxValue)
        {
            return Math.Max(Tag.HighestBuiltInId + 1, highest) + 1;
        }

        int id = Tag.HighestBuiltInId + 2;

        while (ById.ContainsKey(id))
        {
            id++;
        }

        return id;
    }

    /// <summary>Where a tag shows in a category-grouped list (R-8). The answers for every tag are worked out together on first use and cached for this graph.</summary>
    /// <param name="tagId">The ID of a tag of this graph.</param>
    /// <returns>The tag's categories.</returns>
    /// <exception cref="KeyNotFoundException">No tag has this ID.</exception>
    public TagCategories CategoriesOf(int tagId)
    {
        return _categories.Value[tagId];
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
