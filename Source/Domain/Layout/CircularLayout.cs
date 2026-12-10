namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>One circle in tag order, from the top (§8.5).</summary>
internal static class CircularLayout
{
    private const double MinimumRadiusFactor = 0.38;
    private const double ShareSpacing = 14;
    private const double PerimeterFactor = 1.15;
    private const double GrowthFactor = 1.05;

    /// <summary>Places the tags on a circle, growing it only while some pair is too close.</summary>
    /// <param name="request">The request. Its previous positions and affected tags are not used.</param>
    /// <param name="cancellationToken">Checked on every growth.</param>
    /// <returns>The positions; there are no routes.</returns>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public static LayoutResult Run(LayoutRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IReadOnlyList<Tag> tags = request.Graph.Tags;

        if (tags.Count == 0)
        {
            return new LayoutResult(new Dictionary<int, Point2>(), new Dictionary<TagLink, IReadOnlyList<Point2>>());
        }

        double width = LayoutRules.CanvasSide(request.CanvasWidth);
        double height = LayoutRules.CanvasSide(request.CanvasHeight);
        double centreX = width / 2;
        double centreY = height / 2;

        // Each tag's share of the circle is proportional to its width + 14, and the first tag sits at the top.
        double[] spans = tags.Select(tag => request.Sizes[tag.Id].Width + ShareSpacing).ToArray();
        double   perimeter = spans.Sum();
        double[] angles = new double[tags.Count];
        double   passed = 0;

        for (int i = 0; i < tags.Count; i++)
        {
            angles[i] = 2 * Math.PI * ((passed + spans[i] / 2 - spans[0] / 2) / perimeter) - Math.PI / 2;
            passed += spans[i];
        }

        double radius = Math.Max(Math.Min(width, height) * MinimumRadiusFactor, perimeter * PerimeterFactor / (2 * Math.PI));

        IReadOnlySet<TagLink> linked = LayoutRules.LinkedPairs(request.Graph);
        Point2[]              points = Place(angles, radius, centreX, centreY);

        while (AnyTooClose(tags, request.Sizes, linked, points))
        {
            cancellationToken.ThrowIfCancellationRequested();

            radius *= GrowthFactor;
            points = Place(angles, radius, centreX, centreY);
        }

        Dictionary<int, Point2> positions = new(tags.Count);

        for (int i = 0; i < tags.Count; i++)
        {
            positions[tags[i].Id] = points[i];
        }

        return new LayoutResult(positions, new Dictionary<TagLink, IReadOnlyList<Point2>>());
    }

    private static Point2[] Place(double[] angles, double radius, double centreX, double centreY)
    {
        return angles.Select(angle => new Point2(centreX + radius * Math.Cos(angle), centreY + radius * Math.Sin(angle))).ToArray();
    }

    private static bool AnyTooClose(IReadOnlyList<Tag> tags, IReadOnlyDictionary<int, NodeSize> sizes, IReadOnlySet<TagLink> linked, Point2[] points)
    {
        for (int i = 0; i < tags.Count; i++)
        {
            for (int j = i + 1; j < tags.Count; j++)
            {
                double gap = LayoutRules.GapBetween(linked.Contains(new TagLink(tags[i].Id, tags[j].Id)));

                if (LayoutRules.TooClose(points[i], sizes[tags[i].Id], points[j], sizes[tags[j].Id], gap))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
