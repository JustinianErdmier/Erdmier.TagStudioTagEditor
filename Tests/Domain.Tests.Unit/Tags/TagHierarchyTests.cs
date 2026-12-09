namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Tags;

public sealed class TagHierarchyTests
{
    private static TagGraph Tree() => Graphs.Of(
        [ Graphs.Tag(1), Graphs.Tag(2), Graphs.Tag(3), Graphs.Tag(4), Graphs.Tag(5) ],
        (2, 1), (3, 2), (4, 2));

    [ Fact ]
    public void DescendantsIncludeTheGivenTagsAndEverythingBelow()
    {
        TagHierarchy.WithDescendants(Tree(), [ 2 ]).ShouldBe(new HashSet<int> { 2, 3, 4 }, ignoreOrder: true);
    }

    [ Fact ]
    public void AncestorsIncludeTheGivenTagsAndEverythingAbove()
    {
        TagHierarchy.WithAncestors(Tree(), [ 3 ]).ShouldBe(new HashSet<int> { 1, 2, 3 }, ignoreOrder: true);
    }

    [ Fact ]
    public void NoTagsGivesNoTags()
    {
        TagGraph graph = Tree();

        TagHierarchy.WithDescendants(graph, []).ShouldBeEmpty();
        TagHierarchy.WithAncestors(graph, []).ShouldBeEmpty();
    }

    [ Fact ]
    public void LoopsTerminate()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1), Graphs.Tag(2), Graphs.Tag(3) ], (1, 2), (2, 3), (3, 1));

        foreach (int start in new[] { 1, 2, 3 })
        {
            TagHierarchy.WithDescendants(graph, [ start ]).ShouldBe(new HashSet<int> { 1, 2, 3 }, ignoreOrder: true);
            TagHierarchy.WithAncestors(graph, [ start ]).ShouldBe(new HashSet<int> { 1, 2, 3 }, ignoreOrder: true);
        }
    }

    [ Fact ]
    public void ADeepChainDoesNotOverflow()
    {
        const int count = 100_000;

        // Tag i + 1 is a child of tag i.
        TagGraph graph = TagGraph.From(
            Enumerable.Range(1, count).Select(id => Graphs.Tag(id)),
            Enumerable.Range(2, count - 1).Select(id => new TagLink(id, id - 1)));

        TagHierarchy.WithDescendants(graph, [ 1 ]).Count.ShouldBe(count);
        TagHierarchy.WithAncestors(graph, [ count ]).Count.ShouldBe(count);
    }
}
