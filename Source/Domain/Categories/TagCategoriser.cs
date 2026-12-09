namespace Erdmier.TagStudioTagEditor.Domain.Categories;

/// <summary>A port of TagStudio's <c>FieldContainers.get_tag_categories</c> from TagStudio 9.6.4 (R-8), quirks included.</summary>
public static class TagCategoriser
{
    // TagStudio's loop cut-off: ancestors 1,024 or more links away are never reached.
    private const int LoopCutOff = 1024;

    /// <summary>Works out the categories a tag shows under, those it has opted out of, and whether it is uncategorised.</summary>
    /// <param name="tag">The tag.</param>
    /// <param name="byId">The graph's tags by ID.</param>
    /// <param name="parentsOf">The graph's child-to-parents lookup.</param>
    /// <returns>The tag's categories.</returns>
    public static TagCategories GetTagCategories(Tag tag, IReadOnlyDictionary<int, Tag> byId, ILookup<int, int> parentsOf)
    {
        HashSet<int> excluded = tag.ExclusionIds.ToHashSet();
        HashSet<int> shown = [];
        HashSet<int> optedOut = [];
        HashSet<int> visited = [];
        bool         hasCategoryParent = false;
        int          loop = 0;
        List<int>    parentIds = parentsOf[tag.Id].ToList();

        while (parentIds.Count > 0)
        {
            if (++loop >= LoopCutOff)
            {
                break;
            }

            HashSet<int> next = [];

            foreach (int parentId in parentIds)
            {
                // TagStudio walks a loop again until the cut-off, which finds nothing new. The starting tag is not marked, as it may be its own ancestor.
                if (!visited.Add(parentId))
                {
                    continue;
                }

                if (!byId.TryGetValue(parentId, out Tag? parent))
                {
                    continue;
                }

                if (parent.IsCategory)
                {
                    if (!excluded.Contains(parent.Id))
                    {
                        shown.Add(parent.Id);
                        hasCategoryParent = true;
                    }
                    else
                    {
                        optedOut.Add(parent.Id);
                    }
                }

                foreach (int grandparentId in parentsOf[parent.Id])
                {
                    next.Add(grandparentId);
                }
            }

            parentIds = next.ToList();
        }

        bool uncategorised = false;

        if (tag.IsCategory && !excluded.Contains(tag.Id))
        {
            shown.Add(tag.Id);
        }
        else
        {
            if (tag.IsCategory)
            {
                optedOut.Add(tag.Id);
            }

            if (!hasCategoryParent)
            {
                uncategorised = true;
            }
        }

        optedOut.ExceptWith(shown);

        return new TagCategories(shown, optedOut, uncategorised);
    }
}
