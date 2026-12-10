namespace Erdmier.TagStudioTagEditor.Presentation.Views.Shell;

/// <summary>The main window: chrome only. Content regions are <c>UserControl</c> + view-model pairs resolved by the <see cref="ViewLocator" />.</summary>
public sealed partial class MainWindow : Window
{
    // Whether Alt is down, and whether a pointer has been pressed since it went down.
    private bool _altIsDown;
    private bool _pointerPressedWithAlt;

    static MainWindow()
    {
        // Class handlers run before the root's own, and so before the access-key handler that opens the menu when Alt comes up. Avalonia's handler ignores pointer presses, so
        // an Alt-drag on the canvas would open the File menu and take the focus the moment Alt is let go.
        KeyDownEvent.AddClassHandler<MainWindow>((window, e) => window.OnAltDown(e), RoutingStrategies.Tunnel, handledEventsToo: true);
        KeyUpEvent.AddClassHandler<MainWindow>((window, e) => window.OnAltUp(e), RoutingStrategies.Tunnel, handledEventsToo: true);
        PointerPressedEvent.AddClassHandler<MainWindow>((window, _) => window.OnPointerPressed(), RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    /// <summary>Initialises the window from its XAML.</summary>
    public MainWindow() => InitializeComponent();

    private static bool IsAlt(KeyEventArgs e) => e.Key is Key.LeftAlt or Key.RightAlt;

    private void OnAltDown(KeyEventArgs e)
    {
        if (IsAlt(e) && !_altIsDown)
        {
            _altIsDown = true;
            _pointerPressedWithAlt = false;
        }
    }

    private void OnPointerPressed()
    {
        if (_altIsDown)
        {
            _pointerPressedWithAlt = true;
        }
    }

    // A tap of Alt opens the menu; an Alt that went up after a pointer press has been used for the pointer, and is swallowed.
    private void OnAltUp(KeyEventArgs e)
    {
        if (!IsAlt(e))
        {
            return;
        }

        if (_altIsDown && _pointerPressedWithAlt)
        {
            e.Handled = true;
        }

        _altIsDown = false;
        _pointerPressedWithAlt = false;
    }

    private void OnExitClick(object? sender, RoutedEventArgs e) => Close();
}