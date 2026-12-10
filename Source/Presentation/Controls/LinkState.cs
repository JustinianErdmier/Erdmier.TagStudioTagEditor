namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>How a link is drawn, by what is selected and hovered (SDD §10.3). The first that applies wins.</summary>
internal enum LinkState
{
    /// <summary>Nothing is selected or hovered.</summary>
    Resting,

    /// <summary>Another tag is selected or hovered.</summary>
    Faded,

    /// <summary>A link of the hovered tag.</summary>
    Hovered,

    /// <summary>A link of the selected tag.</summary>
    Selected
}
