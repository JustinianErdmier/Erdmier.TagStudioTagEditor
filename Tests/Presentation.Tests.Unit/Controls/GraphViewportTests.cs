namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Controls;

public sealed class GraphViewportTests
{
    [ Fact ]
    public void ConvertsThereAndBack()
    {
        GraphViewport viewport = new(1.7, 40, -25);
        Point2        graph = new(123.5, -67.25);

        Point2 back = viewport.ToGraph(viewport.ToScreen(graph));

        back.X.ShouldBe(graph.X, 1e-9);
        back.Y.ShouldBe(graph.Y, 1e-9);
    }

    [ Fact ]
    public void ZoomingKeepsTheAnchorStill()
    {
        GraphViewport viewport = new(1, 30, -20);
        Point2        anchor = new(200, 100);
        Point2        before = viewport.ToGraph(anchor);

        Point2 after = viewport.ZoomedBy(GraphViewport.WheelIn, anchor).ToGraph(anchor);

        after.X.ShouldBe(before.X, 1e-9);
        after.Y.ShouldBe(before.Y, 1e-9);
    }

    [ Fact ]
    public void ZoomStopsAtTheLimits()
    {
        GraphViewport viewport = new(1, 30, -20);
        Point2        anchor = new(200, 100);
        Point2        before = viewport.ToGraph(anchor);

        GraphViewport in10 = viewport.ZoomedBy(10, anchor);
        GraphViewport out0001 = viewport.ZoomedBy(0.001, anchor);

        in10.Zoom.ShouldBe(3);
        out0001.Zoom.ShouldBe(0.1);
        in10.ToGraph(anchor).X.ShouldBe(before.X, 1e-9);
        in10.ToGraph(anchor).Y.ShouldBe(before.Y, 1e-9);
        out0001.ToGraph(anchor).X.ShouldBe(before.X, 1e-9);
        out0001.ToGraph(anchor).Y.ShouldBe(before.Y, 1e-9);
    }

    [ Fact ]
    public void ZoomingAtTheLimitMovesNothing()
    {
        GraphViewport atMaximum = new(GraphViewport.MaximumZoom, 12, 34);
        GraphViewport atMinimum = new(GraphViewport.MinimumZoom, 12, 34);

        atMaximum.ZoomedBy(GraphViewport.WheelIn, new Point2(200, 100)).ShouldBe(atMaximum);
        atMinimum.ZoomedBy(GraphViewport.WheelOut, new Point2(200, 100)).ShouldBe(atMinimum);
    }

    [ Fact ]
    public void PanningMovesTheScreen()
    {
        GraphViewport viewport = new GraphViewport(2, 10, 20).PannedBy(5, -7);

        viewport.ShouldBe(new GraphViewport(2, 15, 13));
        viewport.ToScreen(new Point2(1, 1)).ShouldBe(new Point2(17, 15));
    }

    [ Fact ]
    public void DefaultAndFittedViewsAreBuiltFromTheirParts()
    {
        GraphViewport.Default.ShouldBe(new GraphViewport(1, 0, 0));
        GraphViewport.From(new FittedView(0.5, 3, 4)).ShouldBe(new GraphViewport(0.5, 3, 4));
    }
}
