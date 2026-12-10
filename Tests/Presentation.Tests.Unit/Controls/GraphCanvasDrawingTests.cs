namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Controls;

public sealed class GraphCanvasDrawingTests
{
    private static readonly Color HoverBorder = Color.Parse("#9A9AA6");

    private static GraphScene OneTag(bool category = false, bool hidden = false)
    {
        TagGraph graph = TagGraph.From([ new Tag { Id = 1, Name = "Tag 1", IsCategory = category, IsHidden = hidden } ], []);

        return new GraphScene(
            graph,
            new Dictionary<int, string> { [ 1 ] = "Tag 1" },
            new Dictionary<int, NodeSize> { [ 1 ] = SceneFactory.Size },
            new Dictionary<int, Point2> { [ 1 ] = new(200, 150) },
            new Dictionary<TagLink, IReadOnlyList<Point2>>());
    }

    // Tags 1 and 2 on a row, linked 1 -> 2; tags 3 and 4 below, linked 3 -> 4.
    private static GraphScene TwoLinks(int? disambiguating = null)
    {
        TagGraph graph = TagGraph.From(
            [
                new Tag { Id = 1, Name = "Tag 1", DisambiguationId = disambiguating },
                new Tag { Id = 2, Name = "Tag 2" },
                new Tag { Id = 3, Name = "Tag 3" },
                new Tag { Id = 4, Name = "Tag 4" }
            ],
            [ new TagLink(1, 2), new TagLink(3, 4) ]);

        return new GraphScene(
            graph,
            graph.Tags.ToDictionary(tag => tag.Id, tag => tag.Name),
            graph.Tags.ToDictionary(tag => tag.Id, _ => SceneFactory.Size),
            new Dictionary<int, Point2> { [ 1 ] = new(80, 100), [ 2 ] = new(320, 100), [ 3 ] = new(80, 250), [ 4 ] = new(320, 250) },
            new Dictionary<TagLink, IReadOnlyList<Point2>>());
    }

    private static Point2 Middle(GraphScene scene, TagLink link)
    {
        LinkPath path = LinkPath.Create(scene, link).ShouldNotBeNull();

        return path.PointAt((path.Start + path.End) / 2);
    }

    [ Fact ]
    public Task AnEmptyCanvasIsItsBackground()
        => HeadlessSession.RunAsync(() =>
        {
            CanvasWindow window = new(null);
            RenderedFrame frame = window.Frame();

            CanvasWindow.Near(frame[ 20, 20 ], CanvasWindow.Background).ShouldBeTrue();
            CanvasWindow.Near(frame[ 330, 270 ], CanvasWindow.Background).ShouldBeTrue();

            window.Close();
        });

    [ Fact ]
    public Task ATagIsFilled()
        => HeadlessSession.RunAsync(() =>
        {
            CanvasWindow window = new(OneTag());
            RenderedFrame frame = window.Frame();

            CanvasWindow.Near(frame[ 170, 150 ], CanvasWindow.TagFill).ShouldBeTrue();
            CanvasWindow.Near(frame[ 20, 20 ], CanvasWindow.Background).ShouldBeTrue();

            window.Close();
        });

    [ Fact ]
    public Task ATagIsDrawnThroughTheViewport()
        => HeadlessSession.RunAsync(() =>
        {
            TagGraph graph = TagGraph.From([ new Tag { Id = 1, Name = "Tag 1" } ], []);
            GraphScene scene = new(
                graph,
                new Dictionary<int, string> { [ 1 ] = "Tag 1" },
                new Dictionary<int, NodeSize> { [ 1 ] = SceneFactory.Size },
                new Dictionary<int, Point2> { [ 1 ] = new(0, 0) },
                new Dictionary<TagLink, IReadOnlyList<Point2>>());

            CanvasWindow window = new(scene, new GraphViewport(2, 100, 50));
            RenderedFrame frame = window.Frame();

            // The pill spans x 0 to 200 and y 20 to 80 on screen; its left end is at graph x -30.
            CanvasWindow.Near(frame[ 40, 50 ], CanvasWindow.TagFill).ShouldBeTrue();
            CanvasWindow.Near(frame[ 5, 5 ], CanvasWindow.Background).ShouldBeTrue();
            CanvasWindow.Near(frame[ 300, 250 ], CanvasWindow.Background).ShouldBeTrue();

            window.Close();
        });

