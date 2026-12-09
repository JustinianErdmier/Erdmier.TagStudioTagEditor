namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Tags;

public sealed class TagGraphTests
{
    [ Fact ]
    public void TagsAndLinksKeepInsertionOrder()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(5), Graphs.Tag(3), Graphs.Tag(9) ], (9, 3), (5, 3));

        graph.Tags.Select(tag => tag.Id).ShouldBe([ 5, 3, 9 ]);
        graph.Links.Select(link => (link.ChildId, link.ParentId)).ShouldBe([ (9, 3), (5, 3) ]);
    }

    [ Fact ]
    public void DuplicateLinksAreDropped()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(3), Graphs.Tag(5), Graphs.Tag(9) ], (9, 3), (5, 3), (9, 3));

        graph.Links.Select(link => (link.ChildId, link.ParentId)).ShouldBe([ (9, 3), (5, 3) ]);
    }

    [ Fact ]
    public void IndexesFollowTheLinks()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(3), Graphs.Tag(5), Graphs.Tag(9) ], (5, 3), (5, 9));

        graph.ParentsOf[5].ShouldBe([ 3, 9 ]);
        graph.ChildrenOf[3].ShouldBe([ 5 ]);
        graph.ParentsOf[404].ShouldBeEmpty();
        graph.ById[9].Name.ShouldBe("T9");
    }

    [ Fact ]
    public void LoopsAreAllowed()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1), Graphs.Tag(2) ], (1, 2), (2, 1));

        graph.Links.Count.ShouldBe(2);
    }

    public static TheoryData<string, string, Tag[], TagLink[]> InvalidGraphs => new()
    {
        { "duplicate id", "tags", [ Graphs.Tag(1), Graphs.Tag(1) ], [] },
        { "negative id", "tags", [ Graphs.Tag(-1) ], [] },
        { "blank name", "tags", [ Graphs.Tag(1, name: "  ") ], [] },
        { "link to a missing parent", "links", [ Graphs.Tag(1) ], [ new TagLink(1, 2) ] },
        { "link from a missing child", "links", [ Graphs.Tag(1) ], [ new TagLink(2, 1) ] },
        { "self link", "links", [ Graphs.Tag(1) ], [ new TagLink(1, 1) ] },
        { "disambiguation that is not a parent", "tags", [ Graphs.Tag(1, disambiguation: 2), Graphs.Tag(2) ], [] }
    };

    [ Theory ]
    [ MemberData(nameof(InvalidGraphs)) ]
    public void InvalidGraphsThrow(string cause, string paramName, Tag[] tags, TagLink[] links)
    {
        ArgumentException exception = Should.Throw<ArgumentException>(() => TagGraph.From(tags, links), cause);

        exception.ParamName.ShouldBe(paramName, cause);
    }

    [ Fact ]
    public void StaleExclusionsAreKept()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1, excludes: 404) ]);

        graph.ById[1].ExclusionIds.ShouldBe([ 404 ]);
    }

    [ Fact ]
    public void DuplicateExclusionsAreDroppedInOrder()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1, excludes: [ 7, 4, 7 ]) ]);

        graph.ById[1].ExclusionIds.ShouldBe([ 7, 4 ]);
    }

    [ Fact ]
    public void TextIsTrimmedAndEmptyAliasesDropped()
    {
        Tag tag = new() { Id = 1, Name = " A ", Shorthand = " b ", Aliases = [ " x ", "  " ] };

        Tag built = TagGraph.From([ tag ], []).ById[1];

        built.Name.ShouldBe("A");
        built.Shorthand.ShouldBe("b");
        built.Aliases.ShouldBe([ "x" ]);
    }

    [ Fact ]
    public void TheGraphCopiesItsInputs()
    {
        List<string> aliases = [ "x" ];
        List<int> exclusions = [ 7 ];
        List<Tag> tags = [ new() { Id = 1, Name = "A", Aliases = aliases, ExclusionIds = exclusions }, Graphs.Tag(2) ];
        List<TagLink> links = [ new(1, 2) ];

        TagGraph graph = TagGraph.From(tags, links);

        tags.Clear();
        links.Clear();
        aliases.Clear();
        exclusions.Clear();

        graph.Tags.Count.ShouldBe(2);
        graph.Links.Count.ShouldBe(1);
        graph.ById[1].Aliases.ShouldBe([ "x" ]);
        graph.ById[1].ExclusionIds.ShouldBe([ 7 ]);
    }

    [ Theory ]
    [ InlineData(0, true) ]
    [ InlineData(998, true) ]
    [ InlineData(999, false) ]
    [ InlineData(1000, false) ]
    public void BuiltInIdsEndAt998(int id, bool expected)
    {
        Graphs.Tag(id).IsBuiltIn.ShouldBe(expected);
    }

    [ Fact ]
    public void DisplayNameIsTheNameWithoutADisambiguatingParent()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1) ]);

        graph.DisplayName(graph.ById[1]).ShouldBe("T1");
    }

    [ Fact ]
    public void DisplayNamePrefersTheParentsShorthand()
    {
        Tag parent = new() { Id = 1, Name = "Five Nights at Freddy's", Shorthand = "FNAF" };
        Tag child = Graphs.Tag(2, name: "Freddy", disambiguation: 1);
        TagGraph withShorthand = TagGraph.From([ parent, child ], [ new TagLink(2, 1) ]);

        withShorthand.DisplayName(withShorthand.ById[2]).ShouldBe("Freddy (FNAF)");

        TagGraph withoutShorthand = TagGraph.From([ parent with { Shorthand = "" }, child ], [ new TagLink(2, 1) ]);

        withoutShorthand.DisplayName(withoutShorthand.ById[2]).ShouldBe("Freddy (Five Nights at Freddy's)");
    }

    [ Fact ]
    public void TagZeroCanDisambiguate()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(0, name: "Archived"), Graphs.Tag(1, disambiguation: 0) ], (1, 0));

        graph.DisplayName(graph.ById[1]).ShouldBe("T1 (Archived)");
    }

    [ Fact ]
    public void EmptyHasNoTags()
    {
        TagGraph.Empty.Tags.ShouldBeEmpty();
        TagGraph.Empty.Links.ShouldBeEmpty();
    }
}
