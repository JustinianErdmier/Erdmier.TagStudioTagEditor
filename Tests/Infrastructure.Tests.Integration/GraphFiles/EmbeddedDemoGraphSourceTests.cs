namespace Erdmier.TagStudioTagEditor.Infrastructure.Tests.Integration.GraphFiles;

public sealed class EmbeddedDemoGraphSourceTests
{
    [ Fact ]
    public async Task TheDemoHas28TagsAnd28Links()
    {
        ErrorOr<GraphDocument> result = await new EmbeddedDemoGraphSource().LoadAsync(CancellationToken.None);

        result.IsError.ShouldBeFalse();
        result.Value.Graph.Tags.Count.ShouldBe(28);
        result.Value.Graph.Links.Count.ShouldBe(28);
        result.Value.Layout.ShouldBe(LayoutKind.ForceDirected);
    }
}
