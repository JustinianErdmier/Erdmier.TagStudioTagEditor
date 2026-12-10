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

    [ Theory ]
    [ MemberData(nameof(Numbers)) ]
    public void HierarchicalKeepsTheGaps(int number)
    {
        TagGraph      graph = LayoutSamples.Graph(number);
        LayoutRequest request = LayoutSamples.Request(graph, LayoutKind.Hierarchical);

        LayoutResult result = HierarchicalLayout.Run(request, CancellationToken.None);

        result.Positions.Count.ShouldBe(graph.Tags.Count);
        LayoutChecks.PairsTooClose(graph, request.Sizes, result.Positions).ShouldBeEmpty();
    }

    [ Fact ]
    public void HierarchicalClearsLinesOnTheDemo()
    {
        TagGraph      graph = DemoGraph.Load();
        LayoutRequest request = LayoutSamples.Request(graph, LayoutKind.Hierarchical);

        LayoutResult result = HierarchicalLayout.Run(request, CancellationToken.None);

        LayoutChecks.LinesThroughTags(graph, request.Sizes, result).ShouldBe(0);
    }

    [ Fact ]
    public void HierarchicalClearsLinesAsWellAsThePrototype()
    {
        int ours = 0;
        int prototype = 0;

        foreach ((TagGraph graph, _, int hierarchicalLinesThroughTags) in LayoutSamples.Random())
        {
            LayoutRequest request = LayoutSamples.Request(graph, LayoutKind.Hierarchical);

            ours += LayoutChecks.LinesThroughTags(graph, request.Sizes, HierarchicalLayout.Run(request, CancellationToken.None));
            prototype += hierarchicalLinesThroughTags;
        }

        ours.ShouldBeLessThanOrEqualTo(prototype);
    }

    [ Fact ]
    public void HierarchicalHasFewCrossings()
    {
        TagGraph graph = DemoGraph.Load();

        LayoutResult result = HierarchicalLayout.Run(LayoutSamples.Request(graph, LayoutKind.Hierarchical), CancellationToken.None);

        LayoutChecks.Crossings(graph, result).ShouldBeLessThanOrEqualTo(9);
    }

    public static TheoryData<string> Edits => [ "rename", "category", "delete", "add" ];

    [ Theory ]
    [ MemberData(nameof(Edits)) ]
    public void AWarmRunLeavesTheRestAlone(string edit)
    {
        TagGraph before = DemoGraph.Load();

        TagGraph after = edit switch
        {
            "rename" => GraphEdits.Rename(before, 1010, $"{before.ById[1010].Name} Renamed"),
            "category" => GraphEdits.SetCategory(before, 1004, !before.ById[1004].IsCategory),
            "delete" => GraphEdits.Delete(before, 1004),
            _ => GraphEdits.AddChild(before, 1010, "New tag")
        };

        LayoutRequest request = LayoutSamples.WarmRequest(before, after);
        LayoutResult  result = ForceDirectedLayout.Run(request, CancellationToken.None);

        double total = 0;
        double largest = 0;
        int    unaffected = 0;

        foreach (Tag tag in after.Tags)
        {
            if (request.Affected!.Contains(tag.Id) || !request.Previous!.TryGetValue(tag.Id, out Point2 was))
            {
                continue;
            }

            Point2 now = result.Positions[tag.Id];
            double moved = Math.Sqrt(Math.Pow(now.X - was.X, 2) + Math.Pow(now.Y - was.Y, 2));

            total += moved;
            largest = Math.Max(largest, moved);
            unaffected++;
        }

        (total / unaffected).ShouldBeLessThanOrEqualTo(15);
        largest.ShouldBeLessThanOrEqualTo(40);
        LayoutChecks.PairsTooClose(after, request.Sizes, result.Positions).ShouldBeEmpty();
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
