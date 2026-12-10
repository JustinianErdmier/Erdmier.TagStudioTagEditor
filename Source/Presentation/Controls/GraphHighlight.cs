namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>What the selected and the hovered tag make of every link and tag: which links stand out, and which tags dim. It belongs to the UI thread.</summary>
internal sealed class GraphHighlight
{
    private readonly HashSet<int> _linkedToSelected = [];
    private readonly HashSet<int> _linkedToHovered = [];

    /// <summary>Works out the highlight.</summary>
    /// <param name="graph">The graph.</param>
    /// <param name="selectedId">The selected tag's ID; a tag that is not in the graph counts as none.</param>
    /// <param name="hoveredId">The hovered tag's ID; a tag that is not in the graph counts as none.</param>
    public GraphHighlight(TagGraph graph, int? selectedId, int? hoveredId)
    {
        SelectedId = selectedId is { } selected && graph.ById.ContainsKey(selected) ? selected : null;
        HoveredId = hoveredId is { } hovered && graph.ById.ContainsKey(hovered) ? hovered : null;

        Collect(graph, SelectedId, _linkedToSelected);
        Collect(graph, HoveredId, _linkedToHovered);
    }

    /// <summary>The selected tag's ID, or <c>null</c> when none is selected or it is not in the graph.</summary>
    public int? SelectedId { get; }

    /// <summary>The hovered tag's ID, or <c>null</c> when none is hovered or it is not in the graph.</summary>
    public int? HoveredId { get; }

    /// <summary>How a link is drawn.</summary>
    /// <param name="link">The link.</param>
    /// <returns>The state: of the selected tag, else of the hovered tag, else faded when either is set, else resting.</returns>
    public LinkState StateOf(TagLink link)
    {
        if (Touches(link, SelectedId))
        {
            return LinkState.Selected;
        }

        if (Touches(link, HoveredId))
        {
            return LinkState.Hovered;
        }

        return SelectedId is not null || HoveredId is not null ? LinkState.Faded : LinkState.Resting;
    }

    /// <summary>Whether a tag drops to 15%. Only a selection dims: a hovered tag alone dims its links, not tags.</summary>
    /// <param name="tagId">The tag's ID.</param>
    /// <returns><c>true</c> when a tag is selected and this one is linked to neither it nor the hovered tag.</returns>
    public bool IsDimmed(int tagId) => SelectedId is not null && !_linkedToSelected.Contains(tagId) && !_linkedToHovered.Contains(tagId);

    private static bool Touches(TagLink link, int? tagId) => tagId is { } id && (link.ChildId == id || link.ParentId == id);

    // The tag and everything one link from it, in either direction.
    private static void Collect(TagGraph graph, int? tagId, HashSet<int> into)
    {
        if (tagId is not { } id)
        {
            return;
        }

        into.Add(id);
        into.UnionWith(graph.ParentsOf[ id ]);
        into.UnionWith(graph.ChildrenOf[ id ]);
    }
}
