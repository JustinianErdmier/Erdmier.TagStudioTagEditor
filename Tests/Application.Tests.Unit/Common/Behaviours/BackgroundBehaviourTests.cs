namespace Erdmier.TagStudioTagEditor.Application.Tests.Unit.Common.Behaviours;

public sealed class BackgroundBehaviourTests
{
    private readonly BackgroundBehaviour<EchoCommand, ErrorOr<string>> _behaviour = new();

    [ Fact ]
    public void TheNextStepRunsOnAThreadPoolThreadAndItsResponseComesBack()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        bool? nextOnPool = null;
        int callerThread = 0;
        int nextThread = 0;
        ErrorOr<string> response = default;

        Thread caller = new(() =>
        {
            callerThread = Environment.CurrentManagedThreadId;

            response = _behaviour.Handle(new EchoCommand("hello"),
                                         (command, _) =>
                                         {
                                             nextOnPool = Thread.CurrentThread.IsThreadPoolThread;
                                             nextThread = Environment.CurrentManagedThreadId;

                                             return ValueTask.FromResult<ErrorOr<string>>(command.Text);
                                         },
                                         cancellationToken)
                                 .AsTask()
                                 .GetAwaiter()
                                 .GetResult();
        });

        caller.Start();
        caller.Join();

        nextOnPool.ShouldBe(true);
        nextThread.ShouldNotBe(callerThread);
        response.IsError.ShouldBeFalse();
        response.Value.ShouldBe("hello");
    }

    [ Fact ]
    public async Task AnExceptionArrivesUnwrapped()
    {
        InvalidOperationException thrown = new("boom");

        InvalidOperationException caught = await Should.ThrowAsync<InvalidOperationException>(async () =>
            await _behaviour.Handle(new EchoCommand("hello"), (_, _) => throw thrown, TestContext.Current.CancellationToken));

        caught.ShouldBeSameAs(thrown);
    }

    [ Fact ]
    public async Task AnAlreadyCancelledTokenThrowsWithoutCallingTheNextStep()
    {
        using CancellationTokenSource source = new();

        await source.CancelAsync();

        bool called = false;

        await Should.ThrowAsync<OperationCanceledException>(async () => await _behaviour.Handle(new EchoCommand("hello"),
                                                                                                   (command, _) =>
                                                                                                   {
                                                                                                       called = true;

                                                                                                       return ValueTask.FromResult<ErrorOr<string>>(command.Text);
                                                                                                   },
                                                                                                   source.Token));

        called.ShouldBeFalse();
    }
}
