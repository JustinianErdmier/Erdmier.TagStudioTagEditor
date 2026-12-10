namespace Erdmier.TagStudioTagEditor.Presentation.Views.Toasts;

/// <summary>The toast stack at the canvas's top right. Only the toasts take clicks; the rest lets them through.</summary>
public sealed partial class ToastHostView : UserControl
{
    /// <summary>Initialises the view from its XAML.</summary>
    public ToastHostView() => InitializeComponent();

    // The kind picks the colours through a style class, as a template has no other way to choose between three brushes.
    private static void OnToastContextChanged(object? sender, EventArgs e)
    {
        if (sender is Border { DataContext: Toast toast } border)
        {
            border.Classes.Set("success", toast.Kind == ToastKind.Success);
            border.Classes.Set("warning", toast.Kind == ToastKind.Warning);
            border.Classes.Set("error", toast.Kind == ToastKind.Error);
        }
    }

    private void OnToastPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is Border { DataContext: Toast toast } && DataContext is ToastHostViewModel viewModel)
        {
            viewModel.DismissCommand.Execute(toast);
        }
    }
}
