namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>The size of a tag's box, in pixels.</summary>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
public readonly record struct NodeSize(double Width, double Height);
