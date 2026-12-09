namespace Erdmier.TagStudioTagEditor.Application.Common.Behaviours;

/// <summary>
/// The outermost pipeline behaviour: moves every message onto the thread pool, so no layout or file access runs on the UI thread (SDD §4.8). Exceptions, cancellation included,
/// reach the caller unwrapped. It is not <c>async</c>, so nothing resumes on the caller's synchronisation context, and a caller that must block on the result (a crash handler on
/// the UI thread) cannot deadlock.
/// </summary>
/// <typeparam name="TMessage">The Mediator message type.</typeparam>
/// <typeparam name="TResponse">The handler's response type.</typeparam>
public sealed class BackgroundBehaviour<TMessage, TResponse> : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    /// <inheritdoc />
    public ValueTask<TResponse> Handle(TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken cancellationToken) =>
        new(Task.Run(() => next(message, cancellationToken).AsTask(), cancellationToken));
}
