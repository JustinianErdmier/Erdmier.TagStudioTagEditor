namespace Erdmier.TagStudioTagEditor.Domain.Categories;

/// <summary>Where one tag shows in a category-grouped list (R-8).</summary>
/// <param name="Shown">The categories the tag shows under.</param>
/// <param name="OptedOut">The categories the tag would show under but has excluded; never overlaps <paramref name="Shown" />.</param>
/// <param name="Uncategorised">Whether the tag falls into the uncategorised group.</param>
public sealed record TagCategories(IReadOnlySet<int> Shown, IReadOnlySet<int> OptedOut, bool Uncategorised);
