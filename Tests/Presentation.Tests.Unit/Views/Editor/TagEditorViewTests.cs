using Avalonia.Controls.Primitives;

using Path = Avalonia.Controls.Shapes.Path;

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

    private static Button Match(Window window, string label)
        => Shown<Button>(window).Single(button => button.Classes.Contains("match") && Avalonia.Automation.AutomationProperties.GetName(button) == label);

    private static CheckBox Check(Window window, string label) => Shown<CheckBox>(window).Single(box => Equals(box.Content, label));

    // The characters the text block lays out, which is what is drawn: an AccessText leaves out the underscore it takes as a key.
    private static string Drawn(TextBlock text)
        => string.Concat(text.TextLayout.TextLines.SelectMany(line => line.TextRuns).Select(run => run.Text.ToString()));

    private static ScrollViewer Form(Window window) => Shown<ScrollViewer>(window).First();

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

    [ Theory ]
    [ InlineData("checkbox") ]
    [ InlineData("radio") ]
    [ InlineData("eye") ]
    public Task EnterOnAToggleSavesTheChoice(string kind)
        => HeadlessSession.RunAsync(() =>
        {
            TagEditorViewModel viewModel = new(Graph(), tagId: 999, parentId: null);
            Window window = Show(viewModel);
            ToggleButton Toggle() => kind switch
            {
                "checkbox" => Check(window, Strings.IsHidden),
                "radio"    => Radios(window)[0],
                _          => Eyes(window)[1]
            };

            Click(window, Toggle());
            Focused(window).ShouldBe(Toggle());
            Press(window, PhysicalKey.Enter);

            TagDraft draft = viewModel.Draft.ShouldNotBeNull();

            switch (kind)
            {
                case "checkbox":
                    draft.IsHidden.ShouldBeTrue();

                    break;
                case "radio":
                    draft.DisambiguationId.ShouldBe(1000);

                    break;
                default:
                    draft.ExclusionIds.ShouldBe([ 1000 ]);

                    break;
            }

            window.Close();
        });

    [ Fact ]
    public Task EnterOnAToggleWithABlankNameDoesNothing()
        => HeadlessSession.RunAsync(() =>
        {
            TagEditorViewModel viewModel = new(Graph(), tagId: null, parentId: null);
            Window window = Show(viewModel);

            Check(window, Strings.IsHidden).Focus(NavigationMethod.Tab);
            Press(window, PhysicalKey.Enter);

            viewModel.IsHidden.ShouldBeFalse();
            viewModel.Draft.ShouldBeNull();

            window.Close();
        });

    [ Fact ]
    public Task EnterAfterClickingRemoveSaves()
        => HeadlessSession.RunAsync(() =>
        {
            TagEditorViewModel viewModel = new(Graph(parents: 3), tagId: 999, parentId: null);
            Window window = Show(viewModel);

            Click(window, Removes(window)[0]);
            Press(window, PhysicalKey.Enter);

            viewModel.Draft.ShouldNotBeNull().ParentIds.ShouldBe([ 1001, 1002 ]);

            window.Close();
        });

    [ Fact ]
    public Task EnterOnARemoveButtonReachedByTabRemoves()
        => HeadlessSession.RunAsync(() =>
        {
            TagEditorViewModel viewModel = new(Graph(parents: 3), tagId: 999, parentId: null);
            Window window = Show(viewModel);

            Removes(window)[0].Focus(NavigationMethod.Tab);
            Press(window, PhysicalKey.Enter);

            viewModel.Parents.Count.ShouldBe(2);
            viewModel.Draft.ShouldBeNull();

            window.Close();
        });

    [ Fact ]
    public Task EnterOnAMatchReachedByTabAddsIt()
        => HeadlessSession.RunAsync(() =>
        {
            TagEditorViewModel viewModel = new(Graph(), tagId: null, parentId: null);
            viewModel.Name = "Lorry";
            Window window = Show(viewModel);

            viewModel.ParentSearch = "parent";
            HeadlessFrames.Settle();
            // The second match, so that adding the first would not pass for it.
            Shown<Button>(window).Where(button => button.Classes.Contains("match")).ElementAt(1).Focus(NavigationMethod.Tab);
            Press(window, PhysicalKey.Enter);

            viewModel.Parents.Select(parent => parent.Id).ShouldBe([ 1001 ]);
            viewModel.Draft.ShouldBeNull();

            window.Close();
        });

    [ Fact ]
    public Task EnterOnCancelReachedByTabCancels()
        => HeadlessSession.RunAsync(() =>
        {
            TagEditorViewModel viewModel = new(Graph(), tagId: 999, parentId: null);
            int closed = 0;

            viewModel.CloseRequested += (_, _) => closed++;

            Window window = Show(viewModel);

            Shown<Button>(window).Single(button => Equals(button.Content, Strings.Cancel)).Focus(NavigationMethod.Tab);
            Press(window, PhysicalKey.Enter);

            closed.ShouldBe(1);
            viewModel.Draft.ShouldBeNull();

            window.Close();
        });

    [ Fact ]
    public Task AMatchIsDrawnWithItsUnderscores()
        => HeadlessSession.RunAsync(() =>
        {
            TagGraph graph = TagGraph.From([ new Tag { Id = 1000, Name = "sci_fi_cat" } ], []);
            TagEditorViewModel viewModel = new(graph, tagId: null, parentId: null);
            viewModel.ParentSearch = "sci";
            Window window = Show(viewModel);

            TextBlock text = Match(window, "sci_fi_cat").GetVisualDescendants().OfType<TextBlock>().Single();

            Drawn(text).ShouldBe("sci_fi_cat");
            text.TextTrimming.ShouldBe(TextTrimming.CharacterEllipsis);

            window.Close();
        });

    [ Fact ]
    public Task TheCheckBoxLabelsAreInTheControlColour()
        => HeadlessSession.RunAsync(() =>
        {
            Window window = Show(new TagEditorViewModel(Graph(), tagId: 999, parentId: null));
            Color expected = ((ISolidColorBrush) Avalonia.Application.Current!.FindResource("ControlTextBrush")!).Color;

            Color LabelOf(string label)
                => ((ISolidColorBrush) Check(window, label).GetVisualDescendants().OfType<TextBlock>().Single().Foreground!).Color;

            // Is Category is ticked and Is Hidden is not.
            LabelOf(Strings.IsCategory).ShouldBe(expected);
            LabelOf(Strings.IsHidden).ShouldBe(expected);

            foreach (string label in new[] { Strings.IsCategory, Strings.IsHidden })
            {
                Point point = DialogProbe.CentreOf(window, Check(window, label));

                window.MouseMove(point);
                HeadlessFrames.Settle();

                Check(window, label).IsPointerOver.ShouldBeTrue();
                LabelOf(label).ShouldBe(expected);

                window.MouseDown(point, MouseButton.Left);
                HeadlessFrames.Settle();

                LabelOf(label).ShouldBe(expected);

                window.MouseUp(point, MouseButton.Left);
                HeadlessFrames.Settle();
            }

            window.Close();
        });

    [ Fact ]
    public Task AHiddenRowIsFadedAndShowsTheClosedEye()
        => HeadlessSession.RunAsync(() =>
        {
            Window window = Show(new TagEditorViewModel(Graph(), tagId: 999, parentId: null));

            double OpacityOfRow(int row) => ((Grid) Eyes(window)[row].Parent!).Children.OfType<Border>().Single().Opacity;

            Geometry? ShapeOfRow(int row) => Eyes(window)[row].GetVisualDescendants().OfType<Path>().Single(path => path.IsVisible).Data;

            object? Shape(string key) => Avalonia.Application.Current!.FindResource(key);

            OpacityOfRow(1).ShouldBe(1);
            ShapeOfRow(1).ShouldBeSameAs(Shape("EyeGeometry"));

            Click(window, Eyes(window)[1]);

            OpacityOfRow(1).ShouldBe(0.5);
            ShapeOfRow(1).ShouldBeSameAs(Shape("EyeOffGeometry"));
            OpacityOfRow(0).ShouldBe(1);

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

            Click(window, Match(window, "Parent 1001"));

            viewModel.Parents.Select(parent => parent.Id).ShouldBe([ 1001 ]);
            Focused(window).ShouldBe(Box(window, Strings.ParentHint));

            window.Close();
        });

    [ Theory ]
    [ InlineData(0, 0) ]
    [ InlineData(1, 1) ]
    [ InlineData(2, 1) ]
    public Task RemovingAParentPutsTheFocusOnTheNextRemoveButton(int removed, int focused)
        => HeadlessSession.RunAsync(() =>
        {
            TagEditorViewModel viewModel = new(Graph(parents: 3), tagId: 999, parentId: null);
            Window window = Show(viewModel);

            Click(window, Removes(window)[removed]);

            viewModel.Parents.Count.ShouldBe(2);
            Focused(window).ShouldBe(Removes(window)[focused]);

            window.Close();
        });

    [ Fact ]
    public Task RemovingTheOnlyParentPutsTheFocusInTheParentSearch()
        => HeadlessSession.RunAsync(() =>
        {
            TagEditorViewModel viewModel = new(Graph(parents: 1), tagId: 999, parentId: null);
            Window window = Show(viewModel);

            Removes(window)[0].Focus(NavigationMethod.Tab);
            Press(window, PhysicalKey.Space);

            viewModel.Parents.ShouldBeEmpty();
            Focused(window).ShouldBe(Box(window, Strings.ParentHint));

            window.Close();
        });

    [ Fact ]
    public Task RemovingAParentDoesNotScrollTheForm()
        => HeadlessSession.RunAsync(() =>
        {
            TagEditorViewModel viewModel = new(Graph(parents: 14), tagId: 999, parentId: null);
            Window window = Show(viewModel, height: 600);
            Button remove = Removes(window)[2];
            remove.BringIntoView();
            HeadlessFrames.Settle();
            Vector offset = Form(window).Offset;

            Point point = DialogProbe.CentreOf(window, remove);
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            HeadlessFrames.Settle();

            viewModel.Parents.Count.ShouldBe(13);
            Form(window).Offset.ShouldBe(offset);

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

            Control[] expected = [ .. Radios(window), .. Removes(window), .. Eyes(window), Match(window, "Parent 1002") ];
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
                Visual hit = window.InputHitTest(DialogProbe.CentreOf(window, button)).ShouldBeAssignableTo<Visual>()!;
                hit.GetSelfAndVisualAncestors().ShouldContain(button);
            }

            ScrollViewer scroller = Shown<ScrollViewer>(window).First();
            scroller.Extent.Height.ShouldBeGreaterThan(scroller.Viewport.Height);

            window.Close();
        });

    private static Rect WithinScroller(ScrollViewer scroller, Control control)
        => new(control.TranslatePoint(default, scroller)!.Value, control.Bounds.Size);

    private static void ShouldBeInView(ScrollViewer scroller, Control control)
    {
        Rect rect = WithinScroller(scroller, control);

        rect.Top.ShouldBeGreaterThanOrEqualTo(-0.5);
        rect.Bottom.ShouldBeLessThanOrEqualTo(scroller.Viewport.Height + 0.5);
    }

    private static void TypeAndSettle(Window window, string text)
    {
        window.KeyTextInput(text);
        HeadlessFrames.Settle();
        HeadlessFrames.Settle();
    }

    [ Fact ]
    public Task AScrollingFormKeepsTheParentSearchAndItsSuggestionsInView()
        => HeadlessSession.RunAsync(() =>
        {
            Tag[]              tags = Enumerable.Range(1000, 20).Select(id => new Tag { Id = id, Name = $"Parent {id}" }).ToArray();
            TagEditorViewModel viewModel = new(TagGraph.From(tags, []), tagId: null, parentId: null);
            TagEditorView      view = new() { DataContext = viewModel };
            Window             window = new() { Width = 400, SizeToContent = SizeToContent.Height, MaxHeight = 400, Content = view };

            window.Show();
            HeadlessFrames.Settle();

            TextBox      search = view.FindControl<TextBox>("ParentSearchBox")!;
            ScrollViewer scroller = search.FindAncestorOfType<ScrollViewer>()!;

            search.Focus();
            HeadlessFrames.Settle();

            for (int added = 0; added < 10; added++)
            {
                TypeAndSettle(window, "Parent");
                window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
                window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
                HeadlessFrames.Settle();
                HeadlessFrames.Settle();

                ShouldBeInView(scroller, search);
            }

            viewModel.Parents.Count.ShouldBe(10);

            // The box at the bottom edge, as it is after scrolling no further than it takes to see it.
            scroller.Offset = new Vector(0, scroller.Offset.Y + WithinScroller(scroller, search).Bottom - scroller.Viewport.Height);
            HeadlessFrames.Settle();

            TypeAndSettle(window, "Parent");

            ShouldBeInView(scroller, search);
            ShouldBeInView(scroller, view.GetVisualDescendants().OfType<Button>().First(button => button.Classes.Contains("match")));

            // Ticking a box leaves the form where it is.
            scroller.Offset = default;
            HeadlessFrames.Settle();
            viewModel.IsHidden = true;
            HeadlessFrames.Settle();

            scroller.Offset.ShouldBe(default);
            window.Close();
        });
}
