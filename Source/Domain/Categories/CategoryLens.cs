namespace Erdmier.TagStudioTagEditor.Domain.Categories;

/// <summary>The four sets behind the category lens for one category (FR-15).</summary>
/// <remarks>The sets compare by reference, so <c>==</c> is not a content comparison.</remarks>
/// <param name="CategoryId">The category the lens is for.</param>
/// <param name="Reach">The category and all its descendants.</param>
/// <param name="Members">The tags in reach whose shown categories include the category.</param>
/// <param name="OptedOut">The tags in reach that would show under the category but exclude it.</param>
/// <param name="OnPath">The tags in reach that are members or ancestors of members.</param>
public sealed record CategoryLens(
    int               CategoryId,
    IReadOnlySet<int> Reach,
    IReadOnlySet<int> Members,
    IReadOnlySet<int> OptedOut,
    IReadOnlySet<int> OnPath)
{
    /// <summary>Works out the lens for a category.</summary>
    /// <param name="graph">The graph.</param>
    /// <param name="categoryId">The ID of the category.</param>
    /// <returns>The lens, or <c>null</c> when the tag is missing or is not a category, so the lens must close.</returns>
    public static CategoryLens? For(TagGraph graph, int categoryId)
    {
        if (!graph.ById.TryGetValue(categoryId, out Tag? category) || !category.IsCategory)
        {
            return null;
        }

        IReadOnlySet<int> reach = TagHierarchy.WithDescendants(graph, [ categoryId ]);
        HashSet<int>      members = reach.Where(id => graph.CategoriesOf(id).Shown.Contains(categoryId)).ToHashSet();
        HashSet<int>      optedOut = reach.Where(id => graph.CategoriesOf(id).OptedOut.Contains(categoryId)).ToHashSet();
        HashSet<int>      onPath = TagHierarchy.WithAncestors(graph, members).Where(reach.Contains).ToHashSet();

        return new CategoryLens(categoryId, reach, members, optedOut, onPath);
    }
}
