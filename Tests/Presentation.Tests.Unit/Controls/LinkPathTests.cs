namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Controls;

public sealed class LinkPathTests
{
    private static readonly TagLink Link = new(1, 2);

    [ Fact ]
    public void RunsEdgeToEdge()
    {
        GraphScene scene = SceneFactory.Create(new Dictionary<int, Point2> { [ 1 ] = new(0, 0), [ 2 ] = new(300, 0) }, [ Link ]);

        LinkPath path = LinkPath.Create(scene, Link).ShouldNotBeNull();

        path.Start.ShouldBeLessThan(path.End);
        AssertOnOutline(path.PointAt(path.Start), new Point2(0, 0), 15);
        AssertOnOutline(path.PointAt(path.End), new Point2(300, 0), 15);
    }

    [ Fact ]
    public void OverlappingTagsHaveNoPath()
    {
        GraphScene scene = SceneFactory.Create(new Dictionary<int, Point2> { [ 1 ] = new(0, 0), [ 2 ] = new(20, 5) }, [ Link ]);

        LinkPath.Create(scene, Link).ShouldBeNull();
    }

    [ Fact ]
    public void TagsLessThanAPixelApartHaveNoPath()
    {
        // The route leaves both tags well behind and comes back, so only the distance between the ends can rule the link out.
        GraphScene scene = SceneFactory.Create(
            new Dictionary<int, Point2> { [ 1 ] = new(0, 0), [ 2 ] = new(0.5, 0) },
            [ Link ],
            routes: new Dictionary<TagLink, IReadOnlyList<Point2>> { [ Link ] = [ new Point2(0, 200) ] });

        LinkPath.Create(scene, Link).ShouldBeNull();
    }

    [ Fact ]
    public void AMissingSizeHasNoPath()
    {
        GraphScene scene = SceneFactory.Create(new Dictionary<int, Point2> { [ 1 ] = new(0, 0), [ 2 ] = new(300, 0) }, [ Link ]);

        scene = scene with { Sizes = scene.Sizes.Where(size => size.Key != 2).ToDictionary() };

        LinkPath.Create(scene, Link).ShouldBeNull();
    }

    [ Fact ]
    public void AMissingPositionHasNoPath()
    {
        GraphScene scene = SceneFactory.Create(new Dictionary<int, Point2> { [ 1 ] = new(0, 0) }, [ Link ], tagIds: [ 1, 2 ]);

        LinkPath.Create(scene, Link).ShouldBeNull();
    }

    [ Fact ]
    public void TheArrowBaseIsItsLengthFromTheTip()
    {
        GraphScene scene = SceneFactory.Create(new Dictionary<int, Point2> { [ 1 ] = new(0, 0), [ 2 ] = new(300, 0) }, [ Link ]);

        LinkPath path = LinkPath.Create(scene, Link).ShouldNotBeNull();
        Point2   tip = path.PointAt(path.End);
        Point2   arrowBase = path.PointAt(path.ArrowBase(11));

        Math.Sqrt(Math.Pow(arrowBase.X - tip.X, 2) + Math.Pow(arrowBase.Y - tip.Y, 2)).ShouldBe(11, 0.05);
    }

    [ Fact ]
    public void TheArrowBaseOfARoutedLinkIsItsLengthFromTheTip()
    {
        GraphScene scene = SceneFactory.Create(
            new Dictionary<int, Point2> { [ 1 ] = new(0, 0), [ 2 ] = new(300, 0) },
            [ Link ],
            routes: new Dictionary<TagLink, IReadOnlyList<Point2>> { [ Link ] = [ new Point2(150, 120) ] });

        LinkPath path = LinkPath.Create(scene, Link).ShouldNotBeNull();
        Point2   tip = path.PointAt(path.End);
        Point2   arrowBase = path.PointAt(path.ArrowBase(11));

        Math.Sqrt(Math.Pow(arrowBase.X - tip.X, 2) + Math.Pow(arrowBase.Y - tip.Y, 2)).ShouldBe(11, 0.05);
    }

    [ Fact ]
    public void TheArrowBaseReachesTheLastPartialStepDownToTheStart()
    {
        GraphScene scene = SceneFactory.Create(new Dictionary<int, Point2> { [ 1 ] = new(0, 0), [ 2 ] = new(300, 0) }, [ Link ]);

        LinkPath path = LinkPath.Create(scene, Link).ShouldNotBeNull();
        Point2   tip = path.PointAt(path.End);
        Point2   start = path.PointAt(path.Start);

        // Just under the whole visible length: the answer lies between the start and the last whole step before it.
        double length = Math.Sqrt(Math.Pow(start.X - tip.X, 2) + Math.Pow(start.Y - tip.Y, 2)) - 0.3;
        double u = path.ArrowBase(length);

        u.ShouldBeGreaterThan(path.Start);

        Point2 arrowBase = path.PointAt(u);

        Math.Sqrt(Math.Pow(arrowBase.X - tip.X, 2) + Math.Pow(arrowBase.Y - tip.Y, 2)).ShouldBe(length, 0.05);
    }

    [ Fact ]
    public void TheArrowBaseIsTheStartWhenTheLinkIsShorterThanTheArrow()
    {
        GraphScene scene = SceneFactory.Create(new Dictionary<int, Point2> { [ 1 ] = new(0, 0), [ 2 ] = new(102, 0) }, [ Link ]);

        LinkPath path = LinkPath.Create(scene, Link).ShouldNotBeNull();

        path.ArrowBase(500).ShouldBe(path.Start);
    }

    [ Fact ]
    public void ARouteIsFollowed()
    {
        Point2 waypoint = new(150, 120);

        GraphScene scene = SceneFactory.Create(
            new Dictionary<int, Point2> { [ 1 ] = new(0, 0), [ 2 ] = new(300, 0) },
            [ Link ],
            routes: new Dictionary<TagLink, IReadOnlyList<Point2>> { [ Link ] = [ waypoint ] });

        LinkPath path = LinkPath.Create(scene, Link).ShouldNotBeNull();

        double nearest = Enumerable.Range(0, 1001)
                                   .Select(i => path.Start + (path.End - path.Start) * i / 1000)
                                   .Select(u => path.PointAt(u))
                                   .Min(p => Math.Sqrt(Math.Pow(p.X - waypoint.X, 2) + Math.Pow(p.Y - waypoint.Y, 2)));

        nearest.ShouldBeLessThan(2);
    }

    [ Fact ]
    public void ACategoryEndUsesItsSquarerCorner()
    {
        Dictionary<int, Point2> positions = new() { [ 1 ] = new(0, 0), [ 2 ] = new(105, 35) };

        LinkPath pill = LinkPath.Create(SceneFactory.Create(positions, [ Link ]), Link).ShouldNotBeNull();
        LinkPath category = LinkPath.Create(SceneFactory.Create(positions, [ Link ], categories: [ 2 ]), Link).ShouldNotBeNull();

        category.End.ShouldNotBe(pill.End);
    }

    // The point sits on the outline grown by 1 px, within 0.02.
    private static void AssertOnOutline(Point2 point, Point2 centre, double corner)
    {
        TagOutline.Contains(point, centre, SceneFactory.Size, corner, 1.02).ShouldBeTrue();
        TagOutline.Contains(point, centre, SceneFactory.Size, corner, 0.98).ShouldBeFalse();
    }
}
