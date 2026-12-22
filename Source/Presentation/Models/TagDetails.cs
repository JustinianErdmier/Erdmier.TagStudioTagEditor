namespace Erdmier.TagStudioTagEditor.Presentation.Models;

/// <summary>Everything the sidebar shows of one tag (SDD §7.5), worked out at once.</summary>
public sealed record TagDetails
{
    /// <summary>Gets the tag's ID.</summary>
    public required int Id { get; init; }

    /// <summary>Gets the tag's display name.</summary>
    public required string DisplayName { get; init; }

    /// <summary>Gets the tag's name, or <see langword="null" /> when the display name is the same.</summary>
    public required string? BaseName { get; init; }

    /// <summary>Gets the line that gives the <see cref="BaseName" />, or <see langword="null" /> when there is none.</summary>
    public string? BaseNameLine => BaseName is null ? null : string.Format(CultureInfo.CurrentCulture, Strings.BaseName, BaseName);

    /// <summary>Gets whether the tag is a category.</summary>
    public required bool IsCategory { get; init; }

    /// <summary>Gets whether the tag is one of TagStudio's built-in tags.</summary>
    public required bool IsBuiltIn { get; init; }

    /// <summary>Gets whether the tag is hidden.</summary>
    public required bool IsHidden { get; init; }

    /// <summary>Gets the shorthand; empty when the tag has none.</summary>
    public required string Shorthand { get; init; }

    /// <summary>Gets the aliases.</summary>
    public required IReadOnlyList<string> Aliases { get; init; }

    /// <summary>Gets the parents, in link order.</summary>
    public required IReadOnlyList<TagChip> Parents { get; init; }

    /// <summary>Gets the categories the tag shows under, by name.</summary>
    public required IReadOnlyList<TagChip> ShownUnder { get; init; }

    /// <summary>Gets the categories the tag has opted out of, by name.</summary>
    public required IReadOnlyList<TagChip> HiddenFrom { get; init; }

    /// <summary>Gets the children, in link order.</summary>
    public required IReadOnlyList<TagChip> Children { get; init; }

    /// <summary>Works out the details of a tag.</summary>
    /// <param name="graph">The graph.</param>
    /// <param name="tag">A tag of the graph.</param>
    /// <returns>The details.</returns>
    public static TagDetails Of(TagGraph graph, Tag tag)
    {
        string        displayName = graph.DisplayName(tag);
        TagCategories categories = graph.CategoriesOf(tag.Id);

        return new TagDetails
        {
            Id = tag.Id,
            DisplayName = displayName,
            BaseName = displayName == tag.Name ? null : tag.Name,
            IsCategory = tag.IsCategory,
            IsBuiltIn = tag.IsBuiltIn,
            IsHidden = tag.IsHidden,
            Shorthand = tag.Shorthand,
            Aliases = tag.Aliases,
            Parents = graph.ParentsOf[tag.Id].Select(id => new TagChip(id, TagText.WithShorthand(graph.ById[id]), tag.DisambiguationId == id)).ToArray(),
            ShownUnder = ByName(graph, categories.Shown)
                         .Select(category => new TagChip(category.Id,
                                                         string.Format(CultureInfo.CurrentCulture,
                                                                       category.Id == tag.Id ? Strings.CategoryChipItself : Strings.CategoryChip,
                                                                       graph.DisplayName(category))))
                         .ToArray(),
            HiddenFrom = ByName(graph, categories.OptedOut).Select(category => new TagChip(category.Id, graph.DisplayName(category))).ToArray(),
            Children = graph.ChildrenOf[tag.Id].Select(id => new TagChip(id, graph.DisplayName(graph.ById[id]))).ToArray()
        };
    }

    private static IEnumerable<Tag> ByName(TagGraph graph, IEnumerable<int> ids)
        => ids.Select(id => graph.ById[id]).OrderBy(tag => tag.Name, StringComparer.OrdinalIgnoreCase).ThenBy(tag => tag.Id);
}