    [ Fact ]
    public Task APillIsRoundAndACategoryIsSquarer()
        => HeadlessSession.RunAsync(() =>
        {
            CanvasWindow pill = new(OneTag());
            RenderedFrame pillFrame = pill.Frame();

            pill.Close();

            CanvasWindow category = new(OneTag(true));
            RenderedFrame categoryFrame = category.Frame();

            category.Close();

            // Three pixels in from the top-left corner of the box (150, 135).
            CanvasWindow.Near(pillFrame[ 153, 138 ], CanvasWindow.Background).ShouldBeTrue();
            CanvasWindow.Near(categoryFrame[ 153, 138 ], CanvasWindow.TagFill).ShouldBeTrue();
        });

    [ Fact ]
    public Task ACategoryHasItsMarker()
        => HeadlessSession.RunAsync(() =>
        {
            CanvasWindow category = new(OneTag(true));
            RenderedFrame categoryFrame = category.Frame();

            category.Close();

            CanvasWindow pill = new(OneTag());
            RenderedFrame pillFrame = pill.Frame();

            pill.Close();

            // Centred 7.5 px above the box's top edge of 135.
            categoryFrame[ 200, 127 ].R.ShouldBeGreaterThan((byte) 120);
            CanvasWindow.Near(pillFrame[ 200, 127 ], CanvasWindow.Background).ShouldBeTrue();
        });

    [ Fact ]
    public Task AHiddenTagIsDashed()
        => HeadlessSession.RunAsync(() =>
        {
            int Inked(RenderedFrame frame)
                => Enumerable.Range(170, 60).Count(x => Math.Max(frame[ x, 134 ].R, frame[ x, 135 ].R) >= 50);

            CanvasWindow hidden = new(OneTag(hidden: true));
            int hiddenInked = Inked(hidden.Frame());

            hidden.Close();

            CanvasWindow visible = new(OneTag());
            int visibleInked = Inked(visible.Frame());

            visible.Close();

            visibleInked.ShouldBe(60);
            hiddenInked.ShouldBeInRange(15, 50);
        });

    [ Fact ]
    public Task TheSelectedTagHasAWhiteBorder()
        => HeadlessSession.RunAsync(() =>
        {
            CanvasWindow window = new(OneTag(), selected: 1);
            RenderedFrame frame = window.Frame();

            CanvasWindow.Near(frame[ 200, 135 ], Colors.White).ShouldBeTrue();

            window.Close();
        });

    [ Fact ]
    public Task AHoveredTagHasTheHoverBorder()
        => HeadlessSession.RunAsync(() =>
        {
            // A category's 2 px border covers whole pixel rows 134 and 135.
            CanvasWindow window = new(OneTag(true), hovered: 1);
            RenderedFrame frame = window.Frame();

            CanvasWindow.Near(frame[ 200, 135 ], HoverBorder).ShouldBeTrue();

            window.Close();
        });

    [ Fact ]
    public Task UnrelatedTagsDim()
        => HeadlessSession.RunAsync(() =>
        {
            TagGraph graph = TagGraph.From(
                [ new Tag { Id = 1, Name = "Tag 1" }, new Tag { Id = 2, Name = "Tag 2" }, new Tag { Id = 3, Name = "Tag 3" } ],
                [ new TagLink(1, 2) ]);
            GraphScene scene = new(
                graph,
                graph.Tags.ToDictionary(tag => tag.Id, tag => tag.Name),
                graph.Tags.ToDictionary(tag => tag.Id, _ => SceneFactory.Size),
                new Dictionary<int, Point2> { [ 1 ] = new(100, 100), [ 2 ] = new(300, 100), [ 3 ] = new(200, 230) },
                new Dictionary<TagLink, IReadOnlyList<Point2>>());

            CanvasWindow window = new(scene, selected: 1);
            RenderedFrame frame = window.Frame();

            CanvasWindow.Near(frame[ 272, 100 ], CanvasWindow.TagFill).ShouldBeTrue();
            CanvasWindow.Near(frame[ 172, 230 ], CanvasWindow.Blend(CanvasWindow.TagFill, CanvasWindow.Background, 0.15)).ShouldBeTrue();

            window.Close();
        });

