namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Layout;

public sealed class LayoutSignatureTests
{
    // 1000 is a category with the children 1001 and 1003; 1002 is a child of 1001.
    private static TagGraph Base() => Graphs.Of(
        [ Graphs.Tag(1000, "Alpha", true), Graphs.Tag(1001, "Beta"), Graphs.Tag(1002, "Gamma"), Graphs.Tag(1003, "Delta") ],
        (1001, 1000), (1002, 1001), (1003, 1000));

    private static Dictionary<int, NodeSize> SizesOf(TagGraph graph, int tagId = -1, double width = 0)
    {
        Dictionary<int, NodeSize> sizes = LayoutSamples.Sizes(graph).ToDictionary(pair => pair.Key, pair => pair.Value);

        if (tagId >= 0)
        {
            sizes[tagId] = new NodeSize(width, 30);
        }

        return sizes;
    }

    private static LayoutSignature Sign(TagGraph graph, LayoutKind kind, int tagId = -1, double width = 0) =>
        LayoutSignature.Of(graph, SizesOf(graph, tagId, width), kind);

    [ Fact ]
    public void TheSameGraphGivesTheSameSignature()
    {
        foreach (LayoutKind kind in LayoutKind.List)
        {
            Sign(Base(), kind).ShouldBe(Sign(Base(), kind));
        }
    }

    [ Fact ]
    public void ADifferentWidthChangesItForEveryKind()
    {
        foreach (LayoutKind kind in LayoutKind.List)
        {
            Sign(Base(), kind, 1001, 80).ShouldNotBe(Sign(Base(), kind, 1001, 120));
        }
    }

    [ Fact ]
    public void WidthsCompareRoundedAwayFromZero()
    {
        foreach (LayoutKind kind in LayoutKind.List)
        {
            // 56.5 rounds to 57 and so does 57.4; 56.4 rounds to 56.
            Sign(Base(), kind, 1001, 56.5).ShouldBe(Sign(Base(), kind, 1001, 57.4));
            Sign(Base(), kind, 1001, 56.5).ShouldNotBe(Sign(Base(), kind, 1001, 56.4));
        }
    }

    [ Fact ]
    public void ARenameToAnotherNameOfTheSameRoundedWidthChangesNothing()
    {
        // "Beta" and "Zeta" are the same length, so the fixture's width rule gives them the same width.
        TagGraph renamed = GraphEdits.Rename(Base(), 1001, "Zeta");

        renamed.Tags.ShouldNotBe(Base().Tags);

        foreach (LayoutKind kind in LayoutKind.List)
        {
            LayoutSignature.Of(renamed, LayoutSamples.Sizes(renamed), kind).ShouldBe(LayoutSignature.Of(Base(), LayoutSamples.Sizes(Base()), kind));
        }
    }

    [ Fact ]
    public void ARenameThatChangesTheWidthChangesItForEveryKind()
    {
        TagGraph renamed = GraphEdits.Rename(Base(), 1001, "Beta and more");

        foreach (LayoutKind kind in LayoutKind.List)
        {
            LayoutSignature.Of(renamed, LayoutSamples.Sizes(renamed), kind).ShouldNotBe(LayoutSignature.Of(Base(), LayoutSamples.Sizes(Base()), kind));
        }
    }

    [ Fact ]
    public void ANewTagChangesItForEveryKind()
    {
        TagGraph more = GraphEdits.AddChild(Base(), 1000, "Epsilon");

        foreach (LayoutKind kind in LayoutKind.List)
        {
            Sign(more, kind).ShouldNotBe(Sign(Base(), kind));
        }
    }

    [ Fact ]
    public void ADeletedTagChangesItForEveryKind()
    {
        TagGraph fewer = GraphEdits.Delete(Graphs.Of([ Graphs.Tag(1000), Graphs.Tag(1001), Graphs.Tag(1002) ], (1001, 1000)), 1002);
        TagGraph before = Graphs.Of([ Graphs.Tag(1000), Graphs.Tag(1001), Graphs.Tag(1002) ], (1001, 1000));

        foreach (LayoutKind kind in LayoutKind.List)
        {
            Sign(fewer, kind).ShouldNotBe(Sign(before, kind));
        }
    }

    [ Fact ]
    public void ANewLinkChangesItForEveryKind()
    {
        TagGraph more = Graphs.Of(Base().Tags.ToArray(), (1001, 1000), (1002, 1001), (1003, 1000), (1003, 1001));

        foreach (LayoutKind kind in LayoutKind.List)
        {
            Sign(more, kind).ShouldNotBe(Sign(Base(), kind));
        }
    }

    [ Fact ]
    public void ARemovedLinkChangesItForEveryKind()
    {
        TagGraph fewer = Graphs.Of(Base().Tags.ToArray(), (1001, 1000), (1002, 1001));

        foreach (LayoutKind kind in LayoutKind.List)
        {
            Sign(fewer, kind).ShouldNotBe(Sign(Base(), kind));
        }
    }

    [ Fact ]
    public void IsCategoryChangesItForForceDirectedOnly()
    {
        TagGraph changed = GraphEdits.SetCategory(Base(), 1000, false);

        Sign(changed, LayoutKind.ForceDirected).ShouldNotBe(Sign(Base(), LayoutKind.ForceDirected));
        Sign(changed, LayoutKind.Hierarchical).ShouldBe(Sign(Base(), LayoutKind.Hierarchical));
        Sign(changed, LayoutKind.Circular).ShouldBe(Sign(Base(), LayoutKind.Circular));
    }

    [ Fact ]
    public void AnAddedExclusionChangesItForForceDirectedOnly()
    {
        // 1001 would show under the category 1000; excluding it moves that to the opted-out set.
        TagGraph changed = GraphEdits.Update(Base(), 1001, draft => draft with { ExclusionIds = [ 1000 ] });

        Sign(changed, LayoutKind.ForceDirected).ShouldNotBe(Sign(Base(), LayoutKind.ForceDirected));
        Sign(changed, LayoutKind.Hierarchical).ShouldBe(Sign(Base(), LayoutKind.Hierarchical));
        Sign(changed, LayoutKind.Circular).ShouldBe(Sign(Base(), LayoutKind.Circular));
    }

    [ Fact ]
    public void AnAliasAndIsHiddenNeverChangeIt()
    {
        TagGraph aliased = GraphEdits.Update(Base(), 1001, draft => draft with { Aliases = [ "Another name" ] });
        TagGraph hidden = GraphEdits.Update(Base(), 1001, draft => draft with { IsHidden = true });

        foreach (LayoutKind kind in LayoutKind.List)
        {
            Sign(aliased, kind).ShouldBe(Sign(Base(), kind));
            Sign(hidden, kind).ShouldBe(Sign(Base(), kind));
        }
    }

    [ Fact ]
    public void TheOrderOfTagsAndLinksNeverChangesIt()
    {
        TagGraph shuffled = Graphs.Of(Base().Tags.Reverse().ToArray(), (1003, 1000), (1002, 1001), (1001, 1000));

        foreach (LayoutKind kind in LayoutKind.List)
        {
            Sign(shuffled, kind).ShouldBe(Sign(Base(), kind));
        }
    }
}
