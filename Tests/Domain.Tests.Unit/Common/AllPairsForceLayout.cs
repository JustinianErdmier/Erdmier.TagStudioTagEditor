namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Common;

/// <summary>
/// The Force-Directed layout as the prototype wrote it, fresh or warm: every pair looked at, no scans over packed arrays, groups, line clearing and curved links all on. The
/// referee for the packed-scan version, which must give exactly the same positions. Keep it plain; do not make it faster.
/// </summary>
public static class AllPairsForceLayout
{
    /// <summary>Runs the layout.</summary>
    public static IReadOnlyDictionary<int, Point2> Run(LayoutRequest request)
    {
        IReadOnlyList<Tag> tags = request.Graph.Tags;
        int                count = tags.Count;

        if (count == 0)
        {
            return new Dictionary<int, Point2>();
        }

        double width = LayoutRules.CanvasSide(request.CanvasWidth);
        double height = LayoutRules.CanvasSide(request.CanvasHeight);

        Dictionary<int, int> indexOf = [];

        for (int i = 0; i < count; i++)
        {
            indexOf[tags[i].Id] = i;
        }

        double[] x = new double[count];
        double[] y = new double[count];
        double[] vx = new double[count];
        double[] vy = new double[count];
        double[] w = new double[count];
        double[] h = new double[count];

        // A run is warm when the previous positions hold at least one of the graph's tags. A tag the edit did not affect, and that was placed before, only feels the pull home.
        bool warm = request.Previous is not null && tags.Any(tag => request.Previous.ContainsKey(tag.Id));
        bool[]   anchored = new bool[count];
        double[] homeX = new double[count];
        double[] homeY = new double[count];

        double step = 2 * Math.PI / count;

        for (int i = 0; i < count; i++)
        {
            double angle = step * i;
            double radius = Math.Min(width, height) * 0.35;

            x[i] = width / 2 + radius * Math.Cos(angle);
            y[i] = height / 2 + radius * Math.Sin(angle);
            w[i] = request.Sizes[tags[i].Id].Width;
            h[i] = request.Sizes[tags[i].Id].Height;
        }

        if (warm)
        {
            for (int i = 0; i < count; i++)
            {
                if (request.Previous!.TryGetValue(tags[i].Id, out Point2 was))
                {
                    x[i] = was.X;
                    y[i] = was.Y;

                    if (request.Affected is null || !request.Affected.Contains(tags[i].Id))
                    {
                        anchored[i] = true;
                        homeX[i] = was.X;
                        homeY[i] = was.Y;
                    }

                    continue;
                }

                // New: 70 px below the first linked tag, in link order, that was placed before; otherwise near the centre.
                Point2? neighbour = null;

                foreach (TagLink link in request.Graph.Links)
                {
                    if (link.ChildId != tags[i].Id && link.ParentId != tags[i].Id)
                    {
                        continue;
                    }

                    int other = link.ChildId == tags[i].Id ? link.ParentId : link.ChildId;

                    if (request.Previous.TryGetValue(other, out Point2 placed))
                    {
                        neighbour = placed;

                        break;
                    }
                }

                x[i] = neighbour is null ? width / 2 + 30 * Math.Cos(i) : neighbour.Value.X + 40 * Math.Cos(i);
                y[i] = neighbour is null ? height / 2 + 30 * Math.Sin(i) : neighbour.Value.Y + 70;
            }
        }

        List<(int S, int T)> edges = request.Graph.Links.Select(link => (indexOf[link.ChildId], indexOf[link.ParentId])).ToList();
        HashSet<(int, int)>  linked = edges.ToHashSet();

        bool Linked(int a, int b) => linked.Contains((a, b)) || linked.Contains((b, a));

        double aspectPull = Math.Max(1, width / height);
        double k = Math.Sqrt(width * height / count) * 0.6;
        double temp = warm ? width * 0.01 : width * 0.08;
        int    iterations = warm ? 40 : 300;

        int[][] groups = tags.Select(tag => request.Graph.CategoriesOf(tag.Id).Shown.OrderBy(id => id).Where(indexOf.ContainsKey).Select(id => indexOf[id]).ToArray()).ToArray();

        for (int it = 0; it < iterations; it++)
        {
            for (int i = 0; i < count; i++)
            {
                vx[i] = 0;
                vy[i] = 0;

                for (int j = 0; j < count; j++)
                {
                    if (i == j || anchored[i])
                    {
                        continue;
                    }

                    double dx = x[i] - x[j];
                    double dy = y[i] - y[j];
                    double d = Math.Max(Math.Sqrt(dx * dx + dy * dy), 1);

                    if (d > k * 2.5)
                    {
                        continue;
                    }

                    double f = k * k / d * (1 - d / (k * 2.5));

                    vx[i] += dx / d * f;
                    vy[i] += dy / d * f;
                }
            }

            foreach ((int s, int t) in edges)
            {
                double dx = x[s] - x[t];
                double dy = y[s] - y[t];
                double d = Math.Max(Math.Sqrt(dx * dx + dy * dy), 1);
                double f = d * d / k;
                double fx = dx / d * f * 0.4;
                double fy = dy / d * f * 0.4;

                if (!anchored[s])
                {
                    vx[s] -= fx;
                    vy[s] -= fy;
                }

                if (!anchored[t])
                {
                    vx[t] += fx;
                    vy[t] += fy;
                }
            }

            for (int i = 0; i < count; i++)
            {
                foreach (int c in groups[i])
                {
                    if (anchored[i] || c == i || linked.Contains((i, c)))
                    {
                        continue;
                    }

                    double dx = x[c] - x[i];
                    double dy = y[c] - y[i];
                    double d = Math.Max(Math.Sqrt(dx * dx + dy * dy), 1);
                    double f = d * d / k * 0.25;

                    vx[i] += dx / d * f;
                    vy[i] += dy / d * f;
                }
            }

            for (int i = 0; i < count; i++)
            {
                if (anchored[i])
                {
                    vx[i] += (homeX[i] - x[i]) * 1.0;
                    vy[i] += (homeY[i] - y[i]) * 1.0;
                }
                else
                {
                    vx[i] += (width / 2 - x[i]) * 0.02;
                    vy[i] += (height / 2 - y[i]) * 0.02 * aspectPull;
                }

                double sp = Math.Sqrt(vx[i] * vx[i] + vy[i] * vy[i]);

                if (sp > temp)
                {
                    vx[i] = vx[i] / sp * temp;
                    vy[i] = vy[i] / sp * temp;
                }

                x[i] += vx[i];
                y[i] += vy[i];
            }

            for (int i = 0; i < count; i++)
            {
                for (int j = i + 1; j < count; j++)
                {
                    double pad = Linked(i, j) ? 60 : 24;
                    double dx = x[i] - x[j];
                    double dy = y[i] - y[j];
                    double ox = w[i] / 2 + w[j] / 2 + pad - Math.Abs(dx);
                    double oy = h[i] / 2 + h[j] / 2 + pad - Math.Abs(dy);

                    if (ox > 0 && oy > 0)
                    {
                        if (ox < oy)
                        {
                            double p2 = ox * 0.52;
                            double s = dx >= 0 ? 1 : -1;

                            x[i] += s * p2;
                            x[j] -= s * p2;
                        }
                        else
                        {
                            double p2 = oy * 0.52;
                            double s = dy >= 0 ? 1 : -1;

                            y[i] += s * p2;
                            y[j] -= s * p2;
                        }
                    }
                }
            }

            if (it > iterations * 0.3)
            {
                AvoidLines(edges, x, y, w, h);
            }

            temp *= 0.985;
        }

        for (int round = 0; round < 40; round++)
        {
            int pushes = AvoidLines(edges, x, y, w, h);

            for (int pass = 0; pass < 200; pass++)
            {
                bool moved = false;

                for (int i = 0; i < count; i++)
                {
                    for (int j = i + 1; j < count; j++)
                    {
                        double pad = Linked(i, j) ? 60 : 24;
                        double dx = x[i] - x[j];
                        double dy = y[i] - y[j];
                        double ox = w[i] / 2 + w[j] / 2 + pad - Math.Abs(dx);
                        double oy = h[i] / 2 + h[j] / 2 + pad - Math.Abs(dy);

                        if (ox > 0.01 && oy > 0.01)
                        {
                            moved = true;

                            if (ox < oy)
                            {
                                double s = dx >= 0 ? 1 : -1;
                                double half = ox / 2 + 0.01;

                                x[i] += s * half;
                                x[j] -= s * half;
                            }
                            else
                            {
                                double s = dy >= 0 ? 1 : -1;
                                double half = oy / 2 + 0.01;

                                y[i] += s * half;
                                y[j] -= s * half;
                            }
                        }
                    }
                }

                if (!moved)
                {
                    break;
                }
            }

            if (pushes == 0)
            {
                break;
            }
        }

        Dictionary<int, Point2> positions = [];

        for (int i = 0; i < count; i++)
        {
            positions[tags[i].Id] = new Point2(x[i], y[i]);
        }

        return positions;
    }

