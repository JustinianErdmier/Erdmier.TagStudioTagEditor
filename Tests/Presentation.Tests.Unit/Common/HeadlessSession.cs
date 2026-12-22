namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Common;

/// <summary>Runs test bodies on the headless UI thread. One session serves the whole test process, because Avalonia allows one application per process.</summary>
/// <remarks>The session is never disposed: <see cref="RunAsync(Action)" /> resumes its caller on the session's own thread, so a test that disposed the session would wait for itself and hang.</remarks>
public static class HeadlessSession
{
    private static readonly Lazy<HeadlessUnitTestSession> Session = new(() => HeadlessUnitTestSession.StartNew(typeof(HeadlessAppBuilder)));

    /// <summary>Runs <paramref name="test" /> on the headless UI thread.</summary>
    /// <param name="test">The test body.</param>
    public static Task RunAsync(Action test) => Session.Value.Dispatch(() =>
        {
            // A test may end with Enter still down.
            HeldEnter.Forget();
            test();
        }, TestContext.Current.CancellationToken);

    /// <summary>Runs the asynchronous <paramref name="test" /> on the headless UI thread; its continuations return to that thread.</summary>
    /// <param name="test">The test body.</param>
    public static Task RunAsync(Func<Task> test)
        => Session.Value.Dispatch(async () =>
        {
            HeldEnter.Forget();

            await test();

            return true;
        }, TestContext.Current.CancellationToken);
}
