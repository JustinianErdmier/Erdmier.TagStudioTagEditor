namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Categories;

public sealed class CategoryLensTests
{
    [ Fact ]
    public void DemoGraphHas28TagsAnd28Links()
    {
        TagGraph graph = DemoGraph.Load();

        graph.Tags.Count.ShouldBe(28);
        graph.Links.Count.ShouldBe(28);
    }

    [ Fact ]
    public void SeriesLens()
    {
        CategoryLens? lens = CategoryLens.For(DemoGraph.Load(), 1004);

        lens.ShouldNotBeNull();
        lens.CategoryId.ShouldBe(1004);
        lens.Reach.ShouldBe([ 1004, 1006, 1007, 1008, 1021, 1022, 1023, 1024, 1025, 1027, 1028 ], ignoreOrder: true);
        lens.OptedOut.ShouldBe([ 1027 ]);
        lens.Members.ShouldBe([ 1004, 1006, 1007, 1008, 1021, 1022, 1023, 1024, 1025, 1028 ], ignoreOrder: true);
        lens.OnPath.ShouldBe([ 1004, 1006, 1007, 1008, 1021, 1022, 1023, 1024, 1025, 1028 ], ignoreOrder: true);
    }

    [ Fact ]
    public void JinxShowsUnderCharacterOnly()
    {
        TagCategories categories = DemoGraph.Load().CategoriesOf(1027);

        categories.Shown.ShouldBe([ 1001 ]);
        categories.OptedOut.ShouldBe([ 1004 ]);
    }

    [ Fact ]
    public void AnOptedOutTagOnThePathOfAMember()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1, category: true), Graphs.Tag(2, excludes: 1), Graphs.Tag(3) ], (2, 1), (3, 2));

        CategoryLens? lens = CategoryLens.For(graph, 1);

        lens.ShouldNotBeNull();
        lens.Members.ShouldBe([ 1, 3 ], ignoreOrder: true);
        lens.OptedOut.ShouldBe([ 2 ]);
        lens.OnPath.ShouldBe([ 1, 2, 3 ], ignoreOrder: true);
    }

    [ Fact ]
    public void ACategoryThatExcludesItselfIsOptedOutNotAMember()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1, category: true, excludes: 1) ]);

        CategoryLens? lens = CategoryLens.For(graph, 1);

        lens.ShouldNotBeNull();
        lens.OptedOut.ShouldBe([ 1 ]);
        lens.Members.ShouldBeEmpty();
        lens.OnPath.ShouldBeEmpty();
    }

    [ Fact ]
    public void OnPathHoldsTheCategoryAndAMemberDescendant()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1, category: true, excludes: 1), Graphs.Tag(2) ], (2, 1));

        CategoryLens? lens = CategoryLens.For(graph, 1);

        lens.ShouldNotBeNull();
        lens.Members.ShouldBe([ 2 ]);
        lens.OptedOut.ShouldBe([ 1 ]);
        lens.OnPath.ShouldBe([ 1, 2 ], ignoreOrder: true);
    }

    [ Fact ]
    public void NoLensForAMissingTagOrAPlainTag()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1), Graphs.Tag(2, category: true) ]);

        CategoryLens.For(graph, 404).ShouldBeNull();
        CategoryLens.For(graph, 1).ShouldBeNull();
    }
}
