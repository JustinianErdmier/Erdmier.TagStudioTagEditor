namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Layout;

public sealed class LayoutInvariantTests
{
    public static TheoryData<int> Numbers => LayoutSamples.Numbers;

    [ Theory ]
    [ MemberData(nameof(Numbers)) ]
    public void CircularKeepsTheGaps(int number)
    {
        TagGraph      graph = LayoutSamples.Graph(number);
        LayoutRequest request = LayoutSamples.Request(graph, LayoutKind.Circular);

        LayoutResult result = CircularLayout.Run(request, CancellationToken.None);

        result.Positions.Count.ShouldBe(graph.Tags.Count);
        LayoutChecks.PairsTooClose(graph, request.Sizes, result.Positions).ShouldBeEmpty();
    }

    [ Theory ]
    [ MemberData(nameof(Numbers)) ]
    public void ForceDirectedKeepsTheGaps(int number)
    {
        TagGraph      graph = LayoutSamples.Graph(number);
        LayoutRequest request = LayoutSamples.Request(graph, LayoutKind.ForceDirected);

        LayoutResult result = ForceDirectedLayout.Run(request, CancellationToken.None);

        result.Positions.Count.ShouldBe(graph.Tags.Count);
        LayoutChecks.PairsTooClose(graph, request.Sizes, result.Positions).ShouldBeEmpty();
    }

    [ Fact ]
    public void ForceDirectedClearsLinesOnTheDemo()
    {
        TagGraph      graph = DemoGraph.Load();
        LayoutRequest request = LayoutSamples.Request(graph, LayoutKind.ForceDirected);

        LayoutResult result = ForceDirectedLayout.Run(request, CancellationToken.None);

        LayoutChecks.LinesThroughTags(graph, request.Sizes, result).ShouldBe(0);
    }

    [ Fact ]
    public void ForceDirectedClearsLinesAsWellAsThePrototype()
    {
        int ours = 0;
        int prototype = 0;

        foreach ((TagGraph graph, int forceDirectedLinesThroughTags, _) in LayoutSamples.Random())
        {
            LayoutRequest request = LayoutSamples.Request(graph, LayoutKind.ForceDirected);

            ours += LayoutChecks.LinesThroughTags(graph, request.Sizes, ForceDirectedLayout.Run(request, CancellationToken.None));
            prototype += forceDirectedLinesThroughTags;
        }

        ours.ShouldBeLessThanOrEqualTo(prototype);
    }
}
