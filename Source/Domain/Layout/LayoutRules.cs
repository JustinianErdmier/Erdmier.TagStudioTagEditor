namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>The rules every layout shares (§8.2).</summary>
internal static class LayoutRules
{
    /// <summary>The least space between two tags that are not linked, in pixels.</summary>
    public const double TagGap = 24;

    /// <summary>The least space between two linked tags, in pixels.</summary>
    public const double LinkedGap = 60;

    /// <summary>How near a line may pass a tag before line clearing moves it, in pixels.</summary>
    public const double LineMargin = 12;

    /// <summary>The least space between two tags.</summary>
    /// <param name="linked">Whether either tag is a parent of the other.</param>
    /// <returns>60 px when linked, otherwise 24 px.</returns>
    public static double GapBetween(bool linked) => linked ? LinkedGap : TagGap;

    /// <summary>Every linked pair, in both directions, so either direction makes a pair linked.</summary>
    /// <param name="graph">The graph.</param>
    /// <returns>A set to look pairs up in; never to enumerate.</returns>
    public static IReadOnlySet<TagLink> LinkedPairs(TagGraph graph)
    {
        HashSet<TagLink> pairs = [];

        foreach (TagLink link in graph.Links)
        {
            pairs.Add(link);
            pairs.Add(new TagLink(link.ParentId, link.ChildId));
        }

        return pairs;
    }

    /// <summary>Whether two tags are too close: their boxes, each grown by half the gap, overlap on both axes.</summary>
    /// <param name="a">The first tag's centre.</param>
    /// <param name="sizeA">The first tag's size.</param>
    /// <param name="b">The second tag's centre.</param>
    /// <param name="sizeB">The second tag's size.</param>
    /// <param name="gap">The gap the pair must keep.</param>
    /// <returns><c>true</c> when both overlaps are above 0.</returns>
    public static bool TooClose(Point2 a, NodeSize sizeA, Point2 b, NodeSize sizeB, double gap)
    {
        double overlapX = (sizeA.Width + sizeB.Width) / 2 + gap - Math.Abs(a.X - b.X);
        double overlapY = (sizeA.Height + sizeB.Height) / 2 + gap - Math.Abs(a.Y - b.Y);

        return overlapX > 0 && overlapY > 0;
    }

    /// <summary>A canvas side as the layouts use it: below 1 counts as 1, so a minimised window gives no <c>NaN</c> positions.</summary>
    /// <param name="side">The width or height asked for.</param>
    /// <returns>The side, or 1.</returns>
    public static double CanvasSide(double side) => side >= 1 ? side : 1;
}
