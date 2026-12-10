using System.Diagnostics;

namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Layout;

/// <summary>
/// The speed budgets of NFR-1 and NFR-2, on the large graph (500 tags, 1,000 links) on a 1280 × 700 canvas. These run only when the environment variable
/// <c>TAGSTUDIO_PERFORMANCE</c> is 1, and are meant for a Release build: timing tests fail at random on a busy machine, so they are never part of the default run.
/// </summary>
/// <param name="output">Where the figures are written.</param>
public sealed class LayoutPerformanceTests(ITestOutputHelper output)
{
    private const string Switch = "TAGSTUDIO_PERFORMANCE";
    private const int Runs = 3;

    private static readonly TimeSpan FreshBudget = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan WarmBudget = TimeSpan.FromSeconds(0.5);

    private static void SkipUnlessAsked() =>
        Assert.SkipUnless(Environment.GetEnvironmentVariable(Switch) == "1", $"Set {Switch}=1 to run the performance tests, in a Release build.");

    // Warms the JIT on the demo, then times the runs and writes the first run (not the median's; it also pays for any cold code) and the median.
    private TimeSpan Measure(string name, Action warmUp, Action run)
    {
        warmUp();

        TimeSpan[] times = new TimeSpan[Runs];

        for (int index = 0; index < Runs; index++)
        {
            long start = Stopwatch.GetTimestamp();

            run();

            times[index] = Stopwatch.GetElapsedTime(start);
        }

        TimeSpan median = times.OrderBy(time => time).ElementAt(Runs / 2);

        string all = string.Join(", ", times.Select(time => time.TotalSeconds.ToString("F3")));

        output.WriteLine($"{name}: median {median.TotalSeconds:F3} s; first run {times[0].TotalSeconds:F3} s; all runs {all} s");

        return median;
    }

    [ Theory ]
    [ InlineData("Force-Directed") ]
    [ InlineData("Hierarchical") ]
    [ InlineData("Circular") ]
    public void AFreshLayoutOfTheLargeGraphMeetsTheBudget(string kindName)
    {
        SkipUnlessAsked();

        LayoutKind    kind = LayoutKind.FromName(kindName);
        LayoutRequest demo = LayoutSamples.Request(DemoGraph.Load(), kind);
        LayoutRequest large = LayoutSamples.LargeRequest(kind);
        LayoutEngine  engine = new();

        TimeSpan median = Measure($"Fresh {kindName}, 500 tags and 1,000 links", () => engine.Run(demo, CancellationToken.None), () => engine.Run(large, CancellationToken.None));

        median.ShouldBeLessThan(FreshBudget);
    }

    [ Fact ]
    public void AWarmForceDirectedLayoutAfterRenamingTheMiddleTagMeetsTheBudget()
    {
        SkipUnlessAsked();

        (TagGraph graph, _) = LayoutSamples.LargeGraph();

        TagGraph      renamed = GraphEdits.Rename(graph, graph.Tags[graph.Tags.Count / 2].Id, "A much longer name than before");
        LayoutRequest large = LayoutSamples.WarmRequest(graph, renamed);
        TagGraph      demo = DemoGraph.Load();
        LayoutRequest warmDemo = LayoutSamples.WarmRequest(demo, GraphEdits.Rename(demo, demo.Tags[0].Id, "Renamed"));
        LayoutEngine  engine = new();

        TimeSpan median = Measure(
            "Warm Force-Directed, 500 tags and 1,000 links", () => engine.Run(warmDemo, CancellationToken.None), () => engine.Run(large, CancellationToken.None));

        median.ShouldBeLessThan(WarmBudget);
    }
}
