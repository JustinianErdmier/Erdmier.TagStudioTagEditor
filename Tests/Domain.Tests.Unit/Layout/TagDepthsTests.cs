using System.Diagnostics;

namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Layout;

public sealed class TagDepthsTests
{
    [ Fact ]
    public void DepthIsTheLongestChain()
    {
        // 3 is a child of 2 and of 1, and 2 is a child of 1.
        TagGraph graph = Graphs.Of([ Graphs.Tag(1), Graphs.Tag(2), Graphs.Tag(3) ], (3, 2), (3, 1), (2, 1));

        IReadOnlyDictionary<int, int> depths = TagDepths.Of(graph);

        depths[1].ShouldBe(0);
        depths[2].ShouldBe(1);
        depths[3].ShouldBe(2);
    }

    [ Fact ]
    public void ALinkThatClosesALoopIsSkipped()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1), Graphs.Tag(2), Graphs.Tag(3) ], (2, 1), (3, 2), (2, 3));

        IReadOnlyDictionary<int, int> depths = TagDepths.Of(graph);

        depths[1].ShouldBe(0);
        depths[2].ShouldBe(1);
        depths[3].ShouldBe(2);
    }

    [ Fact ]
    public void TagsOnlyInALoopStartAtTheTop()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1), Graphs.Tag(2) ], (1, 2), (2, 1));

        IReadOnlyDictionary<int, int> depths = TagDepths.Of(graph);

        depths[1].ShouldBe(0);
        depths[2].ShouldBe(1);
    }

    [ Fact ]
    public void ManyLoopsAreQuick()
    {
        Tag[]                 tags = Enumerable.Range(1, 60).Select(id => Graphs.Tag(id)).ToArray();
        List<(int, int)>      pairs = [];

        foreach (Tag child in tags)
        {
            foreach (Tag parent in tags)
            {
                if (child.Id != parent.Id)
                {
                    pairs.Add((child.Id, parent.Id));
                }
            }
        }

        TagGraph  graph = Graphs.Of(tags, pairs.ToArray());
        Stopwatch watch = Stopwatch.StartNew();

        IReadOnlyDictionary<int, int> depths = TagDepths.Of(graph);

        watch.Stop();
        depths.Count.ShouldBe(60);
        watch.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(2));
    }

    [ Fact ]
    public void ALongChainDoesNotOverflow()
    {
        Tag[]            tags = Enumerable.Range(1, 10_000).Select(id => Graphs.Tag(id)).ToArray();
        (int, int)[]     links = Enumerable.Range(2, 9_999).Select(id => (id, id - 1)).ToArray();

        IReadOnlyDictionary<int, int> depths = TagDepths.Of(Graphs.Of(tags, links));

        depths[1].ShouldBe(0);
        depths[10_000].ShouldBe(9_999);
    }
}
