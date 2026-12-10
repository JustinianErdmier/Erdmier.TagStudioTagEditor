namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Controls;

public sealed class GraphHighlightTests
{
    private static readonly TagLink OfSelected = new(2, 1);
    private static readonly TagLink OfHovered = new(4, 5);
    private static readonly TagLink OfBoth = new(1, 5);
    private static readonly TagLink OfNeither = new(6, 7);

    private static readonly TagGraph Graph = TagGraph.From(
        Enumerable.Range(1, 7).Select(id => new Tag { Id = id, Name = $"Tag {id}" }),
        [ OfSelected, OfHovered, OfBoth, OfNeither ]);

    [ Fact ]
    public void WithNothingChosenEveryLinkRests()
    {
        GraphHighlight highlight = new(Graph, null, null);

        Graph.Links.ShouldAllBe(link => highlight.StateOf(link) == LinkState.Resting);
    }

    [ Fact ]
    public void TheLinksOfTheSelectedTagAreSelected()
    {
        GraphHighlight highlight = new(Graph, 1, null);

        highlight.StateOf(OfSelected).ShouldBe(LinkState.Selected);
        highlight.StateOf(OfBoth).ShouldBe(LinkState.Selected);
        highlight.StateOf(OfHovered).ShouldBe(LinkState.Faded);
        highlight.StateOf(OfNeither).ShouldBe(LinkState.Faded);
    }

    [ Fact ]
    public void TheLinksOfTheHoveredTagAreHovered()
    {
        GraphHighlight highlight = new(Graph, null, 5);

        highlight.StateOf(OfHovered).ShouldBe(LinkState.Hovered);
        highlight.StateOf(OfBoth).ShouldBe(LinkState.Hovered);
        highlight.StateOf(OfSelected).ShouldBe(LinkState.Faded);
        highlight.StateOf(OfNeither).ShouldBe(LinkState.Faded);
    }

    [ Fact ]
    public void TheSelectedTagsLinkWinsOverTheHoveredOne()
    {
        GraphHighlight highlight = new(Graph, 1, 5);

        highlight.StateOf(OfBoth).ShouldBe(LinkState.Selected);
        highlight.StateOf(OfSelected).ShouldBe(LinkState.Selected);
        highlight.StateOf(OfHovered).ShouldBe(LinkState.Hovered);
        highlight.StateOf(OfNeither).ShouldBe(LinkState.Faded);
    }

    [ Fact ]
    public void AHoveredTagDimsNothing()
    {
        GraphHighlight highlight = new(Graph, null, 5);

        Graph.Tags.ShouldAllBe(tag => !highlight.IsDimmed(tag.Id));
    }

    [ Fact ]
    public void ASelectionDimsTheTagsLinkedToNeitherItNorTheHoveredTag()
    {
        GraphHighlight highlight = new(Graph, 1, 5);

        Graph.Tags.Where(tag => highlight.IsDimmed(tag.Id)).Select(tag => tag.Id).ShouldBe([ 3, 6, 7 ]);
    }

    [ Fact ]
    public void ASelectionAloneDimsTheTagsNotLinkedToIt()
    {
        GraphHighlight highlight = new(Graph, 2, null);

        Graph.Tags.Where(tag => !highlight.IsDimmed(tag.Id)).Select(tag => tag.Id).ShouldBe([ 1, 2 ]);
    }

    [ Fact ]
    public void AMissingTagHighlightsNothing()
    {
        GraphHighlight highlight = new(Graph, 99, 98);

        Graph.Links.ShouldAllBe(link => highlight.StateOf(link) == LinkState.Resting);
        Graph.Tags.ShouldAllBe(tag => !highlight.IsDimmed(tag.Id));
    }

    [ Fact ]
    public void AMissingHoveredTagLeavesTheSelectionAlone()
    {
        GraphHighlight highlight = new(Graph, 1, 98);

        highlight.StateOf(OfSelected).ShouldBe(LinkState.Selected);
        highlight.StateOf(OfHovered).ShouldBe(LinkState.Faded);
        highlight.IsDimmed(6).ShouldBeTrue();
    }
}
