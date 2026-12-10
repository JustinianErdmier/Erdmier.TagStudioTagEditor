using Erdmier.TagStudioTagEditor.Presentation.Common;

namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Common;

public sealed class DocumentTextTests
{
    public static TheoryData<Error, string> Refusals => new()
    {
        { GraphFileErrors.NotJson, "Couldn't open \"a.json\": This file isn't valid JSON." },
        { GraphFileErrors.WrongFormat, "Couldn't open \"a.json\": This isn't a tag graph file (missing \"format\": \"tagstudio-tag-graph\")." },
        { GraphFileErrors.NewerVersion("2"), "Couldn't open \"a.json\": This file was saved by a newer version (2) of the tag graph." },
        { GraphFileErrors.NewerVersion("unknown"), "Couldn't open \"a.json\": This file was saved by a newer version (unknown) of the tag graph." },
        { GraphFileErrors.NoTags, "Couldn't open \"a.json\": This file has no tag list." },
        { GraphFileErrors.DuplicateId(1006), "Couldn't open \"a.json\": Two tags share the ID 1006." },
        { GraphFileErrors.ReadFailed("sharing violation"), "Couldn't read \"a.json\"." },
        { Error.Failure("Tag.NotFound", "x"), "Couldn't read \"a.json\"." },
        { Error.Failure("Something.Unheard.Of", "x"), "Couldn't read \"a.json\"." }
    };

    [ Theory ]
    [ MemberData(nameof(Refusals)) ]
    public void AnOpenFailureReadsAsItsRow(Error error, string expected)
        => DocumentText.OpenFailed(error, "a.json").ShouldBe(expected);

    [ Fact ]
    public void ARefusalWithoutItsValueStillReads()
    {
        Error bare = Error.Validation(GraphFileErrors.NewerVersion("2").Code, "x");

        DocumentText.OpenFailed(bare, "a.json").ShouldBe("Couldn't open \"a.json\": This file was saved by a newer version (unknown) of the tag graph.");
    }

    [ Fact ]
    public void ASaveFailureCarriesItsReason()
        => DocumentText.SaveFailed(GraphFileErrors.WriteFailed("The disk is full.")).ShouldBe("Couldn't save: The disk is full.");

    public static TheoryData<GraphRepair, string> RepairRows => new()
    {
        { new GraphRepair(GraphRepairKind.TagWithoutId), "skipped a tag without a valid ID" },
        { new GraphRepair(GraphRepairKind.TagWithoutName, "1007"), "skipped tag 1007, which has no name" },
        { new GraphRepair(GraphRepairKind.LinkToMissingTag), "skipped a link to a missing tag" },
        { new GraphRepair(GraphRepairKind.SelfLink), "skipped a tag set as its own parent" },
        { new GraphRepair(GraphRepairKind.DisambiguationCleared, "Mercury"), "cleared Mercury's disambiguation (not one of its parents)" }
    };

    [ Theory ]
    [ MemberData(nameof(RepairRows)) ]
    public void ARepairReadsAsItsRow(GraphRepair repair, string expected)
        => DocumentText.Repairs([ repair ]).ShouldBe("Fixed while opening: " + expected);

    [ Fact ]
    public void RepairsAreJoinedInOrder()
        => DocumentText.Repairs([ new GraphRepair(GraphRepairKind.SelfLink), new GraphRepair(GraphRepairKind.TagWithoutId) ])
                       .ShouldBe("Fixed while opening: skipped a tag set as its own parent; skipped a tag without a valid ID");
}
