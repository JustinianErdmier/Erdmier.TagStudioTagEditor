namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Views.Shell;

public sealed class MainWindowMenuTests
{
    private static string HeaderOf(string name)
        => name switch
        {
            "New"      => Strings.MenuNew,
            "Open"     => Strings.MenuOpen,
            "Save"     => Strings.MenuSave,
            "SaveAs"   => Strings.MenuSaveAs,
            "Close"    => Strings.MenuClose,
            "LoadDemo" => Strings.MenuLoadDemo,
            _          => throw new ArgumentOutOfRangeException(nameof(name))
        };

    // What each command leaves behind, from a document that is open, saved to a file and modified. Save asks nowhere; Save As asks where.
    private static void ShouldHaveRun(DocumentFixture f, string name)
    {
        switch (name)
        {
            case "New":
                f.Shown.ShouldContain((ToastKind.Success, Strings.ToastNew));

                break;
            case "Open":
                f.Opened.Count.ShouldBe(1);

                break;
            case "Save":
                f.Saves.Count.ShouldBe(1);
                f.SavePickedFor.ShouldBeEmpty();

                break;
            case "SaveAs":
                f.Saves.Count.ShouldBe(1);
                f.SavePickedFor.Count.ShouldBe(1);

                break;
            case "Close":
                f.Shown.ShouldContain((ToastKind.Success, Strings.ToastClosed));

                break;
            case "LoadDemo":
                f.Shown.ShouldContain((ToastKind.Success, Strings.ToastDemo));

                break;
        }
    }

    [ Theory ]
    [ InlineData("New") ]
    [ InlineData("Open") ]
    [ InlineData("Save") ]
    [ InlineData("SaveAs") ]
    [ InlineData("Close") ]
    [ InlineData("LoadDemo") ]
    public Task EachMenuItemRunsItsCommand(string name)
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.FileModifiedAsync();
            MainWindow window = ShellProbe.Show(f);

            ShellProbe.Click(window, ShellProbe.Item(window, HeaderOf(name)));

            ShouldHaveRun(f, name);

            ShellProbe.Close(window);
        });

    [ Theory ]
    [ InlineData("New", PhysicalKey.N, RawInputModifiers.Control) ]
    [ InlineData("Open", PhysicalKey.O, RawInputModifiers.Control) ]
    [ InlineData("Save", PhysicalKey.S, RawInputModifiers.Control) ]
    [ InlineData("SaveAs", PhysicalKey.S, RawInputModifiers.Control | RawInputModifiers.Shift) ]
    public Task EachShortcutRunsItsCommand(string name, PhysicalKey key, RawInputModifiers modifiers)
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.FileModifiedAsync();
            MainWindow window = ShellProbe.Show(f);

            // The menu is closed: its items are not in the tree to hear the keys.
            window.KeyPressQwerty(key, modifiers);
            window.KeyReleaseQwerty(key, modifiers);
            Dispatcher.UIThread.RunJobs();

            ShouldHaveRun(f, name);

            ShellProbe.Close(window);
        });

    [ Fact ]
    public Task ExitClosesTheWindow()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            MainWindow window = ShellProbe.Show(f);

            ShellProbe.Click(window, ShellProbe.Item(window, Strings.MenuExit));

            window.IsVisible.ShouldBeFalse();
        });

    [ Theory ]
    [ InlineData("New", true) ]
    [ InlineData("Open", true) ]
    [ InlineData("Save", false) ]
    [ InlineData("SaveAs", false) ]
    [ InlineData("Close", false) ]
    [ InlineData("LoadDemo", true) ]
    public Task ADisabledCommandGreysItsItem(string name, bool enabled)
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            MainWindow window = ShellProbe.Show(f);

            ShellProbe.Item(window, HeaderOf(name)).IsEffectivelyEnabled.ShouldBe(enabled);

            ShellProbe.Close(window);
        });

    [ Fact ]
    public Task TheItemsWakeWhenAGraphOpens()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            MainWindow window = ShellProbe.Show(f);

            await f.RunAsync(f.Service.LoadDemoCommand);
            Dispatcher.UIThread.RunJobs();

            foreach (string name in new[] { "Save", "SaveAs", "Close" })
            {
                ShellProbe.Item(window, HeaderOf(name)).IsEffectivelyEnabled.ShouldBeTrue();
            }

            ShellProbe.Close(window);
        });

    [ Fact ]
    public Task AToastLiesOverTheCanvas()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            ToastHostViewModel toasts = new(new ManualTimeProvider());
            MainWindow window = ShellProbe.Show(f, toasts);
            GraphCanvas canvas = window.GetVisualDescendants().OfType<GraphCanvas>().Single();
            Rect before = canvas.Bounds;

            toasts.Show(ToastKind.Success, "A toast that is long enough to take a few lines of the canvas when it is shown on a narrow stack, one way or another.");
            HeadlessFrames.Settle();

            Border toast = window.GetVisualDescendants().OfType<Border>().Single(border => border.Classes.Contains("toast"));
            Point centre = toast.TranslatePoint(new Point(toast.Bounds.Width / 2, toast.Bounds.Height / 2), window)!.Value;

            canvas.Bounds.ShouldBe(before);
            canvas.Bounds.Width.ShouldBeGreaterThan(0);

            // Over it: the toast takes the click at its own centre, the canvas takes one beside it.
            Visual hit = (window.InputHitTest(centre) as Visual).ShouldNotBeNull();

            (hit == toast || toast.IsVisualAncestorOf(hit)).ShouldBeTrue();
            window.InputHitTest(new Point(100, 400)).ShouldBeOfType<GraphCanvas>();

            ShellProbe.Close(window);
        });
}
