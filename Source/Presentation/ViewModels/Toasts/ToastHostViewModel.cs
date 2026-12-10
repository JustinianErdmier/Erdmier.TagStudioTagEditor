using System.Collections.ObjectModel;

namespace Erdmier.TagStudioTagEditor.Presentation.ViewModels.Toasts;

/// <summary>The toast stack (SDD §7.8). Each toast goes three seconds after it was shown, or when clicked. It belongs to the UI thread.</summary>
public sealed partial class ToastHostViewModel : ViewModelBase, IToastService
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(3);

    private readonly TimeProvider _timeProvider;

    /// <summary>Initialises the view model for the XAML designer.</summary>
    public ToastHostViewModel() : this(TimeProvider.System)
    {
    }

    /// <summary>Initialises the view model.</summary>
    /// <param name="timeProvider">The clock the toasts' three seconds run on.</param>
    [ ActivatorUtilitiesConstructor ]
    public ToastHostViewModel(TimeProvider timeProvider) => _timeProvider = timeProvider;

    /// <summary>Gets the toasts on show, the newest last.</summary>
    public ObservableCollection<Toast> Toasts { get; } = [];

    /// <inheritdoc />
    public void Show(ToastKind kind, string message)
    {
        Toast toast = new(kind, message);

        Toasts.Add(toast);

        _ = ExpireAsync(toast);
    }

    // Each toast has its own wait, so the others' coming and going cannot change when it goes. The wait resumes on the UI thread.
    private async Task ExpireAsync(Toast toast)
    {
        await Task.Delay(Lifetime, _timeProvider);

        Dismiss(toast);
    }

    [ RelayCommand ]
    private void Dismiss(Toast toast) => Toasts.Remove(toast);
}
