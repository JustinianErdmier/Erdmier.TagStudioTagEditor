namespace Erdmier.TagStudioTagEditor.Infrastructure.GraphFiles;

/// <summary>A link as the graph file writes it (SDD §6.2).</summary>
/// <param name="From">The child's ID.</param>
/// <param name="To">The parent's ID.</param>
internal sealed record GraphFileLink(int From, int To);
