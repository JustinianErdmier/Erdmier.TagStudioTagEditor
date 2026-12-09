using System.Diagnostics;

namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Layout;

public sealed class LayoutEngineTests
{
    private readonly LayoutEngine _engine = new();

    [ Fact ]
    public void ForceDirectedGivesTheForceDirectedLayoutsResult()
    {
        LayoutRequest request = LayoutSamples.Request(DemoGraph.Load(), LayoutKind.ForceDirected);

        AssertSame(_engine.Run(request, CancellationToken.None), ForceDirectedLayout.Run(request, CancellationToken.None));
    }

    [ Fact ]
    public void HierarchicalGivesTheHierarchicalLayoutsResult()
    {
        LayoutRequest request = LayoutSamples.Request(DemoGraph.Load(), LayoutKind.Hierarchical);

        AssertSame(_engine.Run(request, CancellationToken.None), HierarchicalLayout.Run(request, CancellationToken.None));
    }

    [ Fact ]
    public void CircularGivesTheCircularLayoutsResult()
    {
        LayoutRequest request = LayoutSamples.Request(DemoGraph.Load(), LayoutKind.Circular);

        AssertSame(_engine.Run(request, CancellationToken.None), CircularLayout.Run(request, CancellationToken.None));
    }

    [ Theory ]
    [ InlineData("Force-Directed") ]
    [ InlineData("Hierarchical") ]
    public void CancellingStopsALargeLayout(string kindName)
    {
        LayoutRequest request = LayoutSamples.LargeRequest(LayoutKind.FromName(kindName));
        TimeSpan cancelAfter = TimeSpan.FromMilliseconds(100);
        TimeSpan allowance = TimeSpan.FromMilliseconds(500);

        using CancellationTokenSource source = new();

        // Timed from before the cancel is scheduled, so that a cancel callback that runs late cannot make the run look quicker than it was.
        long started = Stopwatch.GetTimestamp();

        source.CancelAfter(cancelAfter);

        Should.Throw<OperationCanceledException>(() => _engine.Run(request, source.Token));

        Stopwatch.GetElapsedTime(started).ShouldBeLessThan(cancelAfter + allowance);
    }

    private static void AssertSame(LayoutResult actual, LayoutResult expected)
    {
        actual.Positions.ShouldBe(expected.Positions);
        actual.Routes.Count.ShouldBe(expected.Routes.Count);

        foreach ((TagLink link, IReadOnlyList<Point2> waypoints) in expected.Routes)
        {
            actual.Routes[link].ShouldBe(waypoints);
        }
    }
}
