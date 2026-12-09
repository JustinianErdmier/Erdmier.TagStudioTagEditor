namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>The default layout: springs along links, repulsion, category grouping and line clearing, then a final settle that restores every gap (§8.3).</summary>
internal static class ForceDirectedLayout
{
    /// <summary>Places every tag afresh, from a ring in tag order.</summary>
    /// <param name="request">The request. Its previous positions and affected tags are not used here.</param>
    /// <param name="cancellationToken">Checked on every iteration, settle round and overlap pass.</param>
    /// <returns>The positions; there are no routes.</returns>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public static LayoutResult Run(LayoutRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        Dictionary<TagLink, IReadOnlyList<Point2>> routes = [];

        if (request.Graph.Tags.Count == 0)
        {
            return new LayoutResult(new Dictionary<int, Point2>(), routes);
        }

        ForceSimulation simulation = new(request, cancellationToken);

        simulation.Run();

        return new LayoutResult(simulation.Positions(), routes);
    }
}
