namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Common;

/// <summary>Lets a headless window finish what it was asked to draw, so that hit tests see what is on screen.</summary>
internal static class HeadlessFrames
{
    /// <summary>
    /// Runs the dispatcher's jobs, then a frame, then the jobs that frame queued. <c>InputHitTest</c> reads the compositor's copy of the tree, which a frame brings up to date;
    /// without one, a hit test sees whatever the last frame left, which depends on how the test run happened to be timed.
    /// </summary>
    public static void Settle()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }
}
