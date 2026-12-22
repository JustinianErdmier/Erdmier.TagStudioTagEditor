using Avalonia.Controls.Primitives;

namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Views.Editor;

public sealed class TagEditorViewTests
{
    private static TagGraph Graph(int parents = 2)
    {
        Tag[] tags =
        [
            new Tag { Id = 999, Name = "Child", IsCategory = true },
            .. Enumerable.Range(1000, parents).Select(id => new Tag { Id = id, Name = $"Parent {id}", IsCategory = id == 1000 })
        ];

        return TagGraph.From(tags, tags.Skip(1).Select(parent => new TagLink(999, parent.Id)));
    }

    private static Window Show(TagEditorViewModel viewModel, double? height = null)
    {
        Window window = new() { Content = viewModel };

        if (height is { } fixedHeight)
        {
            window.Width = 400;
            window.Height = fixedHeight;
        }
        else
        {
            window.SizeToContent = SizeToContent.WidthAndHeight;
        }

        window.Show();
        HeadlessFrames.Settle();

        return window;
    }

    private static IEnumerable<T> Shown<T>(Window window) where T : Control => window.GetVisualDescendants().OfType<T>().Where(control => control.IsEffectivelyVisible);

    private static TextBox Box(Window window, string hint) => Shown<TextBox>(window).Single(box => box.PlaceholderText == hint);

    private static Control? Focused(Window window) => window.FocusManager?.GetFocusedElement() as Control;

    // Scrolls the control into view and clicks its middle.
    private static void Click(Window window, Control control)
    {
        control.BringIntoView();
        HeadlessFrames.Settle();

        Point point = DialogProbe.CentreOf(window, control);

        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        HeadlessFrames.Settle();
    }

    private static void Press(Window window, PhysicalKey key)
    {
        DialogProbe.Press(window, key);
        HeadlessFrames.Settle();
    }

    private static List<RadioButton> Radios(Window window) => Shown<RadioButton>(window).ToList();

    private static List<Button> Removes(Window window) => Shown<Button>(window).Where(button => Equals(button.Content, "×")).ToList();

    private static List<ToggleButton> Eyes(Window window) => Shown<ToggleButton>(window).Where(toggle => toggle.Classes.Contains("eye")).ToList();

    [ Fact ]
    public Task NameHasTheFocus()
        => HeadlessSession.RunAsync(() =>
        {
            TagEditorViewModel viewModel = new(Graph(), tagId: null, parentId: null);
            Window window = Show(viewModel);

            Focused(window).ShouldBe(Box(window, Strings.NameHint));

            window.KeyTextInput("Lorry");

            viewModel.Name.ShouldBe("Lorry");

            window.Close();
        });

    [ Fact ]
    public Task EnterSaves()
        => HeadlessSession.RunAsync(() =>
        {
            TagEditorViewModel viewModel = new(Graph(), tagId: null, parentId: null);
            Window window = Show(viewModel);

            Press(window, PhysicalKey.Enter);

            viewModel.Draft.ShouldBeNull("a blank name cannot be saved");

            window.KeyTextInput("Lorry");
            HeadlessFrames.Settle();
            Press(window, PhysicalKey.Enter);

            viewModel.Draft.ShouldNotBeNull().Name.ShouldBe("Lorry");

            window.Close();
        });

    [ Fact ]
    public Task EscapeCancels()
        => HeadlessSession.RunAsync(() =>
        {
            TagEditorViewModel viewModel = new(Graph(), tagId: 999, parentId: null);
            Window window = Show(viewModel);
            bool closed = false;
            viewModel.CloseRequested += (_, _) => closed = true;

            Press(window, PhysicalKey.Escape);

            closed.ShouldBeTrue();
            viewModel.Draft.ShouldBeNull();

            window.Close();
        });

    [ Fact ]
    public Task EnterInTheParentSearchAddsTheFirstMatch()
        => HeadlessSession.RunAsync(() =>
        {
            TagEditorViewModel viewModel = new(Graph(), tagId: null, parentId: null);
            viewModel.Name = "Lorry";
            Window window = Show(viewModel);
            Box(window, Strings.ParentHint).Focus();

            window.KeyTextInput("zzz");
            HeadlessFrames.Settle();

            Shown<TextBlock>(window).Select(text => text.Text).ShouldContain(Strings.NoMatches);

            Press(window, PhysicalKey.Enter);

            viewModel.Parents.ShouldBeEmpty();
            viewModel.Draft.ShouldBeNull();

            viewModel.ParentSearch = "parent";
            HeadlessFrames.Settle();
            Press(window, PhysicalKey.Enter);

            viewModel.Parents.Select(parent => parent.Id).ShouldBe([ 1000 ]);
            viewModel.Draft.ShouldBeNull();
            Focused(window).ShouldBe(Box(window, Strings.ParentHint));

            window.Close();
        });

