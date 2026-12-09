namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Tags;

public sealed class TagGraphDeleteTests
{
    [ Fact ]
    public void DeletingCleansUpEveryReference()
    {
        // Tag 1002 stands for "tag 2" of R-6: user tags only, since built-in IDs cannot be deleted.
        TagGraph graph = Graphs.Of(
            [
                Graphs.Tag(1001, disambiguation: 1002, excludes: [ 1002, 1007 ]),
                Graphs.Tag(1002),
                Graphs.Tag(1003),
                Graphs.Tag(1004, excludes: 1002),
                Graphs.Tag(1005)
            ],
            (1001, 1002), (1002, 1003), (1001, 1003), (1005, 1003));
        Tag unrelated = graph.ById[1005];

        TagEdit edit = graph.Delete(1002).Value;

        edit.TagId.ShouldBe(1002);
        edit.Graph.ById.ContainsKey(1002).ShouldBeFalse();
        edit.Graph.Links.Select(link => (link.ChildId, link.ParentId)).ShouldBe([ (1001, 1003), (1005, 1003) ]);
        edit.Graph.ById[1001].DisambiguationId.ShouldBeNull();
        edit.Graph.ById[1001].ExclusionIds.ShouldBe([ 1007 ]);
        edit.Graph.ById[1004].ExclusionIds.ShouldBeEmpty();
        edit.Graph.ById[1005].ShouldBeSameAs(unrelated);
        graph.ById.ContainsKey(1002).ShouldBeTrue();
    }

    [ Fact ]
    public void BuiltInTagsCannotBeDeleted()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(0), Graphs.Tag(998), Graphs.Tag(999) ]);

        graph.Delete(0).FirstError.Code.ShouldBe("Tag.BuiltIn");
        graph.Delete(998).FirstError.Code.ShouldBe("Tag.BuiltIn");
        TagGraph.Empty.Delete(0).FirstError.Code.ShouldBe("Tag.BuiltIn");
        TagGraph.Empty.Delete(-1).FirstError.Code.ShouldBe("Tag.NotFound");
        graph.Delete(999).IsError.ShouldBeFalse();
    }

    [ Fact ]
    public void DeletingAnUnknownTagIsRefused()
    {
        Graphs.Of([ Graphs.Tag(1000) ]).Delete(1001).FirstError.Code.ShouldBe("Tag.NotFound");
    }
}
