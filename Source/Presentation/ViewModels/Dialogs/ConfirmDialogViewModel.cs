namespace Erdmier.TagStudioTagEditor.Presentation.ViewModels.Dialogs;

/// <summary>A prompt with a heading, an optional detail line and a row of buttons. Each prompt makes its own.</summary>
/// <param name="heading">The question.</param>
/// <param name="detail">The line under it, or <see langword="null" /> for none.</param>
/// <param name="buttons">The buttons, left to right.</param>
public sealed partial class ConfirmDialogViewModel(string heading, string? detail, IReadOnlyList<DialogButton> buttons) : ViewModelBase
{
    /// <summary>Initialises the view model for the XAML designer.</summary>
    public ConfirmDialogViewModel() : this(Strings.DiscardHeading, detail: null, [ new DialogButton(Strings.DiscardSave, DialogButtonKind.Primary, IsDefault: true) ])
    {
    }

    /// <summary>Gets the question.</summary>
    public string Heading { get; } = heading;

    /// <summary>Gets the line under the question, or <see langword="null" /> for none.</summary>
    public string? Detail { get; } = detail;

    /// <summary>Gets whether there is a detail line to show.</summary>
    public bool HasDetail => !string.IsNullOrEmpty(Detail);

    /// <summary>Gets the buttons, left to right.</summary>
    public IReadOnlyList<DialogButton> Buttons { get; } = buttons;

    /// <summary>Gets the button that was pressed, or <see langword="null" /> if the prompt was closed without one.</summary>
    public DialogButton? Chosen { get; private set; }

    /// <summary>Raised when a button has been pressed and the prompt should close.</summary>
    public event EventHandler? CloseRequested;

    [ RelayCommand ]
    private void Choose(DialogButton button)
    {
        if (!button.IsEnabled)
        {
            return;
        }

        Chosen = button;

        CloseRequested?.Invoke(this, EventArgs.Empty);
    }
}
