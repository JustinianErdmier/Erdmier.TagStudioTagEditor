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
}
