namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Layout;

public sealed class RecentTagsTests
{
    private const int TagCount = 10;

    private readonly double[] _x = Enumerable.Range(0, TagCount).Select(index => index * 200.0).ToArray();
    private readonly double[] _y = new double[TagCount];
    private readonly double[] _halfWidth = Enumerable.Repeat(25.0, TagCount).ToArray();
    private readonly double[] _halfHeight = Enumerable.Repeat(15.0, TagCount).ToArray();
    private readonly MovedTags _moved = new(TagCount);
    private readonly RecentTags _recent;

    public RecentTagsTests()
    {
        _recent = new RecentTags(_x, _y, _halfWidth, _halfHeight, _moved.WordCount);
    }

    private List<int> Tags() => Enumerable.Range(0, _recent.Count).Select(_recent.TagAt).ToList();

    [ Fact ]
    public void BeginHoldsTheTagsMovedSinceTheLastTime()
    {
        _moved.Mark(7);
        _moved.Mark(2);
        _moved.Mark(5);

        _recent.Begin(_moved, true);

        Tags().ShouldBe([ 2, 5, 7 ]);
        _recent.Contains(5).ShouldBeTrue();
        _recent.Contains(4).ShouldBeFalse();

        // The set was taken, so the next time starts empty.
        _recent.Begin(_moved, true);

        _recent.Count.ShouldBe(0);
    }

    [ Fact ]
    public void AMovedTagIsAddedInIndexOrder()
    {
        _moved.Mark(2);
        _moved.Mark(8);
        _recent.Begin(_moved, true);

        _recent.Moved(5);
        _recent.Moved(0);
        _recent.Moved(9);
        _recent.Moved(5);

        Tags().ShouldBe([ 0, 2, 5, 8, 9 ]);
        _recent.Contains(0).ShouldBeTrue();
    }

    [ Fact ]
    public void FirstAfterFindsTheNextTagAbove()
    {
        _moved.Mark(2);
        _moved.Mark(5);
        _recent.Begin(_moved, true);

        _recent.FirstAfter(1).ShouldBe(0);
        _recent.FirstAfter(2).ShouldBe(1);
        _recent.FirstAfter(4).ShouldBe(1);
        _recent.FirstAfter(5).ShouldBe(2);
        _recent.FirstAfter(9).ShouldBe(_recent.Count);
    }

    [ Fact ]
    public void NextNearSkipsTagsTooFarAwayAndSeesAMovedCopy()
    {
        for (int tag = 0; tag < TagCount; tag++)
        {
            _moved.Mark(tag);
        }

        _recent.Begin(_moved, true);

        // Tag 3 is at 600, 0, and the others are at least 200 away, which is further than 25 + 25 + 60.
        _recent.NextNear(_recent.FirstAfter(3), 3, 60).ShouldBe(_recent.Count);

        _x[5] = 680;
        _recent.Moved(5);

        _recent.TagAt(_recent.NextNear(_recent.FirstAfter(3), 3, 60)).ShouldBe(5);
    }
}