    [ Fact ]
    public Task AddingAMatchPutsTheFocusInTheParentSearch()
        => HeadlessSession.RunAsync(() =>
        {
            TagEditorViewModel viewModel = new(Graph(), tagId: null, parentId: null);
            Window window = Show(viewModel);
            viewModel.ParentSearch = "parent";
            HeadlessFrames.Settle();

            Click(window, DialogProbe.ButtonLabelled(window, "Parent 1001"));

            viewModel.Parents.Select(parent => parent.Id).ShouldBe([ 1001 ]);
            Focused(window).ShouldBe(Box(window, Strings.ParentHint));

            window.Close();
        });

    [ Fact ]
    public Task RemovingAParentPutsTheFocusInTheParentSearch()
        => HeadlessSession.RunAsync(() =>
        {
            TagEditorViewModel viewModel = new(Graph(), tagId: 999, parentId: null);
            Window window = Show(viewModel);

            Click(window, Removes(window)[0]);

            viewModel.Parents.Select(parent => parent.Id).ShouldBe([ 1001 ]);
            Focused(window).ShouldBe(Box(window, Strings.ParentHint));

            window.Close();
        });

    [ Fact ]
    public Task ClickingTheRadioTwiceClearsIt()
        => HeadlessSession.RunAsync(() =>
        {
            TagEditorViewModel viewModel = new(Graph(), tagId: 999, parentId: null);
            Window window = Show(viewModel);

            Click(window, Radios(window)[0]);

            viewModel.Parents[0].IsDisambiguating.ShouldBeTrue();
            Radios(window).Select(radio => radio.IsChecked).ShouldBe([ true, false ]);

            Click(window, Radios(window)[0]);

            viewModel.Parents[0].IsDisambiguating.ShouldBeFalse();
            Radios(window).Select(radio => radio.IsChecked).ShouldBe([ false, false ]);

            window.Close();
        });

    [ Fact ]
    public Task TogglingFromTheKeyboardKeepsTheFocus()
        => HeadlessSession.RunAsync(() =>
        {
            TagEditorViewModel viewModel = new(Graph(), tagId: 999, parentId: null);
            Window window = Show(viewModel);

            Radios(window)[1].Focus(NavigationMethod.Tab);
            Press(window, PhysicalKey.Space);

            viewModel.Parents[1].IsDisambiguating.ShouldBeTrue();
            Focused(window).ShouldBe(Radios(window)[1]);

            Eyes(window)[1].Focus(NavigationMethod.Tab);
            Press(window, PhysicalKey.Space);

            viewModel.Categories[1].IsShown.ShouldBeFalse();
            Eyes(window)[1].IsChecked.ShouldBe(false);
            Focused(window).ShouldBe(Eyes(window)[1]);

            window.Close();
        });

    [ Fact ]
    public Task TabReachesEveryMatchRemoveRadioAndEye()
        => HeadlessSession.RunAsync(() =>
        {
            TagEditorViewModel viewModel = new(Graph(parents: 3), tagId: 999, parentId: null);
            viewModel.RemoveParentCommand.Execute(1002);
            viewModel.ParentSearch = "parent";
            Window window = Show(viewModel);
            List<Control> reached = [];

            for (int press = 0; press < 30; press++)
            {
                Press(window, PhysicalKey.Tab);
                reached.Add(Focused(window)!);
            }

            Control[] expected = [ .. Radios(window), .. Removes(window), .. Eyes(window), DialogProbe.ButtonLabelled(window, "Parent 1002") ];
            expected.Length.ShouldBe(7);
            expected.ShouldAllBe(control => reached.Contains(control));

            window.Close();
        });

    [ Fact ]
    public Task SymbolButtonsHaveNames()
        => HeadlessSession.RunAsync(() =>
        {
            Window window = Show(new TagEditorViewModel(Graph(), tagId: 999, parentId: null));

            Removes(window).Count.ShouldBe(2);
            Eyes(window).Count.ShouldBe(2);

            foreach (Button remove in Removes(window))
            {
                Avalonia.Automation.AutomationProperties.GetName(remove).ShouldBe(Strings.RemoveParent);
                ToolTip.GetTip(remove).ShouldBe(Strings.RemoveParent);
            }

            foreach (ToggleButton eye in Eyes(window))
            {
                Avalonia.Automation.AutomationProperties.GetName(eye).ShouldBe(Strings.VisibilityTip);
                ToolTip.GetTip(eye).ShouldBe(Strings.VisibilityTip);
            }

            window.Close();
        });

    [ Fact ]
    public Task TheButtonsStayInViewWithManyParents()
        => HeadlessSession.RunAsync(() =>
        {
            Window window = Show(new TagEditorViewModel(Graph(parents: 30), tagId: 999, parentId: null), height: 600);

            foreach (string label in new[] { Strings.Cancel, Strings.SaveChanges })
            {
                Button button = DialogProbe.ButtonLabelled(window, label);
                Point bottom = button.TranslatePoint(new Point(0, button.Bounds.Height), window)!.Value;

                button.Bounds.Height.ShouldBeGreaterThan(0);
                bottom.Y.ShouldBeLessThanOrEqualTo(600);
                window.InputHitTest(DialogProbe.CentreOf(window, button)).ShouldNotBeNull();
            }

            ScrollViewer scroller = Shown<ScrollViewer>(window).First();
            scroller.Extent.Height.ShouldBeGreaterThan(scroller.Viewport.Height);

            window.Close();
        });
}
