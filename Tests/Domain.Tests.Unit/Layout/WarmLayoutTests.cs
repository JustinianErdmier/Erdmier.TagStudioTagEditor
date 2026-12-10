namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Layout;

public sealed class WarmLayoutTests
{
    private static double Distance(Point2 a, Point2 b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));

    [ Fact ]
    public void NothingMovesWhenNothingIsAffected()
    {
        TagGraph      graph = DemoGraph.Load();
        LayoutRequest fresh = LayoutSamples.Request(graph, LayoutKind.ForceDirected);
        LayoutResult  first = ForceDirectedLayout.Run(fresh, CancellationToken.None);

        LayoutResult again = ForceDirectedLayout.Run(fresh with { Previous = first.Positions, Affected = new HashSet<int>() }, CancellationToken.None);

        foreach (Tag tag in graph.Tags)
        {
            Distance(again.Positions[tag.Id], first.Positions[tag.Id]).ShouldBeLessThanOrEqualTo(1);
        }
    }

    [ Fact ]
    public void ANewTagStartsBelowItsParent()
    {
        TagGraph      before = DemoGraph.Load();
        TagGraph      after = GraphEdits.AddChild(before, 1010, "New tag");
        LayoutRequest request = LayoutSamples.WarmRequest(before, after);

        LayoutResult result = ForceDirectedLayout.Run(request, CancellationToken.None);
        int          newId = after.Tags[^1].Id;

        Distance(result.Positions[newId], result.Positions[1010]).ShouldBeLessThan(400);
    }

    [ Fact ]
    public void PositionsOfOtherGraphsAreIgnored()
    {
        TagGraph      graph = DemoGraph.Load();
        LayoutRequest fresh = LayoutSamples.Request(graph, LayoutKind.ForceDirected);
        LayoutResult  expected = ForceDirectedLayout.Run(fresh, CancellationToken.None);

        Dictionary<int, Point2> others = new() { [ 5000 ] = new Point2(10, 10), [ 5001 ] = new Point2(900, 600) };

        LayoutResult result = ForceDirectedLayout.Run(fresh with { Previous = others, Affected = new HashSet<int> { 1001 } }, CancellationToken.None);

        foreach (Tag tag in graph.Tags)
        {
            result.Positions[tag.Id].ShouldBe(expected.Positions[tag.Id]);
        }
    }

    [ Fact ]
    public void TagsAtTheSamePointSeparate()
    {
        TagGraph      graph = DemoGraph.Load();
        LayoutRequest fresh = LayoutSamples.Request(graph, LayoutKind.ForceDirected);

        Dictionary<int, Point2> together = graph.Tags.ToDictionary(tag => tag.Id, _ => new Point2(640, 350));

        LayoutRequest request = fresh with { Previous = together, Affected = graph.Tags.Select(tag => tag.Id).ToHashSet() };
        LayoutResult  result = ForceDirectedLayout.Run(request, CancellationToken.None);

        result.Positions.Values.ShouldAllBe(point => double.IsFinite(point.X) && double.IsFinite(point.Y));
        LayoutChecks.PairsTooClose(graph, request.Sizes, result.Positions).ShouldBeEmpty();
    }

    [ Fact ]
    public void CancellingThrows()
    {
        TagGraph      before = DemoGraph.Load();
        LayoutRequest request = LayoutSamples.WarmRequest(before, GraphEdits.Rename(before, 1010, "Renamed"));

        using CancellationTokenSource source = new();

        source.Cancel();

        Should.Throw<OperationCanceledException>(() => ForceDirectedLayout.Run(request, source.Token));
    }
}
