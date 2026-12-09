namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Layout;

public sealed class OverlapPassTests
{
    private const double OverlapShare = 0.52;
    private const double SettleTolerance = 0.01;

    // On both sides of one and two words of 64 bits.
    public static TheoryData<int> Counts => [ 63, 64, 65, 127, 128, 129 ];

    // The prototype's overlap pass, plainly: every pair, in order, against the positions they have at that moment.
    private static bool PlainPass(double[] x, double[] y, double[] w, double[] h, HashSet<(int, int)> linked, bool settle)
    {
        double tolerance = settle ? SettleTolerance : 0;
        bool   moved = false;

        for (int i = 0; i < x.Length; i++)
        {
            for (int j = i + 1; j < x.Length; j++)
            {
                double dx = x[ i ] - x[ j ];
                double dy = y[ i ] - y[ j ];
                double pad = linked.Contains((i, j)) || linked.Contains((j, i)) ? LayoutRules.LinkedGap : LayoutRules.TagGap;
                double ox = w[ i ] / 2 + w[ j ] / 2 + pad - Math.Abs(dx);
                double oy = h[ i ] / 2 + h[ j ] / 2 + pad - Math.Abs(dy);

                if (!(ox > tolerance && oy > tolerance))
                {
                    continue;
                }

                moved = true;

                if (ox < oy)
                {
                    double s = dx >= 0 ? 1 : -1;
                    double share = settle ? ox / 2 + SettleTolerance : ox * OverlapShare;

                    x[ i ] += s * share;
                    x[ j ] -= s * share;
                }
                else
                {
                    double s = dy >= 0 ? 1 : -1;
                    double share = settle ? oy / 2 + SettleTolerance : oy * OverlapShare;

                    y[ i ] += s * share;
                    y[ j ] -= s * share;
                }
            }
        }

        return moved;
    }

    [ Theory ]
    [ MemberData(nameof(Counts)) ]
    public void ThePassMatchesAPlainPassBitForBitWhileTagsDriftPastTheirAnchors(int count)
    {
        Random random = new(count);

        double[] x = new double[ count ];
        double[] y = new double[ count ];
        double[] w = new double[ count ];
        double[] h = new double[ count ];

        for (int i = 0; i < count; i++)
        {
            x[ i ] = 100 + random.NextDouble() * 500;
            y[ i ] = 100 + random.NextDouble() * 300;
            w[ i ] = 50 + 15 * random.Next(7);
            h[ i ] = 30;
        }

        HashSet<(int, int)> linked = [];

        while (linked.Count < count * 2)
        {
            int child = random.Next(1, count);

            linked.Add((child, random.Next(child)));
        }

        (int Child, int Parent)[] links = linked.Select(pair => (Child: pair.Item1, Parent: pair.Item2)).ToArray();

        double[] ownX = (double[]) x.Clone();
        double[] ownY = (double[]) y.Clone();
        MovedTags moved = new(count);

        OverlapPass pass = new(ownX, ownY, w, h, links.Select(link => link.Child).ToArray(), links.Select(link => link.Parent).ToArray(), moved);

        // Two passes of the iterations, then the settle: its first pass looks at every pair and the others only at those that may have moved.
        for (int round = 0; round < 12; round++)
        {
            bool settle = round >= 2;

            if (round >= 3)
            {
                // Tags are moved between the passes, as line clearing moves them, some of them further than any anchor allows.
                for (int moves = 0; moves < count / 4; moves++)
                {
                    int tag = random.Next(count);
                    double distance = round % 2 == 0 ? 5 : 45;

                    ownX[ tag ] += (random.NextDouble() - 0.5) * distance;
                    ownY[ tag ] += (random.NextDouble() - 0.5) * distance;
                    x[ tag ] = ownX[ tag ];
                    y[ tag ] = ownY[ tag ];
                    moved.Mark(tag);
                }
            }

            bool plainMoved = PlainPass(x, y, w, h, linked, settle);
            bool passMoved = pass.Run(settle, round >= 3);

            passMoved.ShouldBe(plainMoved);

            for (int i = 0; i < count; i++)
            {
                BitConverter.DoubleToInt64Bits(ownX[ i ]).ShouldBe(BitConverter.DoubleToInt64Bits(x[ i ]), $"round {round}, tag {i}, x");
                BitConverter.DoubleToInt64Bits(ownY[ i ]).ShouldBe(BitConverter.DoubleToInt64Bits(y[ i ]), $"round {round}, tag {i}, y");
            }
        }
    }
}
