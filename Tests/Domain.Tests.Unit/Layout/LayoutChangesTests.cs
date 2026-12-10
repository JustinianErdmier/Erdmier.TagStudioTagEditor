namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Layout;

public sealed class LayoutChangesTests
{
    // 1000 has the children 1001 and 1002; 1001 has 1003 and 1004; 1003 has 1005; 1002 has 1006.
    private static TagGraph Base() => Graphs.Of(
        [
            Graphs.Tag(1000, "Root"), Graphs.Tag(1001, "A"), Graphs.Tag(1002, "B"), Graphs.Tag(1003, "A one"),
            Graphs.Tag(1004, "A two"), Graphs.Tag(1005, "A one x"), Graphs.Tag(1006, "Far")
        ],
        (1001, 1000), (1002, 1000), (1003, 1001), (1004, 1001), (1005, 1003), (1006, 1002));

    private static IReadOnlySet<int> Affected(TagGraph before, TagGraph after) =>
        LayoutChanges.Affected(before, LayoutSamples.Sizes(before), after, LayoutSamples.Sizes(after));

    [ Fact ]
    public void NoEditAffectsNothing()
    {
        Affected(Base(), Base()).ShouldBeEmpty();
    }

    [ Fact ]
    public void AnAliasOrARenameThatKeepsTheWidthAffectsNothing()
    {
        // "A" and "B" give the same width, which is the least, 50 px.
        TagGraph after = GraphEdits.Update(GraphEdits.Rename(Base(), 1001, "B"), 1001, draft => draft with { Aliases = [ "Other" ] });

        Affected(Base(), after).ShouldBeEmpty();
    }

    [ Fact ]
    public void ARenameAffectsTheTagAndItsDirectNeighboursOnly()
    {
        TagGraph after = GraphEdits.Rename(Base(), 1001, "A much longer name");

        Affected(Base(), after).ShouldBe([ 1000, 1001, 1003, 1004 ], ignoreOrder: true);
    }

    [ Fact ]
    public void ANewChildAffectsItItsParentAndTheParentsNeighbours()
    {
        TagGraph after = GraphEdits.AddChild(Base(), 1001, "New tag");

        // 1007 is the new tag; 1001's neighbours are 1000, 1003, 1004 and the new tag, and nobody else's.
        Affected(Base(), after).ShouldBe([ 1007, 1001, 1000, 1003, 1004 ], ignoreOrder: true);
    }

    [ Fact ]
    public void ADeletionAffectsTheFormerNeighboursAndTheirsButNotTheDeletedTag()
    {
        TagGraph after = GraphEdits.Delete(Base(), 1003);

        // 1001 lost a child and 1005 lost its parent; 1001 has 1000 and 1004 beside it, and 1005 has none left.
        Affected(Base(), after).ShouldBe([ 1001, 1005, 1000, 1004 ], ignoreOrder: true);
    }

    [ Fact ]
    public void AnIsCategoryChangeAffectsEveryTagWhoseCategoriesChangedAndTheirNeighbours()
    {
        TagGraph after = GraphEdits.SetCategory(Base(), 1001, true);

        // 1001 shows under itself now, and so do its descendants 1003, 1004 and 1005; 1000 is the neighbour of 1001, and 1002 and 1006 are further off.
        Affected(Base(), after).ShouldBe([ 1000, 1001, 1003, 1004, 1005 ], ignoreOrder: true);
    }
}
