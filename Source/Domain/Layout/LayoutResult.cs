namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>Where a layout put everything.</summary>
/// <param name="Positions">The centre of every tag, by ID.</param>
/// <param name="Routes">
/// The waypoints of the routed links only, from the child's end to the parent's and without the two ends. A link not listed is drawn as the single curve.
/// </param>
public sealed record LayoutResult(IReadOnlyDictionary<int, Point2> Positions, IReadOnlyDictionary<TagLink, IReadOnlyList<Point2>> Routes);
