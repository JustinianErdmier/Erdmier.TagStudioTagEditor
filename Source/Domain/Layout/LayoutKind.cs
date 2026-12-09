namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>The three graph layouts. The names are the ones the graph file format uses.</summary>
public sealed class LayoutKind : SmartEnum<LayoutKind>
{
    /// <summary>Force-directed placement.</summary>
    public static readonly LayoutKind ForceDirected = new("Force-Directed", 0);

    /// <summary>Layered placement along the parent-to-child direction.</summary>
    public static readonly LayoutKind Hierarchical = new("Hierarchical", 1);

    /// <summary>Placement on one or more rings.</summary>
    public static readonly LayoutKind Circular = new("Circular", 2);

    private LayoutKind(string name, int value) : base(name, value) { }
}
