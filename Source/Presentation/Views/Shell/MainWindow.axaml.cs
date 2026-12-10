namespace Erdmier.TagStudioTagEditor.Presentation.Views.Shell;

/// <summary>The main window: chrome only. Content regions are <c>UserControl</c> + view-model pairs resolved by the <see cref="ViewLocator" />.</summary>
public sealed partial class MainWindow : Window
{
    // Whether Alt is down, and whether a pointer has been pressed since it went down.
    private bool _altIsDown;
    private bool _pointerPressedWithAlt;

    // Whether the window has been allowed to close, so that closing it for good does not ask again.
    private bool _mayClose;

    static MainWindow()
    {
        // Class handlers run before the root's own, and so before the access-key handler that opens the menu when Alt comes up. Avalonia's handler ignores pointer presses, so
        // an Alt-drag on the canvas would open the File menu and take the focus the moment Alt is let go.
        KeyDownEvent.AddClassHandler<MainWindow>((window, e) => window.OnAltDown(e), RoutingStrategies.Tunnel, handledEventsToo: true);
        KeyUpEvent.AddClassHandler<MainWindow>((window, e) => window.OnAltUp(e), RoutingStrategies.Tunnel, handledEventsToo: true);
        PointerPressedEvent.AddClassHandler<MainWindow>((window, e) => window.OnPointerPress(e), RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    /// <summary>Initialises the window from its XAML.</summary>
    public MainWindow()
    {
        InitializeComponent();

        // Alt+Tab away: the window never sees Alt come up, so what it knew of Alt is let go.
        Deactivated += (_, _) => ForgetAlt();
    }

    private static bool IsAlt(KeyEventArgs e) => e.Key is Key.LeftAlt or Key.RightAlt;

    private void OnAltDown(KeyEventArgs e)
    {
        if (IsAlt(e) && !_altIsDown)
        {
            _altIsDown = true;
            _pointerPressedWithAlt = false;
        }
    }

    // Only a press that has Alt in it counts: after a lost Alt release, a later plain click is not an Alt-drag.
    private void OnPointerPress(PointerPressedEventArgs e)
    {
        if (_altIsDown && e.KeyModifiers.HasFlag(KeyModifiers.Alt))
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

        ForgetAlt();
    }

    private void ForgetAlt()
    {
        _altIsDown = false;
        _pointerPressedWithAlt = false;
    }

    /// <inheritdoc />
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);

        if (_mayClose || e.Cancel || DataContext is not MainWindowViewModel { Documents: { } documents })
        {
            return;
        }

        if (!documents.IsModified && !documents.IsBusy)
        {
            return;
        }

        // The prompt is a window of its own, so it is never opened from inside this event. A second close while a command runs, the prompt included, only stays closed.
        e.Cancel = true;

        if (!documents.IsBusy)
        {
            Avalonia.Threading.Dispatcher.UIThread.Post(() => ConfirmThenClose(documents));
        }
    }

    // An async void method, so that an exception reaches the dispatcher's unhandled-exception handling rather than a task nobody awaits. The window is closable again afterwards.
    private async void ConfirmThenClose(DocumentService documents)
    {
        if (await documents.ConfirmLeaveAsync())
        {
            _mayClose = true;

            Close();
        }
    }
}
