namespace Erdmier.TagStudioTagEditor.Presentation.Views.Graph;

/// <summary>The graph canvas with a thin progress bar over its top edge while a layout takes long. It tells its view model the canvas's size and nothing else.</summary>
public sealed partial class GraphView : UserControl
{
    /// <summary>Initialises the view from its XAML.</summary>
    public GraphView()
    {
        InitializeComponent();

        Surface.SizeChanged += OnSurfaceSizeChanged;
    }

    private void OnSurfaceSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (DataContext is GraphViewModel viewModel)
        {
            viewModel.ResizeCommand.Execute(e.NewSize);
        }
    }
}
