namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Layout;

public sealed class ForceDirectedLayoutTests
{
    public static TheoryData<int> Numbers => LayoutSamples.Numbers;

    public static TheoryData<string> WarmEdits => [ "rename", "category", "delete", "add", "unlinked", "nullAffected" ];

    private static LayoutResult Run(TagGraph graph, double width = LayoutSamples.CanvasWidth, double height = LayoutSamples.CanvasHeight)
    {
        LayoutRequest request = new(graph, LayoutSamples.Sizes(graph), width, height, LayoutKind.ForceDirected);

        return ForceDirectedLayout.Run(request, CancellationToken.None);
    }

    // 60 tags and 120 links, every link from a later tag to an earlier one, with some categories among the tags.
    private static TagGraph SixtyTags()
    {
        Random random = new(7);

        Tag[]          tags = Enumerable.Range(0, 60).Select(index => Graphs.Tag(1000 + index, $"Tag number {index * 37 % 101}", index % 7 == 0)).ToArray();
        HashSet<TagLink> links = [];

        while (links.Count < 120)
        {
            int child = random.Next(1, 60);
            int parent = random.Next(0, child);

            links.Add(new TagLink(1000 + child, 1000 + parent));
        }

        return TagGraph.From(tags, links);
    }

    // 150 tags and 300 links of the same kind: crowded enough on the 1280 × 700 canvas for the final settle to run many overlap passes and line clearing to push often.
    private static TagGraph OneHundredAndFiftyTags()
    {
        Random random = new(11);

        Tag[]            tags = Enumerable.Range(0, 150).Select(index => Graphs.Tag(1000 + index, $"Tag number {index * 37 % 101}", index % 11 == 0)).ToArray();
        HashSet<TagLink> links = [];

        while (links.Count < 300)
        {
            int child = random.Next(1, 150);
            int parent = random.Next(0, child);

            links.Add(new TagLink(1000 + child, 1000 + parent));
        }

        return TagGraph.From(tags, links);
    }

    private static void ShouldMatchEveryPair(TagGraph graph) => ShouldMatchEveryPair(LayoutSamples.Request(graph, LayoutKind.ForceDirected));

    private static void ShouldMatchEveryPair(LayoutRequest request)
    {
        TagGraph graph = request.Graph;

        LayoutResult                   scanned = ForceDirectedLayout.Run(request, CancellationToken.None);
        IReadOnlyDictionary<int, Point2> everyPair = AllPairsForceLayout.Run(request);

        scanned.Positions.Count.ShouldBe(everyPair.Count);

        foreach (Tag tag in graph.Tags)
        {
            // Exact: not within a tolerance, the same bits.
            scanned.Positions[tag.Id].ShouldBe(everyPair[tag.Id]);
        }
    }

    [ Theory ]
    [ MemberData(nameof(Numbers)) ]
    public void ThePackedScansMatchEveryPair(int number)
    {
        ShouldMatchEveryPair(LayoutSamples.Graph(number));
    }

    [ Fact ]
    public void ThePackedScansMatchEveryPairOnSixtyTags()
    {
        ShouldMatchEveryPair(SixtyTags());
    }

    [ Fact ]
    public void ThePackedScansMatchEveryPairOnOneHundredAndFiftyTags()
    {
        ShouldMatchEveryPair(OneHundredAndFiftyTags());
    }

    [ Theory ]
    [ MemberData(nameof(WarmEdits)) ]
    public void ThePackedScansMatchEveryPairInAWarmRun(string edit)
    {
        TagGraph before = DemoGraph.Load();

        TagGraph after = edit switch
        {
            // The renamed tag changes width, so it and its neighbours are free.
            "rename" => GraphEdits.Rename(before, 1010, "A much longer name than before"),
            "category" => GraphEdits.SetCategory(before, 1010, !before.ById[1010].IsCategory),
            "delete" => GraphEdits.Delete(before, 1027),

            // A new tag under 1010: the new tag starts from its parent, its neighbours are free, and the rest only feel the pull home.
            "add" or "nullAffected" => GraphEdits.AddChild(before, 1010, "New tag"),

            // A new tag with no link: it starts near the centre of the canvas.
            "unlinked" => before.Create(new TagDraft { Name = "Alone" }).Value.Graph,
            _ => throw new ArgumentOutOfRangeException(nameof(edit), edit, message: null)
        };

        LayoutRequest request = LayoutSamples.WarmRequest(before, after);

        // Without an affected set, every tag that was placed before is held where it was.
        ShouldMatchEveryPair(edit == "nullAffected" ? request with { Affected = null } : request);
    }

    [ Fact ]
    public void NoTagsGiveNoPositions()
    {
        LayoutResult result = Run(TagGraph.Empty);

        result.Positions.ShouldBeEmpty();
        result.Routes.ShouldBeEmpty();
    }

    [ Fact ]
    public void OneTagIsFinite()
    {
        LayoutResult result = Run(Graphs.Of([ Graphs.Tag(1000) ]));

        result.Positions.Count.ShouldBe(1);
        double.IsFinite(result.Positions[1000].X).ShouldBeTrue();
        double.IsFinite(result.Positions[1000].Y).ShouldBeTrue();
        result.Routes.ShouldBeEmpty();
    }

    [ Fact ]
    public void AnEmptyCanvasGivesFinitePositions()
    {
        TagGraph graph = DemoGraph.Load();

        LayoutResult result = Run(graph, 0, 0);

        result.Positions.Count.ShouldBe(graph.Tags.Count);
        result.Positions.Values.ShouldAllBe(point => double.IsFinite(point.X) && double.IsFinite(point.Y));
    }

    [ Fact ]
    public void TheSameRequestGivesTheSameResult()
    {
        TagGraph      graph = DemoGraph.Load();
        LayoutRequest request = LayoutSamples.Request(graph, LayoutKind.ForceDirected);

        LayoutResult first = ForceDirectedLayout.Run(request, CancellationToken.None);
        LayoutResult second = ForceDirectedLayout.Run(request, CancellationToken.None);
        LayoutResult again = ForceDirectedLayout.Run(LayoutSamples.Request(DemoGraph.Load(), LayoutKind.ForceDirected), CancellationToken.None);

        foreach (Tag tag in graph.Tags)
        {
            second.Positions[tag.Id].ShouldBe(first.Positions[tag.Id]);
            again.Positions[tag.Id].ShouldBe(first.Positions[tag.Id]);
        }
    }

    [ Fact ]
    public void CategoriesPullTheirTags()
    {
        // A chain of three, the bottom tag a child of the middle one and the middle one a child of the top one. The top tag is a category in one graph and not in the other.
        static double BottomToTop(bool topIsCategory)
        {
            TagGraph graph = Graphs.Of(
                [ Graphs.Tag(1000, "Top", topIsCategory), Graphs.Tag(1001, "Middle"), Graphs.Tag(1002, "Bottom") ],
                (1001, 1000), (1002, 1001));

            LayoutResult result = Run(graph);
            Point2       top = result.Positions[1000];
            Point2       bottom = result.Positions[1002];

            return Math.Sqrt(Math.Pow(top.X - bottom.X, 2) + Math.Pow(top.Y - bottom.Y, 2));
        }

        BottomToTop(true).ShouldBeLessThan(BottomToTop(false));
    }

    [ Fact ]
    public void CancellingThrows()
    {
        using CancellationTokenSource source = new();

        source.Cancel();

        Should.Throw<OperationCanceledException>(() => ForceDirectedLayout.Run(LayoutSamples.Request(DemoGraph.Load(), LayoutKind.ForceDirected), source.Token));
    }
}