    [ Fact ]
    public Task ASelectedLinkIsBlueAndAnotherFades()
        => HeadlessSession.RunAsync(() =>
        {
            GraphScene scene = TwoLinks();

            CanvasWindow window = new(scene, selected: 1);
            RenderedFrame frame = window.Frame();

            Color selected = CanvasWindow.Best(frame, Middle(scene, new TagLink(1, 2)), CanvasWindow.Blueness);
            Color faded = CanvasWindow.Best(frame, Middle(scene, new TagLink(3, 4)), CanvasWindow.Brightness);

            CanvasWindow.Blueness(selected).ShouldBeGreaterThan(80);
            CanvasWindow.Near(faded, CanvasWindow.Background, 8).ShouldBeTrue();

            window.Close();
        });

    [ Fact ]
    public Task ADisambiguatingLinkIsDashed()
        => HeadlessSession.RunAsync(() =>
        {
            double InkedShare(int? disambiguating)
            {
                GraphScene scene = TwoLinks(disambiguating);
                LinkPath path = LinkPath.Create(scene, new TagLink(1, 2)).ShouldNotBeNull();

                CanvasWindow window = new(scene, selected: 1);
                RenderedFrame frame = window.Frame();

                double last = path.ArrowBase(11);
                int inked = 0;
                const int samples = 120;

                for (int i = 0; i < samples; i++)
                {
                    Point2 point = path.PointAt(path.Start + (last - path.Start) * i / samples);

                    if (CanvasWindow.Blueness(CanvasWindow.Best(frame, point, CanvasWindow.Blueness, 0)) > 40)
                    {
                        inked++;
                    }
                }

                window.Close();

                return inked / (double) samples;
            }

            InkedShare(null).ShouldBeGreaterThan(0.97);
            InkedShare(2).ShouldBeInRange(0.45, 0.85);
        });

    [ Fact ]
    public Task AFadedLinkHasNoArrowhead()
        => HeadlessSession.RunAsync(() =>
        {
            GraphScene scene = TwoLinks();
            LinkPath path = LinkPath.Create(scene, new TagLink(3, 4)).ShouldNotBeNull();
            Point2 tip = path.PointAt(path.End);
            Point2 arrowBase = path.PointAt(path.ArrowBase(11));
            double length = Math.Sqrt((tip.X - arrowBase.X) * (tip.X - arrowBase.X) + (tip.Y - arrowBase.Y) * (tip.Y - arrowBase.Y));
            Point2 along = new((tip.X - arrowBase.X) / length, (tip.Y - arrowBase.Y) / length);

            // Eight pixels back from the tip, two pixels to either side of the line: inside an arrowhead, clear of the line itself.
            int Beside(RenderedFrame frame)
                => new[] { -2, 2 }.Max(side => frame[ (int) (tip.X - along.X * 8 - along.Y * side), (int) (tip.Y - along.Y * 8 + along.X * side) ].R);

            CanvasWindow resting = new(scene);
            int restingBeside = Beside(resting.Frame());

            resting.Close();

            CanvasWindow faded = new(scene, selected: 1);
            int fadedBeside = Beside(faded.Frame());

            faded.Close();

            restingBeside.ShouldBeGreaterThan(CanvasWindow.Background.R + 5);
            fadedBeside.ShouldBeLessThanOrEqualTo(CanvasWindow.Background.R + 1);
        });

