namespace Erdmier.TagStudioTagEditor.Application.Common.Abstractions;

/// <summary>Reads and writes graphs. The MVP has one implementation, the JSON graph file (SDD §6.1).</summary>
public interface IGraphStore
{
    /// <summary>Describes the store for the file pickers.</summary>
    /// <returns>The store's kind, file filter and default file name.</returns>
    GraphStoreDescription Describe();

    /// <summary>Opens a graph, repairing what can be repaired.</summary>
    /// <param name="location">Where the graph is.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The graph and its repairs, or a <c>GraphFile.*</c> error.</returns>
    Task<ErrorOr<OpenedGraph>> LoadAsync(GraphLocation location, CancellationToken cancellationToken);

    /// <summary>Saves a graph.</summary>
    /// <param name="document">The graph to save.</param>
    /// <param name="location">Where to save it.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>Success, or a <c>GraphFile.WriteFailed</c> error.</returns>
    Task<ErrorOr<Success>> SaveAsync(GraphDocument document, GraphLocation location, CancellationToken cancellationToken);
}