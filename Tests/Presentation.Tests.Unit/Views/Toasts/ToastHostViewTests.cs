namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Views.Toasts;

public sealed class ToastHostViewTests
{
    private static Window Show(ToastHostViewModel host, out ToastHostView view, Control? behind = null)
    {
        view = new ToastHostView { DataContext = host };

        Panel panel = new();

        if (behind is not null)
        {
            panel.Children.Add(behind);
        }

        panel.Children.Add(view);

        Window window = new() { Width = 640, Height = 480, Content = panel };

        window.Show();

        HeadlessFrames.Settle();

        return window;
    }

    private static List<Border> ToastBorders(ToastHostView view) => view.GetVisualDescendants().OfType<Border>().Where(border => border.Classes.Contains("toast")).ToList();

    private static Point CentreOf(Border border, Window window) => border.TranslatePoint(new Point(border.Bounds.Width / 2, border.Bounds.Height / 2), window)!.Value;

    [ Fact ]
    public Task ClickingAToastDismissesIt()
        => HeadlessSession.RunAsync(() =>
        {
            ToastHostViewModel host = new(new ManualTimeProvider());

            host.Show(ToastKind.Success, "same");
            host.Show(ToastKind.Success, "same");

            Toast second = host.Toasts[1];
            Window window = Show(host, out ToastHostView view);
            List<Border> borders = ToastBorders(view);

            borders.Count.ShouldBe(2);

            Point point = CentreOf(borders[0], window);

            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);

            host.Toasts.ShouldBe([ second ]);

            window.Close();
        });

    [ Theory ]
    [ InlineData(ToastKind.Success, "ToastSuccessBorderBrush", "ToastSuccessFillBrush") ]
    [ InlineData(ToastKind.Warning, "ToastWarningBorderBrush", "ToastWarningFillBrush") ]
    [ InlineData(ToastKind.Error, "ToastErrorBorderBrush", "ToastErrorFillBrush") ]
    public Task EachKindHasItsColours(ToastKind kind, string borderKey, string fillKey)
        => HeadlessSession.RunAsync(() =>
        {
            ToastHostViewModel host = new(new ManualTimeProvider());

            host.Show(kind, "message");

            Window window = Show(host, out ToastHostView view);
            Border border = ToastBorders(view).ShouldHaveSingleItem();

            Color Resource(string key) => ((ISolidColorBrush)Avalonia.Application.Current!.FindResource(key)!).Color;

            ((ISolidColorBrush)border.BorderBrush!).Color.ShouldBe(Resource(borderKey));
            ((ISolidColorBrush)border.Background!).Color.ShouldBe(Resource(fillKey));

            window.Close();
        });

    [ Fact ]
    public Task TheHostLetsClicksThrough()
        => HeadlessSession.RunAsync(() =>
        {
            ToastHostViewModel host = new(new ManualTimeProvider());
            Border behind = new() { Background = Brushes.Black };

            host.Show(ToastKind.Success, "message");

            Window window = Show(host, out ToastHostView view, behind);
            Border toast = ToastBorders(view).ShouldHaveSingleItem();

            window.InputHitTest(new Point(50, 50)).ShouldBeSameAs(behind);

            Visual hit = (window.InputHitTest(CentreOf(toast, window)) as Visual).ShouldNotBeNull();

            (hit == toast || toast.IsVisualAncestorOf(hit)).ShouldBeTrue();

            window.Close();
        });
}
