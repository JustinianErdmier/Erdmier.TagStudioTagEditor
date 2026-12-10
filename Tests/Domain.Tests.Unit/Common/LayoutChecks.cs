namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Common;

/// <summary>Measures a layout from outside: the checks of §12.3, written separately from the rules the layouts use.</summary>
public static class LayoutChecks
{
    private const double Tolerance = 0.05;

    /// <summary>The pairs of tags closer than their gap by more than 0.05 px: 24 px, or 60 px when either one is a link of the other.</summary>
    public static IReadOnlyList<string> PairsTooClose(TagGraph graph, IReadOnlyDictionary<int, NodeSize> sizes, IReadOnlyDictionary<int, Point2> positions)
    {
        HashSet<TagLink> linked = graph.Links.SelectMany(link => new[] { link, new TagLink(link.ParentId, link.ChildId) }).ToHashSet();
        List<string>     tooClose = [];

        for (int i = 0; i < graph.Tags.Count; i++)
        {
            for (int j = i + 1; j < graph.Tags.Count; j++)
            {
                int    a = graph.Tags[i].Id;
                int    b = graph.Tags[j].Id;
                double gap = linked.Contains(new TagLink(a, b)) ? 60 : 24;
                double overlapX = (sizes[a].Width + sizes[b].Width) / 2 + gap - Math.Abs(positions[a].X - positions[b].X);
                double overlapY = (sizes[a].Height + sizes[b].Height) / 2 + gap - Math.Abs(positions[a].Y - positions[b].Y);

                if (overlapX > Tolerance && overlapY > Tolerance)
                {
                    tooClose.Add($"{a} and {b} (gap {gap}): overlap {overlapX:F2} across, {overlapY:F2} down");
                }
            }
        }

        return tooClose;
    }

    /// <summary>
    /// How many (link, tag) pairs have the tag, which is not one of the link's ends, strictly inside the link as drawn at any of u = 1/100 to 99/100. Each pair counts once.
    /// The drawn link follows its route in the result, if it has one.
    /// </summary>
    public static int LinesThroughTags(TagGraph graph, IReadOnlyDictionary<int, NodeSize> sizes, LayoutResult result)
    {
        int count = 0;

        foreach (TagLink link in graph.Links)
        {
            Point2                 child = result.Positions[link.ChildId];
            Point2                 parent = result.Positions[link.ParentId];
            IReadOnlyList<Point2>? route = result.Routes.GetValueOrDefault(link);

            foreach (Tag tag in graph.Tags)
            {
                if (tag.Id == link.ChildId || tag.Id == link.ParentId)
                {
                    continue;
                }

                Point2   centre = result.Positions[tag.Id];
                NodeSize size = sizes[tag.Id];

                for (int i = 1; i < 100; i++)
                {
                    Point2 point = LinkGeometry.PointAt(child, parent, route, i / 100.0);

                    if (Math.Abs(point.X - centre.X) < size.Width / 2 && Math.Abs(point.Y - centre.Y) < size.Height / 2)
                    {
                        count++;

                        break;
                    }
                }
            }
        }

        return count;
    }

    /// <summary>
    /// How many times the links cross one another. Each link is the straight pieces from its child through its waypoints to its parent, and a crossing is a piece of one link and
    /// a piece of another that cross strictly inside both, so links that share an end do not cross there.
    /// </summary>
    public static int Crossings(TagGraph graph, LayoutResult result)
    {
        List<Point2[]> paths = graph.Links.Select(link =>
        {
            List<Point2> path = [ result.Positions[link.ChildId] ];

            path.AddRange(result.Routes.GetValueOrDefault(link) ?? []);
            path.Add(result.Positions[link.ParentId]);

            return path.ToArray();
        }).ToList();

        int count = 0;

        for (int i = 0; i < paths.Count; i++)
        {
            for (int j = i + 1; j < paths.Count; j++)
            {
                for (int a = 0; a + 1 < paths[i].Length; a++)
                {
                    for (int b = 0; b + 1 < paths[j].Length; b++)
                    {
                        if (CrossStrictly(paths[i][a], paths[i][a + 1], paths[j][b], paths[j][b + 1]))
                        {
                            count++;
                        }
                    }
                }
            }
        }

        return count;
    }

    private static bool CrossStrictly(Point2 a, Point2 b, Point2 c, Point2 d)
    {
        double first = Turn(a, b, c);
        double second = Turn(a, b, d);
        double third = Turn(c, d, a);
        double fourth = Turn(c, d, b);

        return first * second < 0 && third * fourth < 0;
    }

    private static double Turn(Point2 from, Point2 through, Point2 to) => (through.X - from.X) * (to.Y - from.Y) - (through.Y - from.Y) * (to.X - from.X);
}
