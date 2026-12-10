namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>The depth of every tag for the Hierarchical layout (§8.4): the longest chain of parents above it.</summary>
internal static class TagDepths
{
    private const int Unvisited = 0;
    private const int OnPath = 1;
    private const int Done = 2;

    /// <summary>
    /// Finds every tag's depth in time linear in the tags and links. The graph is walked down its child links depth-first with an explicit stack, first from each tag with no
    /// parent and then from each tag not yet visited, both in tag order and children in <see cref="TagGraph.Links" /> order. A link that reaches a tag on the current path
    /// closes a loop and is skipped. A tag's depth is the longest chain of parents over the links left.
    /// </summary>
    /// <param name="graph">The graph.</param>
    /// <returns>
    /// The depth of every tag by ID. A tag with no parent is at 0. In a loop only the tag the walk starts from begins at 0, and a walk that starts later can push even that tag
    /// further down.
    /// </returns>
    public static IReadOnlyDictionary<int, int> Of(TagGraph graph)
    {
        IReadOnlyList<Tag>     tags = graph.Tags;
        IReadOnlyList<TagLink> links = graph.Links;
        int                    count = tags.Count;

        Dictionary<int, int> indexOf = new(count);

        for (int i = 0; i < count; i++)
        {
            indexOf[tags[i].Id] = i;
        }

        // The children of each tag, in link order.
        int[]  childStart = new int[count + 1];
        bool[] hasParent = new bool[count];

        foreach (TagLink link in links)
        {
            childStart[indexOf[link.ParentId] + 1]++;
            hasParent[indexOf[link.ChildId]] = true;
        }

        for (int i = 0; i < count; i++)
        {
            childStart[i + 1] += childStart[i];
        }

        int[] children = new int[links.Count];
        int[] filled = new int[count];

        foreach (TagLink link in links)
        {
            int parent = indexOf[link.ParentId];

            children[childStart[parent] + filled[parent]++] = indexOf[link.ChildId];
        }

        // The depth-first walk: the tags in the order they finish, and the links kept, as the links of a parent that were not skipped.
        int[]  state = new int[count];
        int[]  next = new int[count];
        int[]  finished = new int[count];
        int[]  stack = new int[count];
        int    finishedCount = 0;
        bool[] skipped = new bool[links.Count];

        for (int pass = 0; pass < 2; pass++)
        {
            for (int root = 0; root < count; root++)
            {
                if (state[root] != Unvisited || (pass == 0 && hasParent[root]))
                {
                    continue;
                }

                int top = 0;

                stack[top++] = root;
                state[root] = OnPath;
                next[root] = childStart[root];

                while (top > 0)
                {
                    int tag = stack[top - 1];

                    if (next[tag] == childStart[tag + 1])
                    {
                        state[tag] = Done;
                        finished[finishedCount++] = tag;
                        top--;

                        continue;
                    }

                    int slot = next[tag]++;
                    int child = children[slot];

                    if (state[child] == OnPath)
                    {
                        skipped[slot] = true;

                        continue;
                    }

                    if (state[child] == Unvisited)
                    {
                        state[child] = OnPath;
                        next[child] = childStart[child];
                        stack[top++] = child;
                    }
                }
            }
        }

        // What is left is acyclic, and the reverse of the finishing order puts every parent before its children.
        int[] depth = new int[count];

        for (int position = count - 1; position >= 0; position--)
        {
            int tag = finished[position];

            for (int slot = childStart[tag]; slot < childStart[tag + 1]; slot++)
            {
                if (!skipped[slot])
                {
                    depth[children[slot]] = Math.Max(depth[children[slot]], depth[tag] + 1);
                }
            }
        }

        Dictionary<int, int> depths = new(count);

        for (int i = 0; i < count; i++)
        {
            depths[tags[i].Id] = depth[i];
        }

        return depths;
    }
}
