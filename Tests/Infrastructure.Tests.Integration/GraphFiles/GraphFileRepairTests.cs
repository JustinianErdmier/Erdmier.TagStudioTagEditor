namespace Erdmier.TagStudioTagEditor.Infrastructure.Tests.Integration.GraphFiles;

public sealed class GraphFileRepairTests
{
    private static GraphRepair Repair(GraphRepairKind kind, string? subject = null) => new(kind, subject);

    [ Fact ]
    public async Task TagsWithoutAValidIdAreSkipped()
    {
        string tags = string.Join(",",
                                  "{\"name\":\"A\"}",
                                  GraphJson.Tag("-1", "B"),
                                  GraphJson.Tag("1.5", "C"),
                                  GraphJson.Tag("\"7\"", "D"),
                                  GraphJson.Tag("2147483648", "E"),
                                  GraphJson.Tag("1e-30", "F"),
                                  "null",
                                  GraphJson.Tag("1", "Kept"));

        OpenedGraph opened = (await GraphJson.ReadAsync(GraphJson.File(tags))).Value;

        opened.Repairs.ShouldBe([ Repair(GraphRepairKind.TagWithoutId) ]);
        opened.Document.Graph.Tags.Select(tag => tag.Name).ShouldBe([ "Kept" ]);
    }

    [ Fact ]
    public async Task TagsWithoutANameAreSkipped()
    {
        string tags = string.Join(",",
                                  "{\"id\":1,\"name\":\"\"}",
                                  "{\"id\":2,\"name\":\"  \"}",
                                  "{\"id\":3,\"name\":5}",
                                  "{\"id\":4}",
                                  GraphJson.Tag("9", "Kept"));

        OpenedGraph opened = (await GraphJson.ReadAsync(GraphJson.File(tags))).Value;

        opened.Repairs.ShouldBe([
            Repair(GraphRepairKind.TagWithoutName, "1"),
            Repair(GraphRepairKind.TagWithoutName, "2"),
            Repair(GraphRepairKind.TagWithoutName, "3"),
            Repair(GraphRepairKind.TagWithoutName, "4")
        ]);
        opened.Document.Graph.Tags.Count.ShouldBe(1);
    }

    [ Fact ]
    public async Task ANamelessTagDoesNotClaimItsId()
    {
        ErrorOr<OpenedGraph> namelessFirst = await GraphJson.ReadAsync(GraphJson.File($"{{\"id\":7}},{GraphJson.Tag("7", "A")}"));
        ErrorOr<OpenedGraph> namedFirst    = await GraphJson.ReadAsync(GraphJson.File($"{GraphJson.Tag("7", "A")},{{\"id\":7}}"));

        namelessFirst.IsError.ShouldBeFalse();
        namedFirst.FirstError.Code.ShouldBe("GraphFile.DuplicateId");
    }

    [ Fact ]
    public async Task LinksToMissingTagsAreSkipped()
    {
        string edges = string.Join(",",
                                   "{\"to\":1}",
                                   "{\"from\":1}",
                                   GraphJson.Edge("1", "99"),
                                   GraphJson.Edge("99", "1"),
                                   GraphJson.Edge("\"1\"", "2"),
                                   GraphJson.Edge("1", "6"),
                                   GraphJson.Edge("6", "1"),
                                   "null");
        string tags = $"{GraphJson.Tag("1", "A")},{GraphJson.Tag("2", "B")},{{\"id\":6}}";

        OpenedGraph opened = (await GraphJson.ReadAsync(GraphJson.File(tags, edges))).Value;

        opened.Repairs.ShouldBe([ Repair(GraphRepairKind.TagWithoutName, "6"), Repair(GraphRepairKind.LinkToMissingTag) ]);
        opened.Document.Graph.Links.ShouldBeEmpty();
    }

    [ Fact ]
    public async Task SelfLinksAreSkipped()
    {
        string tags  = GraphJson.Tag("1", "A");
        string edges = $"{GraphJson.Edge("1", "1")},{GraphJson.Edge("5", "5")}";

        OpenedGraph opened = (await GraphJson.ReadAsync(GraphJson.File(tags, edges))).Value;

        opened.Repairs.ShouldBe([ Repair(GraphRepairKind.SelfLink), Repair(GraphRepairKind.LinkToMissingTag) ]);
        opened.Document.Graph.Links.ShouldBeEmpty();
    }

    [ Fact ]
    public async Task DuplicateLinksAreDroppedSilently()
    {
        string tags  = $"{GraphJson.Tag("1", "A")},{GraphJson.Tag("2", "B")}";
        string edges = $"{GraphJson.Edge("1", "2")},{GraphJson.Edge("1", "2")}";

        OpenedGraph opened = (await GraphJson.ReadAsync(GraphJson.File(tags, edges))).Value;

        opened.Repairs.ShouldBeEmpty();
        opened.Document.Graph.Links.ShouldBe([ new TagLink(1, 2) ]);
    }

