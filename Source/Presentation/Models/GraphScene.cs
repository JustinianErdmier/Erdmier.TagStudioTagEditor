namespace Erdmier.TagStudioTagEditor.Presentation.Models;

/// <summary>Everything the canvas needs to draw and hit-test one laid-out graph. It holds no state that changes.</summary>
/// <param name="Graph">The graph.</param>
/// <param name="Names">Each tag's display name, by ID.</param>
/// <param name="Sizes">Each tag's size, by ID.</param>
/// <param name="Positions">Each tag's centre, by ID. It may lack a tag, or hold one that has gone.</param>
/// <param name="Routes">The waypoints of each routed link, without its two ends.</param>
public sealed record GraphScene(
    TagGraph Graph,
    IReadOnlyDictionary<int, string> Names,
    IReadOnlyDictionary<int, NodeSize> Sizes,
    IReadOnlyDictionary<int, Point2> Positions,
    IReadOnlyDictionary<TagLink, IReadOnlyList<Point2>> Routes);
