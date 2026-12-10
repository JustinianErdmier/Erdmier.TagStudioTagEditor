namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>Runs the layout named by the request's <see cref="LayoutKind" />.</summary>
public sealed class LayoutEngine : ILayoutEngine
{
    /// <inheritdoc />
    public LayoutResult Run(LayoutRequest request, CancellationToken cancellationToken)
    {
        // LayoutKind is a SmartEnum, so its members are compared rather than matched as constants.
        if (request.Kind == LayoutKind.ForceDirected)
        {
            return ForceDirectedLayout.Run(request, cancellationToken);
        }

        if (request.Kind == LayoutKind.Hierarchical)
        {
            return HierarchicalLayout.Run(request, cancellationToken);
        }

        if (request.Kind == LayoutKind.Circular)
        {
            return CircularLayout.Run(request, cancellationToken);
        }

        throw new ArgumentOutOfRangeException(nameof(request), request.Kind, "Unknown layout kind.");
    }
}
