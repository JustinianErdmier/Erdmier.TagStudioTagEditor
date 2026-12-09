namespace Erdmier.TagStudioTagEditor.Application.Tests.Unit.Common.Behaviours;

/// <summary>A minimal command for exercising <see cref="ValidationBehaviour{TMessage,TResponse}" />.</summary>
/// <param name="Text">The text to echo back; the validator requires it to be non-empty.</param>
public sealed record EchoCommand(string Text) : ICommand<ErrorOr<string>>;
