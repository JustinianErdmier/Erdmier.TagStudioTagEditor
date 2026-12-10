namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>Parents above children, one row per depth, with the rows ordered to cross as few links as possible (§8.4).</summary>
internal static class HierarchicalLayout
{
    /// <summary>Places every tag: depths, placeholders, ordering, placement, compression, line clearing and routes.</summary>
    /// <param name="request">The request. Its previous positions and affected tags are not used.</param>
    /// <param name="cancellationToken">Checked on every sweep, swap round, placement pass and clearing round.</param>
    /// <returns>The positions, and the waypoints of the links that skip rows.</returns>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public static LayoutResult Run(LayoutRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (request.Graph.Tags.Count == 0)
        {
            return new LayoutResult(new Dictionary<int, Point2>(), new Dictionary<TagLink, IReadOnlyList<Point2>>());
        }

        HierarchicalPlacement placement = new(request, cancellationToken);

        placement.Run();

        return new LayoutResult(placement.Positions(), placement.Routes());
    }
}
