namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Controls;

/// <summary>The canvas keeps its links' mesh and its labels from one frame to the next. Whatever changes, it must draw what a new canvas would.</summary>
public sealed class GraphCanvasCacheTests
{
    private static readonly GraphViewport Start = new(1, 0, 0);

    // Two rows of linked tags, 1 -> 2 and 3 -> 4, all with the same label.
    private static GraphScene Scene(string label = "Tag", double shift = 0, params TagLink[] links)
    {
        TagGraph graph = TagGraph.From(
            Enumerable.Range(1, 4).Select(id => new Tag { Id = id, Name = $"Tag {id}" }),
            links.Length > 0 ? links : [ new TagLink(1, 2), new TagLink(3, 4) ]);

        return new GraphScene(
            graph,
            graph.Tags.ToDictionary(tag => tag.Id, _ => label),
            graph.Tags.ToDictionary(tag => tag.Id, _ => SceneFactory.Size),
            new Dictionary<int, Point2> { [ 1 ] = new(80 + shift, 80), [ 2 ] = new(320, 80), [ 3 ] = new(80 + shift, 220), [ 4 ] = new(320, 220) },
            new Dictionary<TagLink, IReadOnlyList<Point2>>());
    }

    // Draws a canvas, changes it, and compares what it then draws with a canvas that began that way.
    private static Task DrawsAsNew(GraphScene scene, Action<GraphCanvas> change)
        => HeadlessSession.RunAsync(() =>
        {
            CanvasWindow  live = new(scene, Start);
            RenderedFrame before = live.Frame();

            change(live.Canvas);

            RenderedFrame after = live.Frame();
            CanvasWindow  fresh = new(live.Canvas.Scene, live.Canvas.Viewport, live.Canvas.SelectedTagId, live.Canvas.HoveredTagId);

            CanvasWindow.Differ(before, after).ShouldBeTrue();
            CanvasWindow.Differ(fresh.Frame(), after).ShouldBeFalse();

            live.Close();
            fresh.Close();
        });

    [ Fact ]
    public Task ASelectionRedrawsTheLinks() => DrawsAsNew(Scene(), canvas => canvas.SelectedTagId = 1);

    [ Fact ]
    public Task AHoverRedrawsTheLinks() => DrawsAsNew(Scene(), canvas => canvas.HoveredTagId = 1);

    [ Fact ]
    public Task AHoverUndimsALabel()
        => DrawsAsNew(Scene(), canvas =>
        {
            canvas.SelectedTagId = 1;
            canvas.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            canvas.HoveredTagId = 3;
        });

    [ Fact ]
    public Task DeselectingUndimsTheLabels()
        => DrawsAsNew(Scene(), canvas =>
        {
            canvas.SelectedTagId = 1;
            Dispatcher.UIThread.RunJobs();
            canvas.SelectedTagId = null;
            canvas.HoveredTagId = 3;
        });

    // Into the view, so that all of it was already within the area the mesh was built for.
    [ Fact ]
    public Task AZoomRedrawsTheLinks() => DrawsAsNew(Scene(), canvas => canvas.Viewport = new GraphViewport(2, -100, -100));

    [ Fact ]
    public Task ANewSceneRedrawsItsLinks()
        => DrawsAsNew(Scene(), canvas => canvas.Scene = Scene(links: [ new TagLink(1, 4) ]));

    [ Fact ]
    public Task ANewSceneRedrawsItsLabels() => DrawsAsNew(Scene(), canvas => canvas.Scene = Scene("Other"));

    // Pans within the mesh's margin, so each frame draws the mesh that the last one drew.
    [ Fact ]
    public Task TheSameMeshDrawsAgainAndAgain()
        => DrawsAsNew(Scene(), canvas =>
        {
            TopLevel top = TopLevel.GetTopLevel(canvas).ShouldNotBeNull();

            for (int pan = 1; pan <= 8; pan++)
            {
                canvas.Viewport = new GraphViewport(1, pan, 0);

                Dispatcher.UIThread.RunJobs();
                RenderedFrame.Of((Window) top);
            }
        });

    // The selected tag's link, 2 px wide and 90% opaque, against (255 - 30) of blue; and one at rest, 1.2 px and 20 of 255, against (180 - 30).
    [ Theory ]
    [ InlineData(1, 2, 0.9 * 225, 0.2) ]
    [ InlineData(null, 1.2, 20 / 255.0 * 150, 0.3) ]
    public Task ALineKeepsItsWidth(int? selected, double expected, double full, double tolerance)
        => HeadlessSession.RunAsync(() =>
        {
            CanvasWindow  window = new(Scene(), Start, selected: selected);
            RenderedFrame frame = window.Frame();

            // Down a column where the link runs almost level and clear of the grid: how many pixels' worth of the line there is.
            double width = Enumerable.Range(84, 30).Sum(y => Math.Max(0, frame[ 243, y ].B - CanvasWindow.Background.B)) / full;

            width.ShouldBe(expected, tolerance);

            window.Close();
        });

    // A line's edge fades over one pixel of the screen, not over two when the screen is at 200%.
    [ Fact ]
    public Task ALinesEdgeIsAsSharpAsTheScreen()
        => HeadlessSession.RunAsync(() =>
        {
            CanvasWindow window = new(Scene(), Start, selected: 1);

            window.Window.SetRenderScaling(2);

            RenderedFrame frame = window.Frame();
            int[]         column = [ ..Enumerable.Range(168, 60).Select(y => CanvasWindow.Blueness(frame[ 486, y ])) ];

            frame.Width.ShouldBe(CanvasWindow.Width * 2);
            column.Count(blueness => blueness > 105).ShouldBeGreaterThanOrEqualTo(3);
            column.Count(blueness => blueness is > 14 and <= 105).ShouldBeLessThanOrEqualTo(2);

            window.Close();
        });

    [ Fact ]
    public Task ALabelInAnotherFontIsDrawnInIt()
        => HeadlessSession.RunAsync(() =>
        {
            GraphScene scene = SceneFactory.Create(new Dictionary<int, Point2> { [ 1 ] = new(80, 80), [ 2 ] = new(300, 200) });

            RenderedFrame Draw(string first)
            {
                CanvasWindow  window = new(scene with { Names = new Dictionary<int, string> { [ 1 ] = first, [ 2 ] = "日本語" } });
                RenderedFrame frame = window.Frame();

                window.Close();

                return frame;
            }

            RenderedFrame alone = Draw("本");
            RenderedFrame mixed = Draw("Tag");

            for (int y = 185; y < 215; y++)
            {
                for (int x = 250; x < 350; x++)
                {
                    mixed[ x, y ].ShouldBe(alone[ x, y ]);
                }
            }
        });
}