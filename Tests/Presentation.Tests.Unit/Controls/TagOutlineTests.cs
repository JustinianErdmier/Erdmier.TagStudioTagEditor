namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Controls;

public sealed class TagOutlineTests
{
    private static readonly NodeSize Size = new(100, 30);
    private static readonly Point2   Centre = new(0, 0);

    [ Fact ]
    public void ACornerPointIsOutsideAPillAndInsideACategory()
    {
        Point2 corner = new(49, 14);

        TagOutline.Contains(corner, Centre, Size, Size.Height / 2, 1).ShouldBeFalse();
        TagOutline.Contains(corner, Centre, Size, TagOutline.CategoryCorner, 1).ShouldBeTrue();
    }

    [ Fact ]
    public void TheEdgeIsInside()
    {
        TagOutline.Contains(new Point2(49.9, 0), Centre, Size, 15, 0).ShouldBeTrue();
    }

    [ Fact ]
    public void TheMarginGrowsTheOutline()
    {
        TagOutline.Contains(new Point2(50.5, 0), Centre, Size, 15, 0).ShouldBeFalse();
        TagOutline.Contains(new Point2(50.5, 0), Centre, Size, 15, 1).ShouldBeTrue();
    }

    [ Fact ]
    public void CornerIsFiveForACategoryAndHalfTheHeightOtherwise()
    {
        TagOutline.CornerOf(new Tag { Id = 1, Name = "A", IsCategory = true }, Size).ShouldBe(5);
        TagOutline.CornerOf(new Tag { Id = 2, Name = "B" }, Size).ShouldBe(15);
    }
}
