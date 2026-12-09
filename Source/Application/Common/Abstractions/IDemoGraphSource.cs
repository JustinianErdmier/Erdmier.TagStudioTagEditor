namespace Erdmier.TagStudioTagEditor.Application.Common.Abstractions;

/// <summary>Supplies the demo graph that ships with the application (SDD §5.6).</summary>
public interface IDemoGraphSource
{
    /// <summary>Loads the demo graph.</summary>
    /// <param name="cancellationToken">Cancels the load.</param>
    /// <returns>The demo graph, or a <c>GraphFile.*</c> error.</returns>
    Task<ErrorOr<GraphDocument>> LoadAsync(CancellationToken cancellationToken);
}
