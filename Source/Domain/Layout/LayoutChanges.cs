namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>Which tags an edit affects, for a warm layout run (§8.6).</summary>
public static class LayoutChanges
{
    /// <summary>
    /// The tags of the graph after an edit that are new, or whose width, parents, children or shown categories changed, and their direct neighbours in the graph after.
    /// Widths compare rounded; the rest compare as sets. Categories count whatever the layout, as only warm Force-Directed runs use the result.
    /// </summary>
    /// <param name="before">The graph before the edit.</param>
    /// <param name="sizesBefore">The size of every tag before, by ID.</param>
    /// <param name="after">The graph after the edit.</param>
    /// <param name="sizesAfter">The size of every tag after, by ID.</param>
    /// <returns>
    /// IDs in the graph after only: a deleted tag is never in the set, but its former neighbours are, as their links changed. The set is for lookups, not for enumerating.
    /// </returns>
    public static IReadOnlySet<int> Affected(
        TagGraph before,
        IReadOnlyDictionary<int, NodeSize> sizesBefore,
        TagGraph after,
        IReadOnlyDictionary<int, NodeSize> sizesAfter)
    {
        HashSet<int> changed = [];

        foreach (Tag tag in after.Tags)
        {
            if (!before.ById.ContainsKey(tag.Id) || Differs(before, sizesBefore, after, sizesAfter, tag.Id))
            {
                changed.Add(tag.Id);
            }
        }

        HashSet<int> affected = new(changed);

        // A link joins a changed tag to its neighbour, whichever end the changed tag is.
        foreach (TagLink link in after.Links)
        {
            if (changed.Contains(link.ChildId))
            {
                affected.Add(link.ParentId);
            }

            if (changed.Contains(link.ParentId))
            {
                affected.Add(link.ChildId);
            }
        }

        return affected;
    }

    private static bool Differs(
        TagGraph before,
        IReadOnlyDictionary<int, NodeSize> sizesBefore,
        TagGraph after,
        IReadOnlyDictionary<int, NodeSize> sizesAfter,
        int id)
    {
        return Math.Round(sizesBefore[id].Width, MidpointRounding.AwayFromZero) != Math.Round(sizesAfter[id].Width, MidpointRounding.AwayFromZero)
            || !before.ParentsOf[id].ToHashSet().SetEquals(after.ParentsOf[id])
            || !before.ChildrenOf[id].ToHashSet().SetEquals(after.ChildrenOf[id])
            || !before.CategoriesOf(id).Shown.SetEquals(after.CategoriesOf(id).Shown);
    }
}
