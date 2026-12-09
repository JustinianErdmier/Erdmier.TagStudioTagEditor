namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Tags;

public sealed class TagGraphUpdateTests
{
    [ Fact ]
    public void UpdateReplacesFieldsInPlace()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1), Graphs.Tag(2), Graphs.Tag(3) ]);
        Tag      first = graph.ById[1];
        Tag      last = graph.ById[3];

        TagDraft draft = new()
        {
            Name = "  Renamed ",
            Shorthand = "R",
            Aliases = [ "a", " ", "b" ],
            IsCategory = true,
            IsHidden = true,
            ExclusionIds = [ 9 ],
            ExcludesItself = true
        };

        TagEdit edit = graph.Update(2, draft).Value;
        Tag     tag = edit.Graph.ById[2];

        edit.TagId.ShouldBe(2);
        edit.Graph.Tags.Select(t => t.Id).ShouldBe([ 1, 2, 3 ]);
        edit.Graph.Tags[0].ShouldBeSameAs(first);
        edit.Graph.Tags[2].ShouldBeSameAs(last);
        tag.Name.ShouldBe("Renamed");
        tag.Shorthand.ShouldBe("R");
        tag.Aliases.ShouldBe([ "a", "b" ]);
        tag.IsCategory.ShouldBeTrue();
        tag.IsHidden.ShouldBeTrue();
        tag.ExclusionIds.ShouldBe([ 9, 2 ]);
    }

    [ Fact ]
    public void UpdateReplacesOnlyItsParentLinks()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1), Graphs.Tag(2), Graphs.Tag(3), Graphs.Tag(4), Graphs.Tag(5) ], (1, 2), (1, 3), (4, 1));

        TagEdit edit = graph.Update(1, new TagDraft { Name = "T1", ParentIds = [ 5 ] }).Value;

        edit.Graph.Links.Select(link => (link.ChildId, link.ParentId)).ShouldBe([ (4, 1), (1, 5) ]);
        graph.Links.Count.ShouldBe(3);
    }

    [ Fact ]
    public void RemovingTheDisambiguatingParentClearsIt()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1, disambiguation: 2), Graphs.Tag(2), Graphs.Tag(3) ], (1, 2), (1, 3));

        TagEdit edit = graph.Update(1, new TagDraft { Name = "T1", ParentIds = [ 3 ], DisambiguationId = 2 }).Value;

        edit.Graph.ById[1].DisambiguationId.ShouldBeNull();
    }

    [ Fact ]
    public void ChoosingAnotherDisambiguatingParentReplacesTheFirst()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1, disambiguation: 2), Graphs.Tag(2), Graphs.Tag(3) ], (1, 2), (1, 3));

        TagEdit edit = graph.Update(1, new TagDraft { Name = "T1", ParentIds = [ 2, 3 ], DisambiguationId = 3 }).Value;

        edit.Graph.ById[1].DisambiguationId.ShouldBe(3);
    }

    [ Fact ]
    public void RemovingAParentKeepsExclusions()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1, excludes: 2), Graphs.Tag(2, category: true) ], (1, 2));

        TagEdit edit = graph.Update(1, new TagDraft { Name = "T1", ExclusionIds = [ 2 ] }).Value;

        edit.Graph.Links.ShouldBeEmpty();
        edit.Graph.ById[1].ExclusionIds.ShouldBe([ 2 ]);
    }

    [ Fact ]
    public void BuiltInTagsCanBeEdited()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(0), Graphs.Tag(998) ]);

        graph.Update(0, new TagDraft { Name = "Renamed" }).Value.Graph.ById[0].Name.ShouldBe("Renamed");
        graph.Update(998, new TagDraft { Name = "Renamed" }).IsError.ShouldBeFalse();
    }

    [ Fact ]
    public void UpdatingAnUnknownTagIsRefused()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1) ]);

        graph.Update(404, new TagDraft { Name = "X" }).FirstError.Code.ShouldBe("Tag.NotFound");
        graph.Update(404, new TagDraft { Name = " " }).FirstError.Code.ShouldBe("Tag.NotFound");
        graph.Update(1, new TagDraft { Name = " " }).FirstError.Code.ShouldBe("Tag.NameRequired");
        graph.Update(1, new TagDraft { Name = " ", ParentIds = [ 404 ] }).FirstError.Code.ShouldBe("Tag.NameRequired");
    }

    [ Fact ]
    public void UpdateRefusesAMissingParentAndDropsSelf()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1), Graphs.Tag(2) ]);

        graph.Update(1, new TagDraft { Name = "X", ParentIds = [ 404 ] }).FirstError.Code.ShouldBe("Tag.NotFound");
        graph.Update(1, new TagDraft { Name = "X", ParentIds = [ 1, 2, 2 ] }).Value.Graph.Links.Select(l => (l.ChildId, l.ParentId)).ShouldBe([ (1, 2) ]);
    }
}
