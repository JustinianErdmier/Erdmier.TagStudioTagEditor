using CommunityToolkit.Mvvm.Input;

using Erdmier.TagStudioTagEditor.Infrastructure.Storage;
using Erdmier.TagStudioTagEditor.Presentation.Composition;

namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Views.Shell;

/// <summary>A shown main window over the real services in a temporary folder, with only the dialogues substituted. A test drives it with real clicks and keys.</summary>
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

        TagCommands tags = new(Documents, View, Dialogs, sender, Toasts);

        Toolbar = new ToolbarViewModel(View, tags);

        Window = new MainWindow
        {
            DataContext = new MainWindowViewModel(Documents, View, new MenuBarViewModel(Documents), Toolbar, new CanvasOverlayViewModel(Documents, tags), new SidebarViewModel(Documents, View, tags), new GraphContextMenuViewModel(tags), Toasts)
        };

        Window.Show();
        Dispatcher.UIThread.RunJobs();
    }

    public IDialogService Dialogs { get; } = Substitute.For<IDialogService>();

    public GraphViewModel View { get; }

    public ToastHostViewModel Toasts { get; }

    public ToolbarViewModel Toolbar { get; }

    public DocumentService Documents { get; }

    public MainWindow Window { get; }

    /// <summary>Gets a path in the test's own folder.</summary>
    public string PathOf(string fileName) => Path.Combine(_folder, fileName);

    /// <summary>Presses a key chord and lets go.</summary>
    public void Chord(PhysicalKey key, RawInputModifiers modifiers)
    {
        Window.KeyPressQwerty(key, modifiers);
        Window.KeyReleaseQwerty(key, modifiers);

        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Clicks the button labelled <paramref name="label" />.</summary>
    public void ClickButton(string label) => DialogProbe.Click(Window, label);

    /// <summary>Clicks a File menu item.</summary>
    public void ClickItem(string header) => ShellProbe.Click(Window, ShellProbe.Item(Window, header));

    /// <summary>Waits, as a user would, until what the last action started has ended: the file commands, with the layouts they wait for, and a layout button's switch.</summary>
    public async Task SettleAsync()
    {
        Dispatcher.UIThread.RunJobs();

        foreach (IAsyncRelayCommand command in new IAsyncRelayCommand[] { Documents.NewCommand, Documents.OpenCommand, Documents.SaveCommand, Documents.SaveAsCommand, Documents.CloseCommand, Documents.LoadDemoCommand, Toolbar.SwitchLayoutCommand })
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
