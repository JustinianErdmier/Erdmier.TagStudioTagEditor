namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Layout;

public sealed class LayoutChecksTests
{
    private static readonly TagGraph Graph = Graphs.Of([ Graphs.Tag(1000), Graphs.Tag(1001), Graphs.Tag(1002) ], (1000, 1001));

    private static readonly IReadOnlyDictionary<int, NodeSize> Sizes = Graph.Tags.ToDictionary(tag => tag.Id, _ => new NodeSize(50, 30));

    private static LayoutResult Result(Point2 other, params Point2[] route)
    {
        Dictionary<int, Point2> positions = new()
        {
            [ 1000 ] = new Point2(0, 0),
            [ 1001 ] = new Point2(400, 0),
            [ 1002 ] = other
        };

        Dictionary<TagLink, IReadOnlyList<Point2>> routes = new();

        if (route.Length > 0)
        {
            routes[new TagLink(1000, 1001)] = route;
        }

        return new LayoutResult(positions, routes);
    }

    [ Fact ]
    public void ALinePassingThroughATagCounts()
    {
        // The curve from (0, 0) to (400, 0) bends 60 px and passes (200, 30).
        LayoutChecks.LinesThroughTags(Graph, Sizes, Result(new Point2(200, 30))).ShouldBe(1);
    }

    [ Fact ]
    public void ALinePassingClearOfATagDoesNotCount()
    {
        LayoutChecks.LinesThroughTags(Graph, Sizes, Result(new Point2(200, 300))).ShouldBe(0);
    }

    [ Fact ]
    public void ALinksOwnEndsAreNotCounted()
    {
        TagGraph twoTags = Graphs.Of([ Graphs.Tag(1000), Graphs.Tag(1001) ], (1000, 1001));
        LayoutResult result = new(
            new Dictionary<int, Point2> { [ 1000 ] = new Point2(0, 0), [ 1001 ] = new Point2(10, 0) },
            new Dictionary<TagLink, IReadOnlyList<Point2>>());

        LayoutChecks.LinesThroughTags(twoTags, Sizes, result).ShouldBe(0);
    }

    [ Fact ]
    public void ARouteThatTakesTheLinkClearMeansNoCount()
    {
        LayoutChecks.LinesThroughTags(Graph, Sizes, Result(new Point2(200, 30))).ShouldBe(1);
        LayoutChecks.LinesThroughTags(Graph, Sizes, Result(new Point2(200, 30), new Point2(200, -200))).ShouldBe(0);
    }

    [ Fact ]
    public void TwoLinksThatCrossCountOnce()
    {
        TagGraph crossed = Graphs.Of([ Graphs.Tag(1), Graphs.Tag(2), Graphs.Tag(3), Graphs.Tag(4) ], (1, 2), (3, 4));
        LayoutResult result = new(
            new Dictionary<int, Point2> { [ 1 ] = new Point2(0, 0), [ 2 ] = new Point2(100, 100), [ 3 ] = new Point2(0, 100), [ 4 ] = new Point2(100, 0) },
            new Dictionary<TagLink, IReadOnlyList<Point2>>());

        LayoutChecks.Crossings(crossed, result).ShouldBe(1);
    }

    [ Fact ]
    public void LinksThatShareAnEndDoNotCross()
    {
        TagGraph shared = Graphs.Of([ Graphs.Tag(1), Graphs.Tag(2), Graphs.Tag(3) ], (2, 1), (3, 1));
        LayoutResult result = new(
            new Dictionary<int, Point2> { [ 1 ] = new Point2(50, 0), [ 2 ] = new Point2(0, 100), [ 3 ] = new Point2(100, 100) },
            new Dictionary<TagLink, IReadOnlyList<Point2>>());

        LayoutChecks.Crossings(shared, result).ShouldBe(0);
    }
}