    [ Fact ]
    public Task TheArrowheadKeepsItsSize()
        => HeadlessSession.RunAsync(() =>
        {
            TagGraph graph = TagGraph.From([ new Tag { Id = 1, Name = "Tag 1" }, new Tag { Id = 2, Name = "Tag 2" } ], [ new TagLink(1, 2) ]);
            GraphScene scene = new(
                graph,
                graph.Tags.ToDictionary(tag => tag.Id, tag => tag.Name),
                graph.Tags.ToDictionary(tag => tag.Id, _ => SceneFactory.Size),
                new Dictionary<int, Point2> { [ 1 ] = new(0, 0), [ 2 ] = new(300, 0) },
                new Dictionary<TagLink, IReadOnlyList<Point2>>());

            // The head is wider than the line, so count the columns where the blue is tall.
            int Columns(GraphViewport viewport)
            {
                CanvasWindow window = new(scene, viewport, selected: 1);
                RenderedFrame frame = window.Frame();
                Point2 tip = viewport.ToScreen(LinkPath.Create(scene, new TagLink(1, 2))!.PointAt(LinkPath.Create(scene, new TagLink(1, 2))!.End));
                int columns = 0;

                for (int x = (int) tip.X - 24; x <= (int) tip.X + 1; x++)
                {
                    int tall = 0;

                    for (int y = (int) tip.Y - 20; y <= (int) tip.Y + 20; y++)
                    {
                        if (CanvasWindow.Blueness(frame[ x, y ]) > 60)
                        {
                            tall++;
                        }
                    }

                    if (tall >= 5)
                    {
                        columns++;
                    }
                }

                window.Close();

                return columns;
            }

            int small = Columns(new GraphViewport(0.5, 100, 150));
            int large = Columns(new GraphViewport(2, -250, 150));

            small.ShouldBeGreaterThan(2);
            Math.Abs(small - large).ShouldBeLessThanOrEqualTo(2);
        });

    [ Fact ]
    public Task ATagWithNoPositionIsNotDrawn()
        => HeadlessSession.RunAsync(() =>
        {
            GraphScene scene = SceneFactory.Create(new Dictionary<int, Point2> { [ 1 ] = new(100, 150) }, tagIds: [ 1, 2 ]);

            CanvasWindow window = new(scene);
            RenderedFrame frame = window.Frame();

            CanvasWindow.Near(frame[ 70, 150 ], CanvasWindow.TagFill).ShouldBeTrue();
            CanvasWindow.Near(frame[ 270, 150 ], CanvasWindow.Background).ShouldBeTrue();
            CanvasWindow.Near(frame[ 5, 5 ], CanvasWindow.Background).ShouldBeTrue();

            window.Close();
        });

    [ Fact ]
    public Task AnUnknownPositionIsIgnored()
        => HeadlessSession.RunAsync(() =>
        {
            GraphScene scene = SceneFactory.Create(new Dictionary<int, Point2> { [ 1 ] = new(100, 150), [ 99 ] = new(300, 150) }, tagIds: [ 1 ]);

            CanvasWindow window = new(scene);
            RenderedFrame frame = window.Frame();

            CanvasWindow.Near(frame[ 70, 150 ], CanvasWindow.TagFill).ShouldBeTrue();
            CanvasWindow.Near(frame[ 270, 150 ], CanvasWindow.Background).ShouldBeTrue();

            window.Close();
        });

    [ Fact ]
    public Task ASceneOfNothingDraws()
        => HeadlessSession.RunAsync(() =>
        {
            GraphScene empty = new(
                TagGraph.Empty,
                new Dictionary<int, string>(),
                new Dictionary<int, NodeSize>(),
                new Dictionary<int, Point2>(),
                new Dictionary<TagLink, IReadOnlyList<Point2>>());

            CanvasWindow window = new(empty);
            RenderedFrame frame = window.Frame();

            CanvasWindow.Near(frame[ 20, 20 ], CanvasWindow.Background).ShouldBeTrue();

            window.Canvas.Scene = null;

            CanvasWindow.Near(window.Frame()[ 20, 20 ], CanvasWindow.Background).ShouldBeTrue();

            window.Close();
        });

    [ Fact ]
    public Task ChangingAPropertyRedraws()
        => HeadlessSession.RunAsync(() =>
        {
            GraphScene scene = TwoLinks();
            GraphScene other = SceneFactory.Create(new Dictionary<int, Point2> { [ 1 ] = new(200, 150) });

            CanvasWindow window = new(scene);
            RenderedFrame before = window.Frame();

            window.Canvas.SelectedTagId = 1;

            RenderedFrame selected = window.Frame();

            CanvasWindow.Differ(before, selected).ShouldBeTrue();

            window.Canvas.HoveredTagId = 4;

            RenderedFrame hovered = window.Frame();

            CanvasWindow.Differ(selected, hovered).ShouldBeTrue();

            window.Canvas.Viewport = new GraphViewport(1.5, 20, 10);

            RenderedFrame moved = window.Frame();

            CanvasWindow.Differ(hovered, moved).ShouldBeTrue();

            window.Canvas.Scene = other;

            CanvasWindow.Differ(moved, window.Frame()).ShouldBeTrue();

            window.Close();
        });
}
