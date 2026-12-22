using CommunityToolkit.Mvvm.Input;

using Erdmier.TagStudioTagEditor.Application.Common.Abstractions;
using Erdmier.TagStudioTagEditor.Infrastructure.Storage;
using Erdmier.TagStudioTagEditor.Presentation.Composition;

namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Views.Shell;

/// <summary>
/// A shown main window over the real services in a temporary folder, with only the dialogues substituted, and of those the tag editor can be made real. A test drives it with real
/// clicks and keys.
/// </summary>
internal sealed class AcceptanceHost : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "TagStudioTagEditorTests-" + Guid.NewGuid().ToString("N"));
    private readonly ServiceProvider _services;

    public AcceptanceHost()
    {
        Directory.CreateDirectory(_folder);

        _services = PresentationCompositionRoot.BuildServiceProvider(new AppDataPaths(_folder));

        View = _services.GetRequiredService<GraphViewModel>();
        Toasts = _services.GetRequiredService<ToastHostViewModel>();
        ISender sender = _services.GetRequiredService<ISender>();

        Documents = new DocumentService(sender, Dialogs, Toasts, View, _services.GetRequiredService<ILogger<DocumentService>>());

        Tags = new TagCommands(Documents, View, Dialogs, sender, Toasts);

        Toolbar = new ToolbarViewModel(View, Tags);

        Window = new MainWindow
        {
            DataContext = new MainWindowViewModel(Documents, View, new MenuBarViewModel(Documents), Toolbar, new CanvasOverlayViewModel(Documents, Tags), new SidebarViewModel(Documents, View, Tags), new GraphContextMenuViewModel(Tags), Toasts)
        };

        Window.Show();
        Dispatcher.UIThread.RunJobs();
    }

    public IDialogService Dialogs { get; } = Substitute.For<IDialogService>();

    public GraphViewModel View { get; }

    public ToastHostViewModel Toasts { get; }

    public ToolbarViewModel Toolbar { get; }

    public DocumentService Documents { get; }

    public TagCommands Tags { get; }

    public MainWindow Window { get; }

    public GraphCanvas Canvas => Window.GetVisualDescendants().OfType<GraphCanvas>().Single();

    /// <summary>Gets the dialogue that is open over the window.</summary>
    public Window Dialog => Window.OwnedWindows.ShouldHaveSingleItem();

    /// <summary>Gets a path in the test's own folder.</summary>
    public string PathOf(string fileName) => Path.Combine(_folder, fileName);

    /// <summary>Presses a key chord and lets go.</summary>
    public void Chord(PhysicalKey key, RawInputModifiers modifiers)
    {
        Window.KeyPressQwerty(key, modifiers);
        Window.KeyReleaseQwerty(key, modifiers);

        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Clicks the button labelled <paramref name="label" /> that is on screen: the start message keeps its hidden buttons in the tree.</summary>
    public void ClickButton(string label)
        => Click(DialogProbe.CentreOf(Window, Window.GetVisualDescendants().OfType<Button>().Single(button => button.IsEffectivelyVisible && Equals(button.Content, label))));

    /// <summary>Moves the pointer to a point of the window and clicks there.</summary>
    public void Click(Point point)
    {
        Window.MouseMove(point);
        Window.MouseDown(point, MouseButton.Left);
        HeadlessFrames.Settle();
        Window.MouseUp(point, MouseButton.Left);
        HeadlessFrames.Settle();
    }

    /// <summary>Gets where a tag's centre is in the window.</summary>
    public Point CentreOf(int id)
    {
        Point2 centre = View.Viewport.ToScreen(View.Scene!.Positions[id]);

        return Canvas.TranslatePoint(new Point(centre.X, centre.Y), Window)!.Value;
    }

    /// <summary>Pans, keeping the zoom, until a tag is in the middle of the canvas and clear of everything over it, then clicks it.</summary>
    public void Select(int id)
    {
        Point2 centre = View.Scene!.Positions[id];
        double zoom = View.Viewport.Zoom;

        View.Viewport = new GraphViewport(zoom, Canvas.Bounds.Width / 2 - centre.X * zoom, Canvas.Bounds.Height / 2 - centre.Y * zoom);
        HeadlessFrames.Settle();

        Click(CentreOf(id));

        View.SelectedTagId.ShouldBe(id);
    }

    /// <summary>Makes the tag editor the real one over this window.</summary>
    public void UseRealEditor()
    {
        DialogService dialogs = new(() => Window, _services.GetRequiredService<IGraphStore>());

        Dialogs.EditTagAsync(Arg.Any<TagGraph>(), Arg.Any<int?>(), Arg.Any<int?>())
               .Returns(call => dialogs.EditTagAsync(call.Arg<TagGraph>(), call.ArgAt<int?>(1), call.ArgAt<int?>(2)));
    }

    /// <summary>Presses <c>Enter</c> on a tag, selecting it first if it is not, which opens its editor. A second click on a selected tag would be a double-click.</summary>
    public void Edit(int id)
    {
        if (View.SelectedTagId != id)
        {
            Select(id);
        }

        Window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        HeadlessFrames.Settle();

        // The key comes up once the dialogue is open.
        Window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        HeadlessFrames.Settle();
    }

    /// <summary>Clicks a control of the open dialogue, scrolling to it first.</summary>
    public void ClickInDialog(Control control)
    {
        Window dialog = Dialog;

        control.BringIntoView();
        HeadlessFrames.Settle();

        Point point = DialogProbe.CentreOf(dialog, control);

        dialog.MouseDown(point, MouseButton.Left);
        dialog.MouseUp(point, MouseButton.Left);
        HeadlessFrames.Settle();
    }

    /// <summary>Replaces what one of the editor's text boxes holds, by selecting it all and typing.</summary>
    public void Type(string hint, string text)
    {
        Window dialog = Dialog;

        ClickInDialog(dialog.GetVisualDescendants().OfType<TextBox>().Single(box => box.PlaceholderText == hint));

        dialog.KeyPressQwerty(PhysicalKey.A, RawInputModifiers.Control);
        dialog.KeyReleaseQwerty(PhysicalKey.A, RawInputModifiers.Control);
        dialog.KeyTextInput(text);
        HeadlessFrames.Settle();
    }

    /// <summary>Presses <c>Enter</c> in the editor, and waits until the edit it saves has been made and laid out.</summary>
    public async Task SaveEditorAsync()
    {
        DialogProbe.Press(Dialog, PhysicalKey.Enter);

        Window.OwnedWindows.ShouldBeEmpty();

        await SettleAsync();
    }

    /// <summary>Clicks a File menu item.</summary>
    public void ClickItem(string header) => ShellProbe.Click(Window, ShellProbe.Item(Window, header));

    /// <summary>
    /// Waits, as a user would, until what the last action started has ended: the file and tag commands, with the layouts they wait for, and a layout button's switch. A command whose
    /// dialogue is still open has not ended, so this is for after it has closed.
    /// </summary>
    public async Task SettleAsync()
    {
        Dispatcher.UIThread.RunJobs();

        foreach (IAsyncRelayCommand command in new IAsyncRelayCommand[] { Documents.NewCommand, Documents.OpenCommand, Documents.SaveCommand, Documents.SaveAsCommand, Documents.CloseCommand, Documents.LoadDemoCommand, Tags.NewTagCommand, Tags.EditTagCommand, Toolbar.SwitchLayoutCommand })
        {
            if (command.ExecutionTask is { } running)
            {
                await running.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);
            }
        }

        HeadlessFrames.Settle();
    }

    /// <summary>Gets the texts shown in the window.</summary>
    public IEnumerable<string?> Texts() => Window.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible).Select(text => text.Text);

    public void Dispose()
    {
        Window.Close();
        _services.Dispose();

        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }
}
