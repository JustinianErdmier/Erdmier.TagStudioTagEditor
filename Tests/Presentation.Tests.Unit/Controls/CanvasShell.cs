using Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Views.Shell;

namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Controls;

/// <summary>A shown main window with a parent and child tag open, whose tags a test puts where it needs them. Points are the window's.</summary>
internal sealed class CanvasShell
{
    public const int Parent = 1000;
    public const int Child = 1001;
    public const int BuiltIn = 1;

    private CanvasShell(DocumentFixture fixture, MainWindow window)
    {
        Fixture = fixture;
        Window = window;
    }

    public DocumentFixture Fixture { get; }

    public MainWindow Window { get; }

    public GraphCanvas Canvas => Window.GetVisualDescendants().OfType<GraphCanvas>().Single();

    /// <summary>Gets the view that <see cref="PutTag" /> last set.</summary>
    public GraphViewport Put { get; private set; }

    public static async Task<CanvasShell> ShowAsync()
    {
        DocumentFixture fixture = await DocumentFixture.CreateAsync();
        CanvasShell shell = new(fixture, ShellProbe.Show(fixture));

        HeadlessFrames.Settle();

        await fixture.ShowAsync(TagGraph.From(
            [ new Tag { Id = BuiltIn, Name = "Favorite" }, new Tag { Id = Parent, Name = "Parent" }, new Tag { Id = Child, Name = "Child" } ],
            [ new TagLink(Child, Parent) ]));

        HeadlessFrames.Settle();

        return shell;
    }

    /// <summary>Where a tag's centre is on the screen.</summary>
    public Point CentreOf(int id)
    {
        Point2 centre = Fixture.View.Viewport.ToScreen(Fixture.View.Scene!.Positions[id]);

        return Canvas.TranslatePoint(new Point(centre.X, centre.Y), Window)!.Value;
    }

    /// <summary>Moves the view, at full size, so that a tag's centre is at a point of the window.</summary>
    public void PutTag(int id, Point point)
    {
        Point local = Window.TranslatePoint(point, Canvas)!.Value;
        Point2 centre = Fixture.View.Scene!.Positions[id];

        Put = new GraphViewport(1, local.X - centre.X, local.Y - centre.Y);
        Fixture.View.Viewport = Put;

        HeadlessFrames.Settle();
    }

    /// <summary>Where the child's sidebar has its Delete Tag button, or its parent's chip.</summary>
    public Point PointOfSidebarControl(string which)
    {
        Fixture.View.SelectedTagId = Child;
        HeadlessFrames.Settle();

        SidebarView sidebar = Window.GetVisualDescendants().OfType<SidebarView>().Single();
        Button button = sidebar.GetVisualDescendants()
                               .OfType<Button>()
                               .Single(each => which == "chip" ? each.Classes.Contains("chip") : Equals(each.Content, Strings.DeleteTag));
        Point point = DialogProbe.CentreOf(Window, button);

        Fixture.View.SelectedTagId = null;
        HeadlessFrames.Settle();

        return point;
    }

    public void Click(Point point, MouseButton button = MouseButton.Left)
    {
        Window.MouseMove(point);
        Window.MouseDown(point, button);
        HeadlessFrames.Settle();
        Window.MouseUp(point, button);
        HeadlessFrames.Settle();
    }

    public void Press(PhysicalKey key)
    {
        Window.KeyPressQwerty(key, RawInputModifiers.None);
        HeadlessFrames.Settle();

        // A key that opens a dialogue is let go over the dialogue, not here.
        if (Window.OwnedWindows.Count == 0)
        {
            Window.KeyReleaseQwerty(key, RawInputModifiers.None);
            HeadlessFrames.Settle();
        }
    }

    /// <summary>Makes the tag editor the real one over this window.</summary>
    public void UseRealEditor()
    {
        DialogService dialogs = new(() => Window, Substitute.For<Application.Common.Abstractions.IGraphStore>());

        Fixture.Dialogs.EditTagAsync(Arg.Any<TagGraph>(), Arg.Any<int?>(), Arg.Any<int?>())
               .Returns(call => dialogs.EditTagAsync(call.Arg<TagGraph>(), call.ArgAt<int?>(1), call.ArgAt<int?>(2)));
    }
}
