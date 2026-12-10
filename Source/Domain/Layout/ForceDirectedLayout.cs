namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>
/// The default layout: springs along links, repulsion, category grouping and line clearing, then a final settle that restores every gap (§8.3). It starts afresh, or warm
/// from the positions of an earlier run (§8.6).
/// </summary>
internal static class ForceDirectedLayout
{
    /// <summary>Places every tag: afresh from a ring in tag order, or, when the request's previous positions hold any of the graph's tags, warm.</summary>
    /// <param name="request">
    /// The request. In a warm run a tag with a previous position that is not in <see cref="LayoutRequest.Affected" /> (<c>null</c> counts as empty) feels only the pull back to
    /// where it was; the affected tags and the tags with no previous position feel every force.
    /// </param>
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
