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
}
