namespace Erdmier.TagStudioTagEditor.Application.Common.Graphs;

/// <summary>One fix made while opening a graph. Equal repairs are listed once.</summary>
/// <param name="Kind">What was fixed.</param>
/// <param name="Subject">For <see cref="GraphRepairKind.TagWithoutName" /> the tag's ID, for <see cref="GraphRepairKind.DisambiguationCleared" /> the tag's name; otherwise <c>null</c>. Never log it.</param>
public sealed record GraphRepair(GraphRepairKind Kind, string? Subject = null);