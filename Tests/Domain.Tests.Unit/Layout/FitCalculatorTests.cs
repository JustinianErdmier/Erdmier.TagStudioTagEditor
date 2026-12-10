namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Layout;

public sealed class FitCalculatorTests
{
    private const double Tolerance = 1e-9;

    private static FitRequest Request(IReadOnlyDictionary<int, Point2> positions, IReadOnlyDictionary<int, NodeSize> sizes, CanvasBox? legend = null) =>
        new(positions, sizes, VisibleWidth: 800, VisibleHeight: 600, legend);

    private static (IReadOnlyDictionary<int, Point2> Positions, IReadOnlyDictionary<int, NodeSize> Sizes) Demo()
    {
        TagGraph graph = DemoGraph.Load();

        return (HierarchicalLayout.Run(LayoutSamples.Request(graph, LayoutKind.Hierarchical), CancellationToken.None).Positions, LayoutSamples.Sizes(graph));
    }

    private static bool Overlaps(FittedView view, IReadOnlyDictionary<int, Point2> positions, IReadOnlyDictionary<int, NodeSize> sizes, CanvasBox legend)
    {
        const double margin = 8;

        return positions.Any(entry =>
        {
            NodeSize size = sizes[entry.Key];
            double left = (entry.Value.X - size.Width / 2) * view.Zoom + view.PanX;
            double right = (entry.Value.X + size.Width / 2) * view.Zoom + view.PanX;
            double top = (entry.Value.Y - size.Height / 2) * view.Zoom + view.PanY;
            double bottom = (entry.Value.Y + size.Height / 2) * view.Zoom + view.PanY;

            return right > legend.Left - margin && left < legend.Right + margin && bottom > legend.Top - margin && top < legend.Bottom + margin;
        });
    }

    [ Fact ]
    public void OneSmallTagZoomsToTheMaximumAndIsCentredWithItsMarkerRoom()
    {
        FittedView view = FitCalculator.Fit(Request(new Dictionary<int, Point2> { [ 1 ] = new Point2(0, 0) }, new Dictionary<int, NodeSize> { [ 1 ] = new NodeSize(100, 30) }));

        view.Zoom.ShouldBe(3);

        // The box runs from -50 to 50 across and -27 (15 up, and 12 more for the marker) to 15 down, so its centre is (0, -6).
        view.PanX.ShouldBe(400, Tolerance);
        view.PanY.ShouldBe(318, Tolerance);
    }

    [ Fact ]
    public void TwoTagsFarApartZoomToTheMinimumAndAreCentred()
    {
        FittedView view = FitCalculator.Fit(Request(new Dictionary<int, Point2> { [ 1 ] = new Point2(0, 0), [ 2 ] = new Point2(10_000, 0) },
                                                    new Dictionary<int, NodeSize> { [ 1 ] = new NodeSize(100, 30), [ 2 ] = new NodeSize(100, 30) }));

        view.Zoom.ShouldBe(0.5);
        view.PanX.ShouldBe(-2100, Tolerance);
        view.PanY.ShouldBe(303, Tolerance);
    }

    [ Fact ]
    public void AZoomBetweenTheLimitsIsUsedAsWorkedOutAndTheBoxIsCentred()
    {
        // One tag 400 wide and 30 high: the box is 400 across and 42 down (12 more for the marker). Across, 736 / 400 = 1.84 is the tighter fit.
        FittedView view = FitCalculator.Fit(Request(new Dictionary<int, Point2> { [ 1 ] = new Point2(0, 0) }, new Dictionary<int, NodeSize> { [ 1 ] = new NodeSize(400, 30) }));

        view.Zoom.ShouldBe(1.84, Tolerance);
        view.PanX.ShouldBe(400, Tolerance);
        view.PanY.ShouldBe(311.04, Tolerance);
    }

    [ Fact ]
    public void ALegendLowersTheZoomBy5PercentATimeFromTheUnclampedFit()
    {
        IReadOnlyDictionary<int, Point2> positions = new Dictionary<int, Point2> { [ 1 ] = new Point2(0, 0) };
        IReadOnlyDictionary<int, NodeSize> sizes = new Dictionary<int, NodeSize> { [ 1 ] = new NodeSize(100, 30) };

        // The tag's left edge is at 400 - 50z. Past the legend's right edge and its 8 px margin (266) takes three steps from 3: 250, 257.5 and 264.6 are under it, 271.4 is not.
        CanvasBox legend = new(Left: 200, Top: 0, Right: 258, Bottom: 600);

        FittedView view = FitCalculator.Fit(Request(positions, sizes, legend));

        view.Zoom.ShouldBe(3 * 0.95 * 0.95 * 0.95);
        view.PanX.ShouldBe(400, Tolerance);
        view.PanY.ShouldBe(300 + 6 * view.Zoom, Tolerance);
        Overlaps(view, positions, sizes, legend).ShouldBeFalse();
    }

