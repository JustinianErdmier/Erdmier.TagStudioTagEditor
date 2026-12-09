namespace Erdmier.TagStudioTagEditor.Infrastructure.GraphFiles;

/// <summary>The constants of the graph file format (SDD §6.2).</summary>
public static class GraphFileFormat
{
    /// <summary>The value of the file's <c>format</c> property.</summary>
    public const string Name = "tagstudio-tag-graph";

    /// <summary>The newest version this build reads and writes.</summary>
    public const int Version = 1;
}