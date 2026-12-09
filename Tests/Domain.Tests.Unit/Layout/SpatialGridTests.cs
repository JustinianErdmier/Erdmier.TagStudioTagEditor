namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Layout;

public sealed class SpatialGridTests
{
    // Every index above after whose box touches the region, as Collect lists them: the whole list, so a duplicate or a wrong order shows.
    private static List<int> Found(SpatialGrid grid, double left, double top, double right, double bottom, int after)
    {
        List<int> found = [];

        grid.Collect(left, top, right, bottom, after, found);

        return found;
    }

    [ Fact ]
    public void FindsTheNextTouchingBoxInOrder()
    {
        SpatialGrid grid = new(10);

        grid.Set(5, 0, 0, 10, 10);
        grid.Set(2, 5, 5, 15, 15);
        grid.Set(9, 100, 100, 110, 110);
        grid.Set(7, 12, 0, 20, 4);

        Found(grid, 0, 0, 12, 12, -1).ShouldBe([ 2, 5, 7 ]);
        Found(grid, 0, 0, 12, 12, 2).ShouldBe([ 5, 7 ]);
        Found(grid, 0, 0, 12, 12, 5).ShouldBe([ 7 ]);
        Found(grid, 0, 0, 12, 12, 7).ShouldBeEmpty();
        Found(grid, 95, 95, 105, 105, -1).ShouldBe([ 9 ]);
    }

    [ Fact ]
    public void BoxesThatOnlyShareAnEdgeTouch()
    {
        SpatialGrid grid = new(10);

        grid.Set(0, 0, 0, 10, 10);

        Found(grid, 10, 0, 20, 10, -1).ShouldBe([ 0 ]);
        Found(grid, 10.5, 0, 20, 10, -1).ShouldBeEmpty();
    }

    [ Fact ]
    public void AMovedBoxIsFoundOnlyInItsNewPlace()
    {
        SpatialGrid grid = new(10);

        grid.Set(3, 0, 0, 5, 5);
        Found(grid, 0, 0, 5, 5, -1).ShouldBe([ 3 ]);

        grid.Set(3, 200, 200, 205, 205);

        Found(grid, 0, 0, 5, 5, -1).ShouldBeEmpty();
        Found(grid, 198, 198, 210, 210, -1).ShouldBe([ 3 ]);
    }

    [ Fact ]
    public void ABoxSpanningSeveralCellsIsFoundOnce()
    {
        SpatialGrid grid = new(10);

        grid.Set(3, 0, 0, 45, 45);

        // Every query that touches it, from any of its cells, finds it once and then finds nothing further.
        Found(grid, 0, 0, 100, 100, -1).ShouldBe([ 3 ]);
        Found(grid, 0, 0, 100, 100, 3).ShouldBeEmpty();
        Found(grid, 40, 40, 41, 41, -1).ShouldBe([ 3 ]);
        Found(grid, 40, 40, 41, 41, 3).ShouldBeEmpty();
    }

    [ Fact ]
    public void NegativeCoordinatesWork()
    {
        SpatialGrid grid = new(10);

        grid.Set(1, -25, -25, -15, -15);
        grid.Set(2, -3, -3, 3, 3);

        Found(grid, -30, -30, -10, -10, -1).ShouldBe([ 1 ]);
        Found(grid, -30, -30, -10, -10, 1).ShouldBeEmpty();
        Found(grid, -1, -1, 1, 1, -1).ShouldBe([ 2 ]);
        Found(grid, 5, 5, 9, 9, -1).ShouldBeEmpty();
    }

    [ Fact ]
    public void MatchesAFullScan()
    {
        Random random = new(1);

        const int count = 500;

        SpatialGrid grid = new(50);
        double[]    left = new double[count];
        double[]    top = new double[count];
        double[]    right = new double[count];
        double[]    bottom = new double[count];

        void Place(int index)
        {
            left[index] = random.NextDouble() * 1000 - 200;
            top[index] = random.NextDouble() * 1000 - 200;
            right[index] = left[index] + random.NextDouble() * 120;
            bottom[index] = top[index] + random.NextDouble() * 120;

            grid.Set(index, left[index], top[index], right[index], bottom[index]);
        }

        for (int index = 0; index < count; index++)
        {
            Place(index);
        }

        for (int round = 0; round < 2000; round++)
        {
            Place(random.Next(count));

            double queryLeft = random.NextDouble() * 1000 - 200;
            double queryTop = random.NextDouble() * 1000 - 200;
            double queryRight = queryLeft + random.NextDouble() * 150;
            double queryBottom = queryTop + random.NextDouble() * 150;
            int    after = random.Next(-1, count);
            List<int> expected = [];

            for (int index = after + 1; index < count; index++)
            {
                if (left[index] <= queryRight && right[index] >= queryLeft && top[index] <= queryBottom && bottom[index] >= queryTop)
                {
                    expected.Add(index);
                }
            }

            Found(grid, queryLeft, queryTop, queryRight, queryBottom, after).ShouldBe(expected);
        }
    }
}