    [ Fact ]
    public void NothingToFitGivesZoomOneAndNoPan()
    {
        FitCalculator.Fit(Request(new Dictionary<int, Point2>(), new Dictionary<int, NodeSize>())).ShouldBe(new FittedView(1, 0, 0));
    }

    [ Fact ]
    public void APositionWithNoSizeIsIgnored()
    {
        IReadOnlyDictionary<int, NodeSize> sizes = new Dictionary<int, NodeSize> { [ 1 ] = new NodeSize(100, 30) };

        FittedView alone = FitCalculator.Fit(Request(new Dictionary<int, Point2> { [ 1 ] = new Point2(0, 0) }, sizes));
        FittedView withStray = FitCalculator.Fit(Request(new Dictionary<int, Point2> { [ 1 ] = new Point2(0, 0), [ 2 ] = new Point2(5_000, 5_000) }, sizes));

        withStray.ShouldBe(alone);
    }

    [ Fact ]
    public void AnEmptyBoxCountsAsOnePixel()
    {
        FittedView view = FitCalculator.Fit(Request(new Dictionary<int, Point2> { [ 1 ] = new Point2(0, 0) }, new Dictionary<int, NodeSize> { [ 1 ] = new NodeSize(0, 0) }));

        view.Zoom.ShouldBe(3);
        double.IsNaN(view.PanX).ShouldBeFalse();
        double.IsNaN(view.PanY).ShouldBeFalse();
    }

    [ Fact ]
    public void TheDemoFitsInsideThePadding()
    {
        (IReadOnlyDictionary<int, Point2> positions, IReadOnlyDictionary<int, NodeSize> sizes) = Demo();

        FittedView view = FitCalculator.Fit(new FitRequest(positions, sizes, VisibleWidth: 1280, VisibleHeight: 700));

        view.Zoom.ShouldBeGreaterThanOrEqualTo(0.5);
        view.Zoom.ShouldBeLessThanOrEqualTo(3);

        foreach ((int id, Point2 point) in positions)
        {
            NodeSize size = sizes[id];

            ((point.X - size.Width / 2) * view.Zoom + view.PanX).ShouldBeGreaterThanOrEqualTo(32 - Tolerance);
            ((point.X + size.Width / 2) * view.Zoom + view.PanX).ShouldBeLessThanOrEqualTo(1280 - 32 + Tolerance);
            ((point.Y - size.Height / 2 - 12) * view.Zoom + view.PanY).ShouldBeGreaterThanOrEqualTo(32 - Tolerance);
            ((point.Y + size.Height / 2) * view.Zoom + view.PanY).ShouldBeLessThanOrEqualTo(700 - 32 + Tolerance);
        }
    }

    [ Fact ]
    public void ALegendOverATagLowersTheZoomUntilNoneOverlaps()
    {
        IReadOnlyDictionary<int, Point2> positions = new Dictionary<int, Point2> { [ 1 ] = new Point2(0, 0) };
        IReadOnlyDictionary<int, NodeSize> sizes = new Dictionary<int, NodeSize> { [ 1 ] = new NodeSize(100, 30) };
        CanvasBox legend = new(Left: 240, Top: 260, Right: 300, Bottom: 300);

        FittedView plain = FitCalculator.Fit(Request(positions, sizes));
        FittedView clear = FitCalculator.Fit(Request(positions, sizes, legend));

        Overlaps(plain, positions, sizes, legend).ShouldBeTrue();
        Overlaps(clear, positions, sizes, legend).ShouldBeFalse();
        clear.Zoom.ShouldBeLessThan(plain.Zoom);
        clear.Zoom.ShouldBeGreaterThanOrEqualTo(0.5);
    }

    [ Fact ]
    public void ALegendCoveringTheWholeDemoStopsAtTheMinimum()
    {
        (IReadOnlyDictionary<int, Point2> positions, IReadOnlyDictionary<int, NodeSize> sizes) = Demo();
        CanvasBox everything = new(Left: -100_000, Top: -100_000, Right: 100_000, Bottom: 100_000);

        FitCalculator.Fit(new FitRequest(positions, sizes, VisibleWidth: 1280, VisibleHeight: 700, everything)).Zoom.ShouldBe(0.5);
    }
}
