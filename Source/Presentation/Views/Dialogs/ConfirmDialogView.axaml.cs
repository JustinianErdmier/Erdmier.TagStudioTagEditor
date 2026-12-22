namespace Erdmier.TagStudioTagEditor.Presentation.Views.Dialogs;

/// <summary>A prompt's heading, detail and buttons. It takes the window it sits in, so the window carries no logic of its own.</summary>
public sealed partial class ConfirmDialogView : UserControl
{
    /// <summary>Initialises the view from its XAML.</summary>
    public ConfirmDialogView() => InitializeComponent();

    /// <inheritdoc />
    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);

        // Avalonia gives a new window no focus. With no default button, the prompt takes it itself: a focused button would answer to Enter.
        if (DataContext is ConfirmDialogViewModel viewModel && !viewModel.Buttons.Any(button => button.IsDefault))
        {
            Focus();
        }
    }

    // The kind picks the colours through a style class, as a template has no other way to choose between brushes.
    private static void OnButtonContextChanged(object? sender, EventArgs e)
    {
        if (sender is Button { DataContext: DialogButton button } view)
        {
            view.Classes.Set("primary", button.Kind == DialogButtonKind.Primary);
            view.Classes.Set("destructive", button.Kind == DialogButtonKind.Destructive);
            view.Classes.Set("plain", button.Kind == DialogButtonKind.Plain);
        }
    }

    private void OnButtonClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: DialogButton button } && DataContext is ConfirmDialogViewModel viewModel)
        {
            viewModel.ChooseCommand.Execute(button);
        }
    }
}
