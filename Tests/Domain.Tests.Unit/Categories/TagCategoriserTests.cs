namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Categories;

public sealed class TagCategoriserTests
{
    private static TagCategories Categorise(TagGraph graph, int tagId) =>
        TagCategoriser.GetTagCategories(graph.ById[tagId], graph.ById, graph.ParentsOf);

    [ Fact ]
    public void ShowsUnderEveryCategoryAmongItsAncestors()
    {
        // 4 -> 3 (category) -> 2 (plain) -> 1 (category)
        TagGraph graph = Graphs.Of(
            [ Graphs.Tag(1, category: true), Graphs.Tag(2), Graphs.Tag(3, category: true), Graphs.Tag(4) ],
            (4, 3), (3, 2), (2, 1));

        TagCategories result = Categorise(graph, 4);

        result.Shown.ShouldBe(new HashSet<int> { 1, 3 }, ignoreOrder: true);
        result.OptedOut.ShouldBeEmpty();
        result.Uncategorised.ShouldBeFalse();
    }

    [ Fact ]
    public void ACategoryShowsUnderItself()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1, category: true) ]);

        TagCategories result = Categorise(graph, 1);

        result.Shown.ShouldBe(new HashSet<int> { 1 }, ignoreOrder: true);
        result.OptedOut.ShouldBeEmpty();
        result.Uncategorised.ShouldBeFalse();
    }

    [ Fact ]
    public void WithNoCategoryAncestorATagIsUncategorised()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1), Graphs.Tag(2) ], (2, 1));

        TagCategories result = Categorise(graph, 2);

        result.Shown.ShouldBeEmpty();
        result.OptedOut.ShouldBeEmpty();
        result.Uncategorised.ShouldBeTrue();
    }

    [ Fact ]
    public void AnExcludedCategoryIsOptedOut()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1, category: true), Graphs.Tag(2, excludes: 1) ], (2, 1));

        TagCategories result = Categorise(graph, 2);

        result.Shown.ShouldBeEmpty();
        result.OptedOut.ShouldBe(new HashSet<int> { 1 }, ignoreOrder: true);
        result.Uncategorised.ShouldBeTrue();
    }

    [ Fact ]
    public void ACategoryThatExcludesItself()
    {
        TagGraph alone = Graphs.Of([ Graphs.Tag(1, category: true, excludes: 1) ]);
        TagGraph below = Graphs.Of([ Graphs.Tag(1, category: true), Graphs.Tag(2, category: true, excludes: 2) ], (2, 1));

        TagCategories withoutAncestor = Categorise(alone, 1);
        TagCategories withAncestor = Categorise(below, 2);

        withoutAncestor.Shown.ShouldBeEmpty();
        withoutAncestor.OptedOut.ShouldBe(new HashSet<int> { 1 }, ignoreOrder: true);
        withoutAncestor.Uncategorised.ShouldBeTrue();

        withAncestor.Shown.ShouldBe(new HashSet<int> { 1 }, ignoreOrder: true);
        withAncestor.OptedOut.ShouldBe(new HashSet<int> { 2 }, ignoreOrder: true);
        withAncestor.Uncategorised.ShouldBeFalse();
    }

    [ Fact ]
    public void AStaleExclusionStaysOutOfOptedOut()
    {
        // Tag 5 is a category, but it is not an ancestor of tag 2, so excluding it changes nothing.
        TagGraph graph = Graphs.Of([ Graphs.Tag(1, category: true), Graphs.Tag(2, excludes: 5), Graphs.Tag(5, category: true) ], (2, 1));

        TagCategories result = Categorise(graph, 2);

        result.Shown.ShouldBe(new HashSet<int> { 1 }, ignoreOrder: true);
        result.OptedOut.ShouldBeEmpty();
        result.Uncategorised.ShouldBeFalse();
    }

    [ Fact ]
    public void OneShownAndOneExcludedCategoryAncestor()
    {
        TagGraph graph = Graphs.Of(
            [ Graphs.Tag(1, category: true), Graphs.Tag(2, category: true), Graphs.Tag(3, excludes: 2) ],
            (3, 1), (3, 2));

        TagCategories result = Categorise(graph, 3);

        result.Shown.ShouldBe(new HashSet<int> { 1 }, ignoreOrder: true);
        result.OptedOut.ShouldBe(new HashSet<int> { 2 }, ignoreOrder: true);
        result.Uncategorised.ShouldBeFalse();
    }

    [ Fact ]
    public void OptingOutDoesNotAffectDescendants()
    {
        // 3 (child) -> 2 (opts out of 1) -> 1 (category)
        TagGraph graph = Graphs.Of(
            [ Graphs.Tag(1, category: true), Graphs.Tag(2, excludes: 1), Graphs.Tag(3) ],
            (3, 2), (2, 1));

        Categorise(graph, 2).Shown.ShouldBeEmpty();
        Categorise(graph, 3).Shown.ShouldBe(new HashSet<int> { 1 }, ignoreOrder: true);
    }

    [ Fact ]
    public void LoopsTerminate()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1, category: true), Graphs.Tag(2, category: true) ], (1, 2), (2, 1));

        foreach (int id in new[] { 1, 2 })
        {
            TagCategories result = Categorise(graph, id);

            result.Shown.ShouldBe(new HashSet<int> { 1, 2 }, ignoreOrder: true);
            result.Uncategorised.ShouldBeFalse();
        }
    }

    [ Fact ]
    public void TheLoopCutOffStopsAt1023Levels()
    {
        // Tag 1 is the category; tag 1 + depth sits that many links below it.
        const int count = 1030;
        TagGraph graph = TagGraph.From(
            Enumerable.Range(1, count).Select(id => Graphs.Tag(id, category: id == 1)),
            Enumerable.Range(2, count - 1).Select(id => new TagLink(id, id - 1)));

        TagCategories at1023 = Categorise(graph, 1 + 1023);
        TagCategories at1024 = Categorise(graph, 1 + 1024);

        at1023.Shown.ShouldBe(new HashSet<int> { 1 }, ignoreOrder: true);
        at1023.Uncategorised.ShouldBeFalse();
        at1024.Shown.ShouldBeEmpty();
        at1024.Uncategorised.ShouldBeTrue();
    }

    [ Fact ]
    public void ALoopVisitsEachTagOnce()
    {
        // Tag n's parent is tag n + 1, and tag 500's is tag 1.
        const int count = 500;
        TagGraph graph = TagGraph.From(
            Enumerable.Range(1, count).Select(id => Graphs.Tag(id, category: id == 1)),
            Enumerable.Range(1, count).Select(id => new TagLink(id, id % count + 1)));

        ILookup<int, int> parentsOf = Substitute.For<ILookup<int, int>>();

        parentsOf[Arg.Any<int>()].Returns(call => graph.ParentsOf[call.Arg<int>()]);
        parentsOf.ClearReceivedCalls();

        TagCategories result = TagCategoriser.GetTagCategories(graph.ById[2], graph.ById, parentsOf);

        result.Shown.ShouldBe(new HashSet<int> { 1 }, ignoreOrder: true);

        // Once for the starting tag's own parents, then once for each tag in the loop, itself included.
        parentsOf.ReceivedCalls().Count().ShouldBe(count + 1);
    }

    [ Fact ]
    public void CategoriesAreCachedPerGraph()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1), Graphs.Tag(2) ], (2, 1));

        graph.CategoriesOf(2).ShouldBeSameAs(graph.CategoriesOf(2));

        TagGraph updated = graph.Update(1, new TagDraft { Name = "T1", IsCategory = true }).Value.Graph;

        updated.CategoriesOf(2).Shown.ShouldBe(new HashSet<int> { 1 }, ignoreOrder: true);
        graph.CategoriesOf(2).Shown.ShouldBeEmpty();
    }

    [ Fact ]
    public void CategoriesOfAnUnknownTagThrows()
    {
        Should.Throw<KeyNotFoundException>(() => TagGraph.Empty.CategoriesOf(1));
    }
}
