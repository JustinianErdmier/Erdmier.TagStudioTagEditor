namespace Erdmier.TagStudioTagEditor.Presentation.Views.Graph;

/// <summary>The graph canvas with a thin progress bar over its top edge while a layout takes long. It tells its view model the canvas's size and passes on what the canvas asks for.</summary>
public sealed partial class GraphView : UserControl
{
    /// <summary>Initialises the view from its XAML.</summary>
    public GraphView()
    {
        InitializeComponent();

        Surface.SizeChanged += OnSurfaceSizeChanged;
        Surface.EditRequested += (_, _) => (DataContext as GraphViewModel)?.RequestEdit();
        Surface.DeleteRequested += (_, _) => (DataContext as GraphViewModel)?.RequestDelete();
    }

    private void OnSurfaceSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (DataContext is GraphViewModel viewModel)
        {
            viewModel.ResizeCommand.Execute(e.NewSize);
        }
    }
}
