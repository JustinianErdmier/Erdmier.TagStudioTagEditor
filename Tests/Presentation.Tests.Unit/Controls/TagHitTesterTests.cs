namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Controls;

public sealed class TagHitTesterTests
{
    [ Fact ]
    public void FindsTheTagUnderThePoint()
    {
        TagHitTester tester = new(SceneFactory.Create(new Dictionary<int, Point2> { [ 1 ] = new(0, 0), [ 2 ] = new(300, 0) }));

        tester.TagAt(new Point2(290, 5)).ShouldBe(2);
        tester.TagAt(new Point2(-10, 0)).ShouldBe(1);
    }

    [ Fact ]
    public void MissesARoundedCorner()
    {
        TagHitTester pills = new(SceneFactory.Create(new Dictionary<int, Point2> { [ 1 ] = new(0, 0) }));
        TagHitTester categories = new(SceneFactory.Create(new Dictionary<int, Point2> { [ 1 ] = new(0, 0) }, categories: [ 1 ]));

        pills.TagAt(new Point2(48.5, 13.5)).ShouldBeNull();
        categories.TagAt(new Point2(48.5, 13.5)).ShouldBe(1);
    }

    [ Fact ]
    public void TheTopmostTagWins()
    {
        TagHitTester tester = new(SceneFactory.Create(new Dictionary<int, Point2> { [ 1 ] = new(0, 0), [ 2 ] = new(30, 0) }));

        tester.TagAt(new Point2(15, 0)).ShouldBe(2);
    }

    [ Fact ]
    public void EmptySpaceHasNoTag()
    {
        TagHitTester tester = new(SceneFactory.Create(new Dictionary<int, Point2> { [ 1 ] = new(0, 0) }));

        tester.TagAt(new Point2(500, 500)).ShouldBeNull();
    }

    [ Fact ]
    public void ATagWithNoPositionIsNeverHit()
    {
        TagHitTester tester = new(SceneFactory.Create(new Dictionary<int, Point2> { [ 1 ] = new(0, 0) }, tagIds: [ 1, 2 ]));

        tester.TagAt(new Point2(0, 0)).ShouldBe(1);
        tester.TagAt(new Point2(5000, 5000)).ShouldBeNull();
    }
}
