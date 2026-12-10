namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Views.Dialogs;

public sealed class ConfirmDialogViewTests
{
    private static Color Resource(string key) => ((ISolidColorBrush) Avalonia.Application.Current!.FindResource(key)!).Color;

    private static Window Show(ConfirmDialogViewModel viewModel)
    {
        Window window = new() { Width = 340, SizeToContent = SizeToContent.Height, Content = viewModel };

        window.Show();

        Dispatcher.UIThread.RunJobs();

        return window;
    }

    [ Theory ]
    [ InlineData(DialogButtonKind.Primary, "PrimaryButtonFillBrush") ]
    [ InlineData(DialogButtonKind.Destructive, "DestructiveButtonFillBrush") ]
    [ InlineData(DialogButtonKind.Plain, "ControlFillBrush") ]
    public Task AButtonKeepsItsColourWhenHovered(DialogButtonKind kind, string fillKey)
        => HeadlessSession.RunAsync(() =>
        {
            ConfirmDialogViewModel viewModel = new("Heading", detail: null, [ new DialogButton("Other", DialogButtonKind.Plain), new DialogButton("Button", kind) ]);
            Window window = Show(viewModel);
            Button button = DialogProbe.ButtonLabelled(window, "Button");

            // Inside the button but clear of its text.
            Point inside = button.TranslatePoint(new Point(5, button.Bounds.Height / 2), window)!.Value;
            int x = (int) inside.X;
            int y = (int) inside.Y;
            Color fill = Resource(fillKey);

            CanvasWindow.Near(RenderedFrame.Of(window)[x, y], fill).ShouldBeTrue("at rest");

            window.MouseMove(inside);

            for (int tick = 0; tick < 5; tick++)
            {
                Dispatcher.UIThread.RunJobs();
            }

            button.IsPointerOver.ShouldBeTrue();
            CanvasWindow.Near(RenderedFrame.Of(window)[x, y], fill).ShouldBeTrue("hovered");

            window.MouseDown(inside, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            button.IsPressed.ShouldBeTrue();
            CanvasWindow.Near(RenderedFrame.Of(window)[x, y], fill).ShouldBeTrue("pressed");

            window.MouseUp(inside, MouseButton.Left);
            window.Close();
        });

    [ Fact ]
    public Task TheDetailLineShowsOnlyWhenThereIsOne()
        => HeadlessSession.RunAsync(() =>
        {
            Window without = Show(new ConfirmDialogViewModel("Heading", detail: null, [ new DialogButton("OK", DialogButtonKind.Plain) ]));
            Window with = Show(new ConfirmDialogViewModel("Heading", "Some detail", [ new DialogButton("OK", DialogButtonKind.Plain) ]));

            without.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsVisible).Select(text => text.Text).ShouldNotContain("Some detail");
            with.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsVisible).Select(text => text.Text).ShouldContain("Some detail");

            without.Close();
            with.Close();
        });

    [ Fact ]
    public Task AnUnpressableButtonChoosesNothing()
        => HeadlessSession.RunAsync(() =>
        {
            DialogButton disabled = new("Off", DialogButtonKind.Primary, IsEnabled: false);
            ConfirmDialogViewModel viewModel = new("Heading", detail: null, [ disabled ]);
            bool closed = false;

            viewModel.CloseRequested += (_, _) => closed = true;
            viewModel.ChooseCommand.Execute(disabled);

            closed.ShouldBeFalse();
            viewModel.Chosen.ShouldBeNull();
        });
}
