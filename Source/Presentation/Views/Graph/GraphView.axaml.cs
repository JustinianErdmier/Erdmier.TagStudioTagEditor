namespace Erdmier.TagStudioTagEditor.Presentation.Views.Graph;

/// <summary>The graph canvas with a thin progress bar over its top edge while a layout takes long. It tells its view model the canvas's size, passes on what the canvas asks for, and focuses it when asked.</summary>
public sealed partial class GraphView : UserControl
{
    // The view model whose requests for the focus are heard.
    private GraphViewModel? _viewModel;

    /// <summary>Initialises the view from its XAML.</summary>
    public GraphView()
    {
        InitializeComponent();

        Surface.SizeChanged += OnSurfaceSizeChanged;
        Surface.EditRequested += (_, _) => (DataContext as GraphViewModel)?.RequestEdit();
        Surface.DeleteRequested += (_, _) => (DataContext as GraphViewModel)?.RequestDelete();
    }

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (_viewModel is not null)
        {
            _viewModel.CanvasFocusRequested -= OnCanvasFocusRequested;
        }

        _viewModel = DataContext as GraphViewModel;

        if (_viewModel is not null)
        {
            _viewModel.CanvasFocusRequested += OnCanvasFocusRequested;
        }
    }

    private void OnCanvasFocusRequested(object? sender, EventArgs e) => Surface.Focus();

    private void OnSurfaceSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (DataContext is GraphViewModel viewModel)
        {
            viewModel.ResizeCommand.Execute(e.NewSize);
        }
    }
}
