namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Common;

public sealed class HeadlessSessionTests
{
    [ Fact ]
    public Task DrawsRealPixels()
        => HeadlessSession.RunAsync(() =>
        {
            Window window = new()
            {
                Width = 40,
                Height = 40,
                Background = Brushes.Red,
                Content = new Border()
            };

            window.Show();
            Dispatcher.UIThread.RunJobs();

            RenderedFrame frame = RenderedFrame.Of(window);

            frame[ 10, 10 ].ShouldBe(Color.FromRgb(255, 0, 0));

            window.Close();
        });

    [ Fact ]
    public Task RunsAsyncTests()
        => HeadlessSession.RunAsync(async () =>
        {
            Dispatcher.UIThread.CheckAccess().ShouldBeTrue();

            await Task.Yield();

            Dispatcher.UIThread.CheckAccess().ShouldBeTrue();
        });
}
