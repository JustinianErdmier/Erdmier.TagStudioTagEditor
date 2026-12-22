using Avalonia.Threading;

namespace Erdmier.TagStudioTagEditor.Presentation.Common;

/// <summary>
/// Takes away the repeats of a held <c>Enter</c>, in every window, so that one press does one thing: without this, holding it on the canvas opens the tag editor, saves it and
/// opens it again for as long as it is held. Avalonia does not tell a repeat from a press, and the key may come up over another window than it went down over, so what is down is
/// kept here for the whole app. It belongs to the UI thread.
/// </summary>
public static class HeldEnter
{
    private static bool _isDown;

    // The windows that have the activation.
    private static readonly HashSet<WindowBase> Active = [];

    // The key-down last seen: from a popup with a window of its own, one event passes through two top levels.
    private static KeyEventArgs? _last;

    static HeldEnter()
    {
        // At the top of the route, so that a repeat is handled before anything can act on it.
        InputElement.KeyDownEvent.AddClassHandler<TopLevel>(OnKeyDown, RoutingStrategies.Tunnel, handledEventsToo: true);
        InputElement.KeyUpEvent.AddClassHandler<TopLevel>(OnKeyUp, RoutingStrategies.Tunnel, handledEventsToo: true);
        WindowBase.IsActiveProperty.Changed.AddClassHandler<WindowBase>(OnActivation);
    }

    /// <summary>Starts watching, once for the process however often it is called.</summary>
    public static void Watch()
    {
        // The static constructor does the work.
    }

    /// <summary>Forgets every window and key seen, so that the next <c>Enter</c> key-down is a press.</summary>
    internal static void Forget()
    {
        Release();
        Active.Clear();
    }

    private static void Release()
    {
        _isDown = false;
        _last = null;
    }

    private static void OnKeyDown(TopLevel sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || ReferenceEquals(e, _last))
        {
            return;
        }

        _last = e;

        if (_isDown)
        {
            e.Handled = true;
        }

        _isDown = true;
    }

    private static void OnKeyUp(TopLevel sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            Release();
        }
    }

    // A key that comes up while another app has the keyboard is never heard. A dialogue opening or closing also moves the activation, but to another of the app's windows at once,
    // so the question of whether any has it is left until that has happened.
    private static void OnActivation(WindowBase window, AvaloniaPropertyChangedEventArgs change)
    {
        if (window.IsActive)
        {
            Active.Add(window);

            return;
        }

        Active.Remove(window);

        Dispatcher.UIThread.Post(() =>
        {
            // A window that closed without losing the activation first no longer counts.
            Active.RemoveWhere(each => !each.IsVisible);

            if (Active.Count == 0)
            {
                Release();
            }
        });
    }
}
