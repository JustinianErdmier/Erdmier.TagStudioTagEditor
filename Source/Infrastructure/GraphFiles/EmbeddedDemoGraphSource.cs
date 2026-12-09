namespace Erdmier.TagStudioTagEditor.Infrastructure.GraphFiles;

/// <summary>Supplies the demo graph from the copy of <c>demo-tag-graph.json</c> embedded in this assembly (SDD §5.6).</summary>
public sealed class EmbeddedDemoGraphSource : IDemoGraphSource
{
    private const string ResourceName = "demo-tag-graph.json";

    /// <inheritdoc />
    public async Task<ErrorOr<GraphDocument>> LoadAsync(CancellationToken cancellationToken)
    {
        await using Stream stream = typeof(EmbeddedDemoGraphSource).Assembly.GetManifestResourceStream(ResourceName)
                                    ?? throw new InvalidOperationException($"The embedded resource {ResourceName} is missing.");

        ErrorOr<OpenedGraph> opened = await GraphFileReader.ReadAsync(stream, cancellationToken);

        return opened.IsError ? opened.Errors : opened.Value.Document;
    }
}
