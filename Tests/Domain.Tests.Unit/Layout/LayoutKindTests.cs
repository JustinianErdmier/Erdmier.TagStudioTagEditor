namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Layout;

public sealed class LayoutKindTests
{
    [ Fact ]
    public void NamesMatchTheFileFormat()
    {
        LayoutKind.FromName("Force-Directed").ShouldBe(LayoutKind.ForceDirected);
        LayoutKind.FromName("Hierarchical").ShouldBe(LayoutKind.Hierarchical);
        LayoutKind.FromName("Circular").ShouldBe(LayoutKind.Circular);
    }
}
