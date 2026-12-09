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

        ExceptionDispatchInfo? failure = null;
        CancellationToken? tokenSeen = null;

        Thread caller = new(() =>
        {
            try
            {
                callerThread = Environment.CurrentManagedThreadId;

                response = _behaviour.Handle(new EchoCommand("hello"),
                                             (command, token) =>
                                             {
                                                 nextOnPool = Thread.CurrentThread.IsThreadPoolThread;
                                                 nextThread = Environment.CurrentManagedThreadId;
                                                 tokenSeen = token;

                                                 return ValueTask.FromResult<ErrorOr<string>>(command.Text);
                                             },
                                             cancellationToken)
                                     .AsTask()
                                     .GetAwaiter()
                                     .GetResult();
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
        });

        caller.Start();
        caller.Join();
        failure?.Throw();

        tokenSeen.ShouldBe(cancellationToken);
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

    [ Fact ]
    public void BlockingOnTheResultFromAThreadWhoseContextNeverPumpsStillCompletes()
    {
        ExceptionDispatchInfo? failure = null;
        string? response = null;

        Thread caller = new(() =>
        {
            try
            {
                SynchronizationContext.SetSynchronizationContext(new NeverPumpedContext());

                ErrorOr<string> result = _behaviour.Handle(new EchoCommand("hello"), (command, _) => ValueTask.FromResult<ErrorOr<string>>(command.Text), CancellationToken.None)
                                                   .AsTask()
                                                   .GetAwaiter()
                                                   .GetResult();

                response = result.Value;
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
        })
        {
            IsBackground = true
        };

        caller.Start();

        caller.Join(TimeSpan.FromSeconds(10)).ShouldBeTrue("blocking on the behaviour's result deadlocked on the caller's context");
        failure?.Throw();
        response.ShouldBe("hello");
    }

    private sealed class NeverPumpedContext : SynchronizationContext
    {
        public override void Post(SendOrPostCallback d, object? state) { }
    }
}
