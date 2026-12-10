namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Controls;

public sealed class DrawingPensTests
{
    [ Theory ]
    [ InlineData(1) ]
    [ InlineData(2) ]
    public Task WidthsAreDividedByTheZoom(double zoom)
        => HeadlessSession.RunAsync(() =>
        {
            DrawingPens pens = new(GraphPalette.From(Avalonia.Application.Current!), zoom);

            pens.Grid.Thickness.ShouldBe(0.5 / zoom);
            pens.Link(LinkState.Selected, false).Thickness.ShouldBe(2 / zoom);
            pens.Link(LinkState.Hovered, false).Thickness.ShouldBe(1.8 / zoom);
            pens.Link(LinkState.Resting, false).Thickness.ShouldBe(1.2 / zoom);
            pens.Link(LinkState.Faded, false).Thickness.ShouldBe(1.2 / zoom);
            pens.Tag(true, false, false, false).Thickness.ShouldBe(2.5 / zoom);
            pens.Tag(false, true, false, false).Thickness.ShouldBe(1.2 / zoom);
            pens.Tag(false, false, true, false).Thickness.ShouldBe(2 / zoom);
            pens.Tag(false, false, false, false).Thickness.ShouldBe(1.2 / zoom);
        });

    [ Theory ]
    [ InlineData(1) ]
    [ InlineData(2) ]
    public Task DashesKeepTheirLengthOnTheScreen(double zoom)
        => HeadlessSession.RunAsync(() =>
        {
            DrawingPens pens = new(GraphPalette.From(Avalonia.Application.Current!), zoom);

            // A dash is counted in pen widths, so its length on the screen is dash × thickness × zoom.
            double OnScreen(ImmutablePen pen, int index) => pen.DashStyle!.Dashes![ index ] * pen.Thickness * zoom;

            ImmutablePen link = pens.Link(LinkState.Selected, true);
            ImmutablePen tag = pens.Tag(false, false, false, true);

            OnScreen(link, 0).ShouldBe(6, 1e-9);
            OnScreen(link, 1).ShouldBe(3, 1e-9);
            OnScreen(tag, 0).ShouldBe(4, 1e-9);
            OnScreen(tag, 1).ShouldBe(3, 1e-9);
            pens.Link(LinkState.Selected, false).DashStyle.ShouldBeNull();
            pens.Tag(false, false, false, false).DashStyle.ShouldBeNull();
        });
}
