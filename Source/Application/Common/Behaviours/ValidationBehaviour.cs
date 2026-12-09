using FluentValidation.Results;

namespace Erdmier.TagStudioTagEditor.Application.Common.Behaviours;

/// <summary>
///     Runs every registered <see cref="IValidator{T}" /> for the message before the handler executes. Failures are returned as <see cref="ErrorType.Validation" /> errors in the
///     handler's <see cref="ErrorOr{TValue}" /> response instead of being thrown.
/// </summary>
/// <remarks>
///     The behaviour only applies to messages whose response implements <see cref="IErrorOr" />; the Mediator source generator silently skips it for any other response, so
///     validation would never run. <c>MessageResponseTests</c> in <c>Tests.Architecture</c> therefore requires every message to return an <see cref="IErrorOr" />.
/// </remarks>
/// <typeparam name="TMessage">The Mediator message type.</typeparam>
/// <typeparam name="TResponse">The handler's response type; an <see cref="IErrorOr" /> so validation errors can be returned as a value.</typeparam>
/// <param name="validators">All validators registered for <typeparamref name="TMessage" />; may be empty.</param>
public sealed class ValidationBehaviour<TMessage, TResponse>(IEnumerable<IValidator<TMessage>> validators) : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
    where TResponse : IErrorOr
{
    private readonly IReadOnlyList<IValidator<TMessage>> _validators = validators.ToList();

    /// <inheritdoc />
    public async ValueTask<TResponse> Handle(TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken cancellationToken)
    {
        if (_validators.Count == 0)
        {
            return await next(message, cancellationToken);
        }

        List<ValidationFailure> failures = [];

        foreach (IValidator<TMessage> validator in _validators)
        {
            ValidationResult result = await validator.ValidateAsync(message, cancellationToken);

            failures.AddRange(result.Errors);
        }

        if (failures.Count == 0)
        {
            return await next(message, cancellationToken);
        }

        List<Error> errors = failures.ConvertAll(failure => Error.Validation(failure.PropertyName, failure.ErrorMessage));

        // ErrorOr<T> converts implicitly from List<Error>; TResponse is only known to be IErrorOr here, so the conversion is applied dynamically.
        return (TResponse)(dynamic)errors;
    }
}
