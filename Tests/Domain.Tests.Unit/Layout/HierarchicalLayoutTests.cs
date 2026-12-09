using System.Text.Json;

namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Layout;

public sealed class HierarchicalLayoutTests
{
    private const double RowGap = 130;

    private static LayoutResult Run(TagGraph graph) => HierarchicalLayout.Run(LayoutSamples.Request(graph, LayoutKind.Hierarchical), CancellationToken.None);

    private static readonly Lazy<JsonElement[]> Baseline = new(() =>
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "hierarchical-baseline.json")));

        return document.RootElement.GetProperty("graphs").EnumerateArray().Select(graph => graph.Clone()).ToArray();
    });

    public static TheoryData<int> BaselineNumbers => [ ..Enumerable.Range(0, Baseline.Value.Length) ];

    // The prototype's Hierarchical layout, run once for each graph in the fixture (see generate_layout_baseline.mjs): its positions and its waypoints, to 0.01 px.
    [ Theory ]
    [ MemberData(nameof(BaselineNumbers)) ]
    public void MatchesThePrototype(int number)
    {
        JsonElement element = Baseline.Value[number];

        Tag[] tags = element.GetProperty("tags").EnumerateArray().Select(tag => Graphs.Tag(tag.GetProperty("id").GetInt32())).ToArray();

        TagLink[] links = element.GetProperty("links").EnumerateArray()
            .Select(link => new TagLink(link.GetProperty("childId").GetInt32(), link.GetProperty("parentId").GetInt32()))
            .ToArray();

        Dictionary<int, NodeSize> sizes = element.GetProperty("tags").EnumerateArray()
            .ToDictionary(tag => tag.GetProperty("id").GetInt32(), tag => new NodeSize(tag.GetProperty("width").GetDouble(), 30));

        TagGraph graph = TagGraph.From(tags, links);

        LayoutResult result = HierarchicalLayout.Run(
            new LayoutRequest(graph, sizes, LayoutSamples.CanvasWidth, LayoutSamples.CanvasHeight, LayoutKind.Hierarchical),
            CancellationToken.None);

        JsonElement[] positions = element.GetProperty("positions").EnumerateArray().ToArray();

        result.Positions.Count.ShouldBe(positions.Length);

        foreach (JsonElement position in positions)
        {
            Point2 ours = result.Positions[position.GetProperty("id").GetInt32()];

            ours.X.ShouldBe(position.GetProperty("x").GetDouble(), 0.01);
            ours.Y.ShouldBe(position.GetProperty("y").GetDouble(), 0.01);
        }

        JsonElement[] routes = element.GetProperty("routes").EnumerateArray().ToArray();

        result.Routes.Count.ShouldBe(routes.Length);

        foreach (JsonElement route in routes)
        {
            TagLink                link = new(route.GetProperty("childId").GetInt32(), route.GetProperty("parentId").GetInt32());
            JsonElement[]          points = route.GetProperty("points").EnumerateArray().ToArray();
            IReadOnlyList<Point2>  ourPoints = result.Routes[link];

            ourPoints.Count.ShouldBe(points.Length);

            for (int i = 0; i < points.Length; i++)
            {
                ourPoints[i].X.ShouldBe(points[i].GetProperty("x").GetDouble(), 0.01);
                ourPoints[i].Y.ShouldBe(points[i].GetProperty("y").GetDouble(), 0.01);
            }
        }
    }

    [ Fact ]
    public void NoTagsGiveNoPositions()
    {
        LayoutResult result = Run(TagGraph.Empty);

        result.Positions.ShouldBeEmpty();
        result.Routes.ShouldBeEmpty();
    }

    [ Fact ]
    public void ParentsSitAboveChildren()
    {
        TagGraph     graph = DemoGraph.Load();
        LayoutResult result = Run(graph);

        foreach (TagLink link in graph.Links)
        {
            double drop = result.Positions[link.ChildId].Y - result.Positions[link.ParentId].Y;

            drop.ShouldBeGreaterThan(0);
            (drop / RowGap).ShouldBe(Math.Round(drop / RowGap), 1e-9);
        }
    }

    [ Fact ]
    public void RowsAreCentredOnTheCanvas()
    {
        LayoutResult result = Run(DemoGraph.Load());

        double top = result.Positions.Values.Min(point => point.Y);
        double bottom = result.Positions.Values.Max(point => point.Y);

        (LayoutSamples.CanvasHeight / 2 - top).ShouldBe(bottom - LayoutSamples.CanvasHeight / 2, 1e-9);
    }

    [ Fact ]
    public void LongLinksAreRouted()
    {
        // 1002 is a child of 1001 and of 1000, and 1001 is a child of 1000: the link from 1002 to 1000 skips the middle row.
        TagGraph graph = Graphs.Of([ Graphs.Tag(1000), Graphs.Tag(1001), Graphs.Tag(1002) ], (1001, 1000), (1002, 1001), (1002, 1000));

        LayoutResult result = Run(graph);

        result.Routes.Count.ShouldBe(1);

        IReadOnlyList<Point2> route = result.Routes[new TagLink(1002, 1000)];

        route.Count.ShouldBe(1);
        route[0].Y.ShouldBe(result.Positions[1001].Y, 1e-9);
    }

    [ Fact ]
    public void SeparateGroupsStayClose()
    {
        // Two unlinked families that, packed on their own, drift 394 px apart (the empty band is 394 px wide until compression closes it up).
        TagGraph graph = Graphs.Of(
            [ Graphs.Tag(1001), Graphs.Tag(1005), Graphs.Tag(1002), Graphs.Tag(1004), Graphs.Tag(1006), Graphs.Tag(1000), Graphs.Tag(1003) ],
            (1001, 1000), (1002, 1001), (1004, 1003), (1005, 1003), (1006, 1004));

        IReadOnlyDictionary<int, NodeSize> sizes = graph.Tags.ToDictionary(tag => tag.Id, _ => new NodeSize(63, 30));

        LayoutResult result = HierarchicalLayout.Run(
            new LayoutRequest(graph, sizes, LayoutSamples.CanvasWidth, LayoutSamples.CanvasHeight, LayoutKind.Hierarchical),
            CancellationToken.None);

        (double Left, double Right)[] spans = graph.Tags
            .Select(tag => (Left: result.Positions[tag.Id].X - sizes[tag.Id].Width / 2, Right: result.Positions[tag.Id].X + sizes[tag.Id].Width / 2))
            .OrderBy(span => span.Left)
            .ToArray();

        double reach = spans[0].Right;
        double widestBand = 0;

        foreach ((double left, double right) in spans.Skip(1))
        {
            widestBand = Math.Max(widestBand, left - reach);
            reach = Math.Max(reach, right);
        }

        widestBand.ShouldBeLessThanOrEqualTo(60 + 1e-6);
    }

    [ Fact ]
    public void TheSameRequestGivesTheSameResult()
    {
        TagGraph graph = DemoGraph.Load();

        LayoutResult first = Run(graph);
        LayoutResult second = Run(DemoGraph.Load());

        foreach (Tag tag in graph.Tags)
        {
            second.Positions[tag.Id].ShouldBe(first.Positions[tag.Id]);
        }

        second.Routes.Count.ShouldBe(first.Routes.Count);

        foreach ((TagLink link, IReadOnlyList<Point2> route) in first.Routes)
        {
            second.Routes[link].ShouldBe(route);
        }
    }

    [ Fact ]
    public void CancellingThrows()
    {
        using CancellationTokenSource source = new();

        source.Cancel();

        Should.Throw<OperationCanceledException>(() =>
            HierarchicalLayout.Run(LayoutSamples.Request(DemoGraph.Load(), LayoutKind.Hierarchical), source.Token));
    }
}
