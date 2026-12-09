namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Layout;

public sealed class SpatialGridTests
{
    // The lowest index above fter whose box touches the region; -1 for none.
    private static int Next(SpatialGrid grid, double left, double top, double right, double bottom, int after)
    {
        List<int> found = [];

        grid.Collect(left, top, right, bottom, after, found);

        return found.Count == 0 ? -1 : found[0];
    }

    [ Fact ]
    public void FindsTheNextTouchingBoxInOrder()
    {
        SpatialGrid grid = new(10);

        grid.Set(5, 0, 0, 10, 10);
        grid.Set(2, 5, 5, 15, 15);
        grid.Set(9, 100, 100, 110, 110);
        grid.Set(7, 12, 0, 20, 4);

        Next(grid, 0, 0, 12, 12, -1).ShouldBe(2);
        Next(grid, 0, 0, 12, 12, 2).ShouldBe(5);
        Next(grid, 0, 0, 12, 12, 5).ShouldBe(7);
        Next(grid, 0, 0, 12, 12, 7).ShouldBe(-1);
        Next(grid, 95, 95, 105, 105, -1).ShouldBe(9);
    }

    [ Fact ]
    public void BoxesThatOnlyShareAnEdgeTouch()
    {
        SpatialGrid grid = new(10);

        grid.Set(0, 0, 0, 10, 10);

        Next(grid, 10, 0, 20, 10, -1).ShouldBe(0);
        Next(grid, 10.5, 0, 20, 10, -1).ShouldBe(-1);
    }

    [ Fact ]
    public void AMovedBoxIsFoundOnlyInItsNewPlace()
    {
        SpatialGrid grid = new(10);

        grid.Set(3, 0, 0, 5, 5);
        Next(grid, 0, 0, 5, 5, -1).ShouldBe(3);

        grid.Set(3, 200, 200, 205, 205);

        Next(grid, 0, 0, 5, 5, -1).ShouldBe(-1);
        Next(grid, 198, 198, 210, 210, -1).ShouldBe(3);
    }

    [ Fact ]
    public void ABoxSpanningSeveralCellsIsFoundOnce()
    {
        SpatialGrid grid = new(10);

        grid.Set(3, 0, 0, 45, 45);

        // Every query that touches it, from any of its cells, finds it once and then finds nothing further.
        Next(grid, 0, 0, 100, 100, -1).ShouldBe(3);
        Next(grid, 0, 0, 100, 100, 3).ShouldBe(-1);
        Next(grid, 40, 40, 41, 41, -1).ShouldBe(3);
        Next(grid, 40, 40, 41, 41, 3).ShouldBe(-1);
    }

    [ Fact ]
    public void NegativeCoordinatesWork()
    {
        SpatialGrid grid = new(10);

        grid.Set(1, -25, -25, -15, -15);
        grid.Set(2, -3, -3, 3, 3);

        Next(grid, -30, -30, -10, -10, -1).ShouldBe(1);
        Next(grid, -30, -30, -10, -10, 1).ShouldBe(-1);
        Next(grid, -1, -1, 1, 1, -1).ShouldBe(2);
        Next(grid, 5, 5, 9, 9, -1).ShouldBe(-1);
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
            int    expected = -1;

            for (int index = after + 1; index < count; index++)
            {
                if (left[index] <= queryRight && right[index] >= queryLeft && top[index] <= queryBottom && bottom[index] >= queryTop)
                {
                    expected = index;

                    break;
                }
            }

            Next(grid, queryLeft, queryTop, queryRight, queryBottom, after).ShouldBe(expected);
        }
    }
}