    [ Fact ]
    public async Task DisambiguationThatIsNotAParentIsCleared()
    {
        string tags = string.Join(",",
                                  GraphJson.Tag("1", "Child", "\"disambiguationId\":2"),
                                  GraphJson.Tag("2", "Parent"),
                                  GraphJson.Tag("3", "SelfLinked", "\"disambiguationId\":3"),
                                  GraphJson.Tag("5", "Dangling", "\"disambiguationId\":99"),
                                  GraphJson.Tag("4", "Stringy", "\"disambiguationId\":\"x\""));
        string edges = $"{GraphJson.Edge("3", "3")},{GraphJson.Edge("5", "99")}";

        OpenedGraph opened = (await GraphJson.ReadAsync(GraphJson.File(tags, edges))).Value;

        opened.Repairs.ShouldBe([
            Repair(GraphRepairKind.SelfLink),
            Repair(GraphRepairKind.LinkToMissingTag),
            Repair(GraphRepairKind.DisambiguationCleared, "Child"),
            Repair(GraphRepairKind.DisambiguationCleared, "SelfLinked"),
            Repair(GraphRepairKind.DisambiguationCleared, "Dangling")
        ]);
        opened.Document.Graph.Tags.ShouldAllBe(tag => tag.DisambiguationId == null);
    }

    [ Fact ]
    public async Task AParentDisambiguationIsKept()
    {
        string tags = $"{GraphJson.Tag("1", "Child", "\"disambiguationId\":2")},{GraphJson.Tag("2", "Parent")}";

        OpenedGraph opened = (await GraphJson.ReadAsync(GraphJson.File(tags, GraphJson.Edge("1", "2")))).Value;

        opened.Repairs.ShouldBeEmpty();
        opened.Document.Graph.Tags[ 0 ].DisambiguationId.ShouldBe(2);
    }

    [ Fact ]
    public async Task BadExclusionsAndAliasesAreDroppedSilently()
    {
        string tag = GraphJson.Tag("1", "A", "\"exclusionIds\":[3,\"4\",1.5],\"aliases\":[\"a\",5,\" \"]");

        OpenedGraph opened = (await GraphJson.ReadAsync(GraphJson.File(tag))).Value;

        opened.Repairs.ShouldBeEmpty();
        opened.Document.Graph.Tags[ 0 ].ExclusionIds.ShouldBe([ 3 ]);
        opened.Document.Graph.Tags[ 0 ].Aliases.ShouldBe([ "a" ]);
    }

    [ Fact ]
    public async Task WronglyTypedFieldsDoNotRefuseTheFile()
    {
        string tag = GraphJson.Tag("1", "A", "\"shorthand\":5,\"aliases\":\"a\",\"isCategory\":\"yes\",\"isHidden\":1,\"exclusionIds\":{}");
        string json = GraphJson.File(tag).Replace("]}", "],\"edges\":7}");

        OpenedGraph opened = (await GraphJson.ReadAsync(json)).Value;

        opened.Repairs.ShouldBeEmpty();
        Tag only = opened.Document.Graph.Tags.ShouldHaveSingleItem();
        only.Shorthand.ShouldBe("");
        only.Aliases.ShouldBeEmpty();
        only.IsCategory.ShouldBeFalse();
        only.IsHidden.ShouldBeFalse();
        only.ExclusionIds.ShouldBeEmpty();
        only.DisambiguationId.ShouldBeNull();
        opened.Document.Graph.Links.ShouldBeEmpty();
    }

    [ Fact ]
    public async Task RepairsComeInOrderAndOnce()
    {
        string tags = string.Join(",",
                                  "{\"name\":\"X\"}",
                                  "{\"id\":2}",
                                  GraphJson.Tag("3", "Child", "\"disambiguationId\":4"),
                                  GraphJson.Tag("4", "Parent"),
                                  "{\"name\":\"Y\"}",
                                  "{\"id\":2}");
        string edges = string.Join(",",
                                   GraphJson.Edge("3", "9"),
                                   GraphJson.Edge("3", "3"),
                                   GraphJson.Edge("3", "8"),
                                   GraphJson.Edge("4", "4"));

        OpenedGraph opened = (await GraphJson.ReadAsync(GraphJson.File(tags, edges))).Value;

        opened.Repairs.ShouldBe([
            Repair(GraphRepairKind.TagWithoutId),
            Repair(GraphRepairKind.TagWithoutName, "2"),
            Repair(GraphRepairKind.LinkToMissingTag),
            Repair(GraphRepairKind.SelfLink),
            Repair(GraphRepairKind.DisambiguationCleared, "Child")
        ]);
    }
}
