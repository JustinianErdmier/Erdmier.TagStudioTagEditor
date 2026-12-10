namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Common;

/// <summary>One layout a test sender was asked for, and the means to finish it.</summary>
/// <param name="Request">What the coordinator asked to lay out.</param>
/// <param name="Token">The cancellation token it passed, which the test sender is free to ignore.</param>
/// <param name="Completion">Finishes the run.</param>
public sealed record RecordedLayout(LayoutRequest Request, CancellationToken Token, TaskCompletionSource<ErrorOr<LayoutResult>> Completion);
