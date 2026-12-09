namespace Erdmier.TagStudioTagEditor.Domain.Search;

/// <summary>Searches a graph's tags (FR-14).</summary>
public static class TagSearch
{
    /// <summary>Finds the tags matching a query. The match is a case-insensitive, culture-independent, literal substring test on the trimmed query.</summary>
    /// <param name="graph">The graph to search.</param>
    /// <param name="query">The text to look for, against each tag's name, display name, shorthand and aliases. A blank query matches nothing.</param>
    /// <param name="includeChildTags">Whether to also list the descendants of the matches.</param>
    /// <returns>The matches, and the child tags that are not matches themselves.</returns>
    public static TagSearchResult Find(TagGraph graph, string query, bool includeChildTags)
    {
        string text = query.Trim();

        if (text.Length == 0)
        {
            return new TagSearchResult(new HashSet<int>(), new HashSet<int>());
        }

        HashSet<int> matches = graph.Tags.Where(tag => IsMatch(graph, tag, text)).Select(tag => tag.Id).ToHashSet();

        if (!includeChildTags)
        {
            return new TagSearchResult(matches, new HashSet<int>());
        }

        HashSet<int> childTags = TagHierarchy.WithDescendants(graph, matches).ToHashSet();

        childTags.ExceptWith(matches);

        return new TagSearchResult(matches, childTags);
    }

    private static bool IsMatch(TagGraph graph, Tag tag, string text)
    {
        return tag.Name.Contains(text, StringComparison.OrdinalIgnoreCase)
               || graph.DisplayName(tag).Contains(text, StringComparison.OrdinalIgnoreCase)
               || tag.Shorthand.Contains(text, StringComparison.OrdinalIgnoreCase)
               || tag.Aliases.Any(alias => alias.Contains(text, StringComparison.OrdinalIgnoreCase));
    }
}
