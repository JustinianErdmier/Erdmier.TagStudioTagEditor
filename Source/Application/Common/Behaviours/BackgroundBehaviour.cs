namespace Erdmier.TagStudioTagEditor.Application.Common.Behaviours;

/// <summary>
/// The outermost pipeline behaviour: moves every message onto the thread pool, so no layout or file access runs on the UI thread (SDD §4.8). Exceptions, cancellation included,
/// reach the caller unwrapped.
/// </summary>
/// <typeparam name="TMessage">The Mediator message type.</typeparam>
/// <typeparam name="TResponse">The handler's response type.</typeparam>
public sealed class BackgroundBehaviour<TMessage, TResponse> : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    /// <inheritdoc />
    public async ValueTask<TResponse> Handle(TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken cancellationToken) =>
        await Task.Run(async () => await next(message, cancellationToken), cancellationToken);
}
