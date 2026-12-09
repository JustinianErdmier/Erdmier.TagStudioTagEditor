namespace Erdmier.TagStudioTagEditor.Domain.Tags;

/// <summary>Inheritance over a graph (R-9), mirroring TagStudio's <c>TagCache.with_descendants</c> and <c>with_ancestors</c>. <c>TagCache</c> exists only on TagStudio's <c>main</c> branch.</summary>
public static class TagHierarchy
{
    /// <summary>The given tags plus every tag reached by following child links downwards.</summary>
    /// <param name="graph">The graph.</param>
    /// <param name="tagIds">The starting tag IDs.</param>
    /// <returns>The starting IDs and all their descendants.</returns>
    public static IReadOnlySet<int> WithDescendants(TagGraph graph, IEnumerable<int> tagIds)
    {
        return Reach(graph.ChildrenOf, tagIds);
    }

    /// <summary>The given tags plus every tag reached by following parent links upwards.</summary>
    /// <param name="graph">The graph.</param>
    /// <param name="tagIds">The starting tag IDs.</param>
    /// <returns>The starting IDs and all their ancestors.</returns>
    public static IReadOnlySet<int> WithAncestors(TagGraph graph, IEnumerable<int> tagIds)
    {
        return Reach(graph.ParentsOf, tagIds);
    }

    // An iterative walk with a visited set, so loops terminate (R-2) and a deep chain cannot overflow the stack.
    private static HashSet<int> Reach(ILookup<int, int> next, IEnumerable<int> tagIds)
    {
        HashSet<int> visited = [];
        Stack<int>   pending = new();

        foreach (int tagId in tagIds)
        {
            if (visited.Add(tagId))
            {
                pending.Push(tagId);
            }
        }

        while (pending.Count > 0)
        {
            foreach (int neighbour in next[pending.Pop()])
            {
                if (visited.Add(neighbour))
                {
                    pending.Push(neighbour);
                }
            }
        }

        return visited;
    }
}
