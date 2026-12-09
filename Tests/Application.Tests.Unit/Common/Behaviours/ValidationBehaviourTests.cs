namespace Erdmier.TagStudioTagEditor.Application.Tests.Unit.Common.Behaviours;

public sealed class ValidationBehaviourTests
{
    private static readonly MessageHandlerDelegate<EchoCommand, ErrorOr<string>> Echo = (command, _) => ValueTask.FromResult<ErrorOr<string>>(command.Text);

    [ Fact ]
    public async Task ValidMessageReachesTheHandler()
    {
        ValidationBehaviour<EchoCommand, ErrorOr<string>> behaviour = new([new EchoCommandValidator()]);

        ErrorOr<string> result = await behaviour.Handle(new EchoCommand(Text: "hello"), Echo, TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        result.Value.ShouldBe(expected: "hello");
    }

    [ Fact ]
    public async Task InvalidMessageReturnsValidationErrorsWithoutCallingTheHandler()
    {
        ValidationBehaviour<EchoCommand, ErrorOr<string>> behaviour = new([new EchoCommandValidator()]);

        bool handlerCalled = false;

        ErrorOr<string> result = await behaviour.Handle(new EchoCommand(Text: ""),
                                                        (command, token) =>
                                                        {
                                                            handlerCalled = true;

                                                            return Echo(command, token);
                                                        },
                                                        TestContext.Current.CancellationToken);

        handlerCalled.ShouldBeFalse();
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorType.Validation);
        result.FirstError.Code.ShouldBe(nameof(EchoCommand.Text));
    }

    [ Fact ]
    public async Task MessageWithNoValidatorsReachesTheHandler()
    {
        ValidationBehaviour<EchoCommand, ErrorOr<string>> behaviour = new([]);

        ErrorOr<string> result = await behaviour.Handle(new EchoCommand(Text: ""), Echo, TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
    }
}
