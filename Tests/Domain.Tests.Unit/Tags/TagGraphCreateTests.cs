namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Tags;

public sealed class TagGraphCreateTests
{
    private static TagDraft Draft(string name = "New") => new() { Name = name };

    [ Fact ]
    public void FirstUserTagIs1000()
    {
        TagGraph.Empty.Create(Draft()).Value.TagId.ShouldBe(1000);
        Graphs.Of([ Graphs.Tag(2) ]).Create(Draft()).Value.TagId.ShouldBe(1000);
    }

    [ Fact ]
    public void NextIdFollowsTheHighest()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1000), Graphs.Tag(1028), Graphs.Tag(1010) ]);

        graph.Create(Draft()).Value.TagId.ShouldBe(1029);
    }

    [ Fact ]
    public void CreateFindsAFreeIdWhenTheHighestIsTaken()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1000), Graphs.Tag(int.MaxValue) ]);

        graph.Create(Draft()).Value.TagId.ShouldBe(1001);
    }

    [ Fact ]
    public void CreateAppendsTheTagAndItsLinks()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(3), Graphs.Tag(5), Graphs.Tag(7) ], (7, 3));

        TagEdit edit = graph.Create(Draft() with { ParentIds = [ 3, 5 ] }).Value;

        edit.Graph.Tags.Select(tag => tag.Id).ShouldBe([ 3, 5, 7, 1000 ]);
        edit.Graph.Links.Select(link => (link.ChildId, link.ParentId)).ShouldBe([ (7, 3), (1000, 3), (1000, 5) ]);
        graph.Tags.Count.ShouldBe(3);
        graph.Links.Count.ShouldBe(1);
    }

    [ Fact ]
    public void SelfAndDuplicateParentsAreDropped()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(3) ]);

        TagEdit edit = graph.Create(Draft() with { ParentIds = [ 1000, 3, 3 ] }).Value;

        edit.Graph.Links.Select(link => (link.ChildId, link.ParentId)).ShouldBe([ (1000, 3) ]);
    }

    [ Fact ]
    public void DisambiguationThatIsNotAParentIsCleared()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(3), Graphs.Tag(5) ]);

        TagEdit edit = graph.Create(Draft() with { ParentIds = [ 3 ], DisambiguationId = 5 }).Value;

        edit.Graph.ById[1000].DisambiguationId.ShouldBeNull();
    }

    [ Fact ]
    public void DisambiguationThatIsAParentIsKept()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(3), Graphs.Tag(5) ]);

        TagEdit edit = graph.Create(Draft() with { ParentIds = [ 3, 5 ], DisambiguationId = 5 }).Value;

        edit.Graph.ById[1000].DisambiguationId.ShouldBe(5);
    }

    [ Fact ]
    public void ExcludesItselfBecomesTheNewId()
    {
        TagEdit edit = TagGraph.Empty.Create(Draft() with { ExclusionIds = [ 3 ], ExcludesItself = true }).Value;

        edit.Graph.ById[1000].ExclusionIds.ShouldBe([ 3, 1000 ]);
    }

    [ Fact ]
    public void ExclusionsAreTakenAsGivenWhenNotExcludingItself()
    {
        TagEdit edit = TagGraph.Empty.Create(Draft() with { ExclusionIds = [ 3 ] }).Value;

        edit.Graph.ById[1000].ExclusionIds.ShouldBe([ 3 ]);
    }

    [ Theory ]
    [ InlineData("") ]
    [ InlineData("  ") ]
    public void ABlankNameIsRefused(string name)
    {
        ErrorOr<TagEdit> result = TagGraph.Empty.Create(Draft(name));

        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tag.NameRequired");
    }

    [ Fact ]
    public void AMissingParentIsRefused()
    {
        ErrorOr<TagEdit> result = Graphs.Of([ Graphs.Tag(3) ]).Create(Draft() with { ParentIds = [ 3, 404 ] });

        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tag.NotFound");
    }
}
