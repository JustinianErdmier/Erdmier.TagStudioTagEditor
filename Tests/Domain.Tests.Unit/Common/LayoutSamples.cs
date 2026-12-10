using System.Text.Json;

namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Common;

/// <summary>The graphs the layout tests run on: the demo graph and the 50 random ones in <c>Fixtures/layout-baseline.json</c>.</summary>
public static class LayoutSamples
{
    /// <summary>The canvas width the baseline was measured on.</summary>
    public const double CanvasWidth = 1280;

    /// <summary>The canvas height the baseline was measured on.</summary>
    public const double CanvasHeight = 700;

    private static readonly Lazy<IReadOnlyList<(TagGraph Graph, int ForceDirectedLinesThroughTags, int HierarchicalLinesThroughTags)>> Baseline = new(LoadBaseline);

    private static readonly Lazy<(TagGraph Graph, IReadOnlyDictionary<int, NodeSize> Sizes)> Large = new(BuildLarge);

    /// <summary>The numbers of the samples: 0 is the demo graph, 1 to 50 are the random graphs by seed.</summary>
    public static TheoryData<int> Numbers
    {
        get
        {
            TheoryData<int> numbers = [ 0 ];

            for (int seed = 1; seed <= Baseline.Value.Count; seed++)
            {
                numbers.Add(seed);
            }

            return numbers;
        }
    }

    /// <summary>The graph of a sample: number 0 is the demo graph, 1 to 50 are the random graphs by seed.</summary>
    public static TagGraph Graph(int number) => number == 0 ? DemoGraph.Load() : Baseline.Value[number - 1].Graph;

    /// <summary>The 50 random graphs by seed, with the lines through tags the prototype left on each on 1280 × 700.</summary>
    public static IReadOnlyList<(TagGraph Graph, int ForceDirectedLinesThroughTags, int HierarchicalLinesThroughTags)> Random() => Baseline.Value;

    /// <summary>
    /// The large graph: 500 tags of IDs 1000 up, widths 50 + 15 × <c>Next(7)</c> from <c>new Random(7)</c>, every 25th tag a category, and 1,000 distinct links, each from a tag
    /// <c>a = 1 + Next(499)</c> to the tag <c>Next(a)</c>, both counted from 0.
    /// </summary>
    public static (TagGraph Graph, IReadOnlyDictionary<int, NodeSize> Sizes) LargeGraph() => Large.Value;

    /// <summary>A fresh request for the large graph on the 1280 × 700 canvas.</summary>
    public static LayoutRequest LargeRequest(LayoutKind kind)
    {
        (TagGraph graph, IReadOnlyDictionary<int, NodeSize> sizes) = Large.Value;

        return new LayoutRequest(graph, sizes, CanvasWidth, CanvasHeight, kind);
    }

    /// <summary>A size for every tag: the fixture's width rule of 6.2 px a character plus 32, at least 50, by 30.</summary>
    public static IReadOnlyDictionary<int, NodeSize> Sizes(TagGraph graph) =>
        graph.Tags.ToDictionary(tag => tag.Id, tag => new NodeSize(Math.Max(50, graph.DisplayName(tag).Length * 6.2 + 32), 30));

    /// <summary>A fresh request for the graph on the 1280 × 700 canvas.</summary>
    public static LayoutRequest Request(TagGraph graph, LayoutKind kind) => new(graph, Sizes(graph), CanvasWidth, CanvasHeight, kind);

    /// <summary>
    /// The Force-Directed request that follows an edit: the graph after it, started from the fresh result for the graph before, with the tags the edit affects free to move.
    /// </summary>
    public static LayoutRequest WarmRequest(TagGraph before, TagGraph after)
    {
        LayoutResult fresh = ForceDirectedLayout.Run(Request(before, LayoutKind.ForceDirected), CancellationToken.None);
        IReadOnlySet<int> affected = LayoutChanges.Affected(before, Sizes(before), after, Sizes(after));

        return Request(after, LayoutKind.ForceDirected) with { Previous = fresh.Positions, Affected = affected };
    }

    private static (TagGraph, IReadOnlyDictionary<int, NodeSize>) BuildLarge()
    {
        const int tagCount = 500;
        const int linkCount = 1000;
        const int firstId = 1000;

        Random random = new(7);
        Tag[] tags = new Tag[tagCount];
        Dictionary<int, NodeSize> sizes = [];

        for (int index = 0; index < tagCount; index++)
        {
            tags[index] = Graphs.Tag(firstId + index, category: index % 25 == 0);
            sizes[firstId + index] = new NodeSize(50 + 15 * random.Next(7), 30);
        }

        HashSet<TagLink> seen = [];
        List<TagLink> links = [];

        while (links.Count < linkCount)
        {
            int child = 1 + random.Next(499);
            int parent = random.Next(child);
            TagLink link = new(firstId + child, firstId + parent);

            if (seen.Add(link))
            {
                links.Add(link);
            }
        }

        return (TagGraph.From(tags, links), sizes);
    }

    private static IReadOnlyList<(TagGraph, int, int)> LoadBaseline()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "layout-baseline.json");

        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));

        return document.RootElement.GetProperty("graphs").EnumerateArray().Select(element =>
        {
            Tag[] tags = element.GetProperty("tags").EnumerateArray().Select(tag => new Tag
            {
                Id = tag.GetProperty("id").GetInt32(),
                Name = tag.GetProperty("name").GetString()!,
                IsCategory = tag.GetProperty("isCategory").GetBoolean(),
                ExclusionIds = tag.GetProperty("exclusionIds").EnumerateArray().Select(id => id.GetInt32()).ToArray()
            }).ToArray();

            TagLink[] links = element.GetProperty("links").EnumerateArray()
                .Select(link => new TagLink(link.GetProperty("childId").GetInt32(), link.GetProperty("parentId").GetInt32()))
                .ToArray();

            return (TagGraph.From(tags, links),
                element.GetProperty("forceDirectedLinesThroughTags").GetInt32(),
                element.GetProperty("hierarchicalLinesThroughTags").GetInt32());
        }).ToArray();
    }
}
