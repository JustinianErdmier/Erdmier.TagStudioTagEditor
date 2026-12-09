namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Layout;

public sealed class HierarchicalLayoutTests
{
    private const double RowGap = 130;

    private static LayoutResult Run(TagGraph graph) => HierarchicalLayout.Run(LayoutSamples.Request(graph, LayoutKind.Hierarchical), CancellationToken.None);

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
        TagGraph graph = Graphs.Of(
            [ Graphs.Tag(1000), Graphs.Tag(1001), Graphs.Tag(1002), Graphs.Tag(1010), Graphs.Tag(1011), Graphs.Tag(1012) ],
            (1001, 1000), (1002, 1000), (1011, 1010), (1012, 1010));

        LayoutResult                       result = Run(graph);
        IReadOnlyDictionary<int, NodeSize> sizes = LayoutSamples.Sizes(graph);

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
