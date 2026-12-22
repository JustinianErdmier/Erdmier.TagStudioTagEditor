using Avalonia.Controls.Primitives;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Erdmier.TagStudioTagEditor.Presentation.Views.Editor;

/// <summary>The form for one tag (SDD §7.6). It looks after the keyboard: where the focus is, and what <c>Enter</c> does in the parent search.</summary>
public sealed partial class TagEditorView : UserControl
{
    /// <summary>Initialises the view from its XAML.</summary>
    public TagEditorView()
    {
        InitializeComponent();

        // On the way down, before a toggle or a button takes the key as a press of itself.
        AddHandler(KeyDownEvent, OnSaveKeyDown, RoutingStrategies.Tunnel);
    }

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

    // Typing, and adding a match, which empties the box, both change the text. The form may scroll, with the box at its bottom edge and the suggestions below it, out of sight: they
    // are brought in, as many as fit, and then the box, which stays in view whatever its suggestions need. A form that does not scroll has nothing to move.
    private void OnParentSearchChanged(object? sender, TextChangedEventArgs e)
    {
        // Not the binding's first value: the form opens at its top.
        if (!ParentSearchBox.IsFocused)
        {
            return;
        }

        AfterTheCommand(() =>
        {
            if (Suggestions.IsVisible)
            {
                Suggestions.BringIntoView();
                FormScroller.UpdateLayout();
            }

            ParentSearchBox.BringIntoView();
        });
    }

    // Enter on a check box, radio or eye saves, where it would otherwise undo the choice just made; so does Enter on a remove button that only holds the focus because a click or a removal
    // left it there, with no ring to say so. It is handled even when nothing can be saved; Space still presses.
    private void OnSaveKeyDown(object? sender, KeyEventArgs e)
    {
        bool saves = e.Source switch
        {
            ToggleButton  => true,
            Button button => button.Classes.Contains("remove") && !button.Classes.Contains(":focus-visible"),
            _             => false
        };

        if (e.Key != Key.Enter || !saves || DataContext is not TagEditorViewModel viewModel)
        {
            return;
        }

        e.Handled = true;

        if (viewModel.SaveCommand.CanExecute(null))
        {
            viewModel.SaveCommand.Execute(null);
        }
    }

    // Adding a match takes the pressed button away, and the focus with it. The click comes before the command does that.
    private void OnMatchClick(object? sender, RoutedEventArgs e) => ParentSearchBox.Focus();

    // The focus goes to the remove button that takes this one's place, or to the last one left. Going to the search box instead would scroll the form to it.
    private void OnRemoveClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button pressed)
        {
            return;
        }

        int row = RemoveButtons().IndexOf(pressed);
        NavigationMethod method = FocusMethod(pressed);

        AfterTheCommand(() =>
        {
            List<Button> left = RemoveButtons();

            if (left.Count == 0)
            {
                ParentSearchBox.Focus(method);
            }
            else
            {
                left[Math.Min(row, left.Count - 1)].Focus(method);
            }
        });
    }

    // A radio or an eye is made afresh with its row, so the focus goes to the one that replaces it.
    private void OnToggleClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not ToggleButton { IsFocused: true } pressed)
        {
            return;
        }

        Type   kind = pressed.GetType();
        object key = RowKey(pressed);
        NavigationMethod method = FocusMethod(pressed);

        AfterTheCommand(() => this.GetVisualDescendants()
                                  .OfType<ToggleButton>()
                                  .FirstOrDefault(toggle => toggle.GetType() == kind && Equals(RowKey(toggle), key))
                                  ?.Focus(method));
    }

    private List<Button> RemoveButtons() => this.GetVisualDescendants().OfType<Button>().Where(button => button.Classes.Contains("remove")).ToList();

    // A click reaches its handler before the command runs, so what needs the new rows waits for them.
    private void AfterTheCommand(Action action)
        => Dispatcher.UIThread.Post(() =>
        {
            UpdateLayout();

            action();
        });

    // Keeps the focus ring for someone who was using the keyboard, and only for them.
    private static NavigationMethod FocusMethod(Control pressed) => pressed.Classes.Contains(":focus-visible") ? NavigationMethod.Tab : NavigationMethod.Unspecified;

    // What stays the same about a row when it is made afresh.
    private static object RowKey(ToggleButton toggle)
        => toggle.DataContext switch
        {
            EditedParent parent     => parent.Id,
            EditedCategory category => category.Id ?? -1,
            _                       => toggle
        };
}
