namespace Erdmier.TagStudioTagEditor.Application.Tests.Unit.Common.Behaviours;

/// <summary>Requires <see cref="EchoCommand.Text" /> to be non-empty.</summary>
public sealed class EchoCommandValidator : AbstractValidator<EchoCommand>
{
    /// <summary>Initialises the rules.</summary>
    public EchoCommandValidator() => RuleFor(command => command.Text)
                                         .NotEmpty();
}
