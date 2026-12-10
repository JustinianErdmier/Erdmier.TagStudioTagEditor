using System.Globalization;

namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>What a layout depends on (§8.6). Two signatures are equal when no new layout is needed.</summary>
public readonly record struct LayoutSignature
{
    private LayoutSignature(string value)
    {
        Value = value;
    }

    private string Value { get; }

    /// <summary>
    /// Works out the signature: the sorted tag IDs each with its width rounded half away from zero, and the sorted links; for Force-Directed only, also each tag's shown
    /// categories, as it is the one layout that groups by category.
    /// </summary>
    /// <param name="graph">The graph.</param>
    /// <param name="sizes">The size of every tag of the graph, by ID.</param>
    /// <param name="kind">The layout in use.</param>
    /// <returns>The signature.</returns>
    public static LayoutSignature Of(TagGraph graph, IReadOnlyDictionary<int, NodeSize> sizes, LayoutKind kind)
    {
        int[] ids = graph.Tags.Select(tag => tag.Id).Order().ToArray();

        List<string> parts =
        [
            string.Join(',', ids.Select(id => Number(id) + ':' + Number(Math.Round(sizes[id].Width, MidpointRounding.AwayFromZero)))),
            string.Join(',', graph.Links.OrderBy(link => link.ChildId).ThenBy(link => link.ParentId).Select(link => Number(link.ChildId) + '>' + Number(link.ParentId)))
        ];

        if (kind == LayoutKind.ForceDirected)
        {
            parts.Add(string.Join(',', ids.Select(id => Number(id) + '@' + string.Join('+', graph.CategoriesOf(id).Shown.Order().Select(category => Number(category))))));
        }

        return new LayoutSignature(string.Join('|', parts));
    }

    private static string Number(double number) => number.ToString(CultureInfo.InvariantCulture);
}
