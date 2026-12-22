using Avalonia.Controls.Primitives;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Erdmier.TagStudioTagEditor.Presentation.Views.Editor;

/// <summary>The form for one tag (SDD §7.6). It looks after the keyboard: where the focus is, and what <c>Enter</c> does in the parent search.</summary>
public sealed partial class TagEditorView : UserControl
{
    /// <summary>Initialises the view from its XAML.</summary>
    public TagEditorView() => InitializeComponent();

    /// <inheritdoc />
    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);

        // Avalonia gives a new window no focus. Loaded, unlike attached, comes once the scroller has put the box in the tree.
        NameBox.Focus();
    }

    // Handled whether or not there is a match, so that the window's default button never sees the key.
    private void OnParentSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is TagEditorViewModel viewModel)
        {
            viewModel.AddFirstMatchCommand.Execute(null);
            e.Handled = true;
        }
    }

    // Adding a match or removing a parent takes the pressed button away, and the focus with it. The click comes before the command does that.
    private void OnParentListClick(object? sender, RoutedEventArgs e) => ParentSearchBox.Focus();

    // A radio or an eye is made afresh with its row, so the focus goes to the one that replaces it, once the command has run.
    private void OnToggleClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not ToggleButton { IsFocused: true } pressed)
        {
            return;
        }

        Type   kind = pressed.GetType();
        object key = RowKey(pressed);
        NavigationMethod method = pressed.Classes.Contains(":focus-visible") ? NavigationMethod.Tab : NavigationMethod.Unspecified;

        Dispatcher.UIThread.Post(() =>
        {
            UpdateLayout();

            this.GetVisualDescendants()
                .OfType<ToggleButton>()
                .FirstOrDefault(toggle => toggle.GetType() == kind && Equals(RowKey(toggle), key))
                ?.Focus(method);
        });
    }

    // What stays the same about a row when it is made afresh.
    private static object RowKey(ToggleButton toggle)
        => toggle.DataContext switch
        {
            EditedParent parent     => parent.Id,
            EditedCategory category => category.Id ?? -1,
            _                       => toggle
        };
}