    private static int AvoidLines(List<(int S, int T)> edges, double[] x, double[] y, double[] w, double[] h)
    {
        const double margin = 12;
        const int    segments = 6;

        int pushes = 0;

        for (int t = 0; t < x.Length; t++)
        {
            foreach ((int s, int e) in edges)
            {
                if (s == t || e == t)
                {
                    continue;
                }

                Point2 a = new(x[s], y[s]);
                Point2 b = new(x[e], y[e]);
                Point2 c = LinkGeometry.ControlPoint(a, b);

                Point2 At(double u)
                {
                    double m = 1 - u;

                    return new Point2(m * m * a.X + 2 * m * u * c.X + u * u * b.X, m * m * a.Y + 2 * m * u * c.Y + u * u * b.Y);
                }

                for (int i = 0; i < segments; i++)
                {
                    Point2 p0 = At((double) i / segments);
                    Point2 p1 = At((double) (i + 1) / segments);
                    double sx = p1.X - p0.X;
                    double sy = p1.Y - p0.Y;
                    double len2 = sx * sx + sy * sy;

                    if (len2 < 1)
                    {
                        continue;
                    }

                    double u = Math.Max(0, Math.Min(1, ((x[t] - p0.X) * sx + (y[t] - p0.Y) * sy) / len2));
                    double qx = p0.X + u * sx;
                    double qy = p0.Y + u * sy;
                    double dx = x[t] - qx;
                    double dy = y[t] - qy;
                    double ox = w[t] / 2 + margin - Math.Abs(dx);
                    double oy = h[t] / 2 + margin - Math.Abs(dy);

                    if (ox <= 0 || oy <= 0)
                    {
                        continue;
                    }

                    double len = Math.Sqrt(dx * dx + dy * dy);
                    double ux = dx / len;
                    double uy = dy / len;

                    if (len < 0.5)
                    {
                        double sl = Math.Sqrt(len2);

                        ux = -sy / sl;
                        uy = sx / sl;
                    }

                    double move = Math.Min(ox, oy) * 0.5;

                    x[t] += ux * move;
                    y[t] += uy * move;
                    x[s] -= ux * move * 0.2;
                    y[s] -= uy * move * 0.2;
                    x[e] -= ux * move * 0.2;
                    y[e] -= uy * move * 0.2;
                    pushes++;

                    break;
                }
            }
        }

        return pushes;
    }
}
