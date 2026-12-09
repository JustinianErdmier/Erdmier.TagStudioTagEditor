namespace Erdmier.TagStudioTagEditor.Application.Common.Graphs;

/// <summary>What was fixed while opening a graph and is worth telling the user about.</summary>
public enum GraphRepairKind
{
    /// <summary>A tag without a valid non-negative integer ID was skipped.</summary>
    TagWithoutId,

    /// <summary>A tag with an empty name was skipped.</summary>
    TagWithoutName,

    /// <summary>A link to a missing tag was skipped.</summary>
    LinkToMissingTag,

    /// <summary>A link from a tag to itself was skipped.</summary>
    SelfLink,

    /// <summary>A disambiguation that was not one of the tag's parents was cleared.</summary>
    DisambiguationCleared
}