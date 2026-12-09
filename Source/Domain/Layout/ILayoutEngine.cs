namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>Places the tags of a graph (§8.1). Implementations are pure, deterministic and free of the UI.</summary>
public interface ILayoutEngine
{
    /// <summary>Runs the layout the request asks for.</summary>
    /// <param name="request">What to place, and how.</param>
    /// <param name="cancellationToken">Checked throughout the run.</param>
    /// <returns>Where the layout put everything.</returns>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    LayoutResult Run(LayoutRequest request, CancellationToken cancellationToken);
}
