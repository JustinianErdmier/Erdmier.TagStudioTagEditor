namespace Erdmier.TagStudioTagEditor.Presentation.Common;

/// <summary>A layout the coordinator owes the canvas: one running, or one waiting for the canvas to have a size.</summary>
/// <param name="Kind">The layout to run.</param>
/// <param name="Warm">Whether it starts from the positions on show.</param>
/// <param name="Fit">Whether the view is to fit the result.</param>
/// <param name="Affected">For a warm run, the tags free to move; <c>null</c> for a fresh one.</param>
/// <param name="Cancellation">Cancels the run; <c>null</c> while it waits for a canvas size.</param>
internal sealed record LayoutRun(LayoutKind Kind, bool Warm, bool Fit, IReadOnlySet<int>? Affected, CancellationTokenSource? Cancellation);
