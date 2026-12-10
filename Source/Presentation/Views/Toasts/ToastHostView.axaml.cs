namespace Erdmier.TagStudioTagEditor.Presentation.Views.Toasts;

/// <summary>The toast stack at the canvas's top right. Only the toasts take clicks; the rest lets them through.</summary>
public sealed partial class ToastHostView : UserControl
{
    /// <summary>Initialises the view from its XAML.</summary>
    public ToastHostView() => InitializeComponent();

    private void OnToastPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is Border { DataContext: Toast toast } && DataContext is ToastHostViewModel viewModel)
        {
            viewModel.DismissCommand.Execute(toast);
        }
    }
}
