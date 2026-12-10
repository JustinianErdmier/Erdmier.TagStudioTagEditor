namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Layout;

public sealed class CircularLayoutTests
{
    private static readonly Point2 Centre = new(LayoutSamples.CanvasWidth / 2, LayoutSamples.CanvasHeight / 2);

    private static LayoutResult Run(
        TagGraph graph,
        double width = LayoutSamples.CanvasWidth,
        double height = LayoutSamples.CanvasHeight,
        IReadOnlyDictionary<int, NodeSize>? sizes = null)
    {
        sizes ??= graph.Tags.ToDictionary(tag => tag.Id, _ => new NodeSize(60, 30));

        return CircularLayout.Run(new LayoutRequest(graph, sizes, width, height, LayoutKind.Circular), CancellationToken.None);
    }

    private static double AngleOf(Point2 point) => Math.Atan2(point.Y - Centre.Y, point.X - Centre.X);

    private static double DistanceFromCentre(Point2 point) => Math.Sqrt(Math.Pow(point.X - Centre.X, 2) + Math.Pow(point.Y - Centre.Y, 2));

    [ Fact ]
    public void NoTagsGiveNoPositions()
    {
        LayoutResult result = Run(TagGraph.Empty);

        result.Positions.ShouldBeEmpty();
        result.Routes.ShouldBeEmpty();
    }

    [ Fact ]
    public void OneTagSitsAtTheTop()
    {
        LayoutResult result = Run(Graphs.Of([ Graphs.Tag(1000) ]));

        result.Positions[1000].X.ShouldBe(Centre.X, 0.001);
        result.Positions[1000].Y.ShouldBe(Centre.Y - 0.38 * 700, 0.001);
    }

    [ Fact ]
    public void TagsGoRoundInTagOrder()
    {
        LayoutResult result = Run(Graphs.Of([ Graphs.Tag(1000), Graphs.Tag(1001), Graphs.Tag(1002), Graphs.Tag(1003) ]));

        // From the top, clockwise on a canvas whose y axis points down: top, right, bottom, left.
        result.Positions[1000].Y.ShouldBeLessThan(Centre.Y);
        result.Positions[1000].X.ShouldBe(Centre.X, 0.001);
        result.Positions[1001].X.ShouldBeGreaterThan(Centre.X);
        result.Positions[1001].Y.ShouldBe(Centre.Y, 0.001);
        result.Positions[1002].Y.ShouldBeGreaterThan(Centre.Y);
        result.Positions[1002].X.ShouldBe(Centre.X, 0.001);
        result.Positions[1003].X.ShouldBeLessThan(Centre.X);
        result.Positions[1003].Y.ShouldBe(Centre.Y, 0.001);
    }

    [ Fact ]
    public void TheRadiusDoesNotGrowNeedlessly()
    {
        LayoutResult result = Run(Graphs.Of([ Graphs.Tag(1000), Graphs.Tag(1001), Graphs.Tag(1002) ]));

        foreach (Point2 position in result.Positions.Values)
        {
            DistanceFromCentre(position).ShouldBe(0.38 * 700, 0.001);
        }
    }

    [ Fact ]
    public void TheRadiusGrowsUntilLinkedTagsKeepTheirGap()
    {
        // Sixteen tags fit the 0.38 × 700 radius, which leaves neighbours about 104 px apart: enough for the 24 px gap, not for 60.
        // So the same tags with one link between neighbours must end on a larger circle than without it.
        Tag[] tags = Enumerable.Range(0, 16).Select(index => Graphs.Tag(1000 + index)).ToArray();

        double unlinked = DistanceFromCentre(Run(Graphs.Of(tags)).Positions[1000]);
        double linked = DistanceFromCentre(Run(Graphs.Of(tags, (1000, 1001))).Positions[1000]);

        unlinked.ShouldBe(0.38 * 700, 0.001);
        linked.ShouldBeGreaterThan(unlinked + 1);
    }

    [ Fact ]
    public void ATagsShareOfTheCircleFollowsItsWidth()
    {
        Tag[] tags = [ Graphs.Tag(1000), Graphs.Tag(1001), Graphs.Tag(1002), Graphs.Tag(1003) ];

        Dictionary<int, NodeSize> sizes = new()
        {
            [ 1000 ] = new NodeSize(300, 30),
            [ 1001 ] = new NodeSize(50, 30),
            [ 1002 ] = new NodeSize(50, 30),
            [ 1003 ] = new NodeSize(50, 30)
        };

        LayoutResult result = Run(Graphs.Of(tags), sizes: sizes);

        double perimeter = 314 + 64 + 64 + 64;

        // The angle between neighbours' centres is half of each share: 2π × (span a + span b) ÷ 2 ÷ perimeter. Equal angles would give a quarter turn each.
        double wideToNarrow = AngleOf(result.Positions[1001]) - AngleOf(result.Positions[1000]);
        double narrowToNarrow = AngleOf(result.Positions[1002]) - AngleOf(result.Positions[1001]);

        wideToNarrow.ShouldBe(Math.PI * (314 + 64) / perimeter, 0.001);
        narrowToNarrow.ShouldBe(Math.PI * (64 + 64) / perimeter, 0.001);
    }

    [ Fact ]
    public void ASideBelowOneCountsAsOne()
    {
        LayoutResult result = Run(Graphs.Of([ Graphs.Tag(1000) ]), 0, -5);

        // A 1 × 1 canvas: the 0.38 minimum is below the 74 × 1.15 ÷ 2π that the tag's own share needs.
        result.Positions[1000].X.ShouldBe(0.5, 0.001);
        result.Positions[1000].Y.ShouldBe(0.5 - 74 * 1.15 / (2 * Math.PI), 0.001);
    }

    [ Fact ]
    public void ACancelledRunThrows()
    {
        using CancellationTokenSource source = new();

        source.Cancel();

        Should.Throw<OperationCanceledException>(() =>
            CircularLayout.Run(LayoutSamples.Request(Graphs.Of([ Graphs.Tag(1000), Graphs.Tag(1001) ]), LayoutKind.Circular), source.Token));
    }
}
