namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Common;

/// <summary>Finds a prompt's buttons and presses them with real mouse input.</summary>
internal static class DialogProbe
{
    public static Button ButtonLabelled(Window window, string label) => window.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, label));

    public static Point CentreOf(Window window, Control control) => control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;

    public static void Click(Window window, string label)
    {
        Point point = CentreOf(window, ButtonLabelled(window, label));

        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);

        Dispatcher.UIThread.RunJobs();
    }

    public static void Press(Window window, PhysicalKey key)
    {
        Window behind = window.Owner as Window ?? window;

        window.KeyPressQwerty(key, RawInputModifiers.None);
        // A key that answers the prompt closes it on the way down, and comes up over the window behind.
        (window.IsVisible ? window : behind).KeyReleaseQwerty(key, RawInputModifiers.None);

        Dispatcher.UIThread.RunJobs();
    }
}
