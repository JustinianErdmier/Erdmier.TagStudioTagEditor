namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Controls;

public sealed class GraphPaletteTests
{
    [ Fact ]
    public Task AMissingBrushThrowsNamingItsKey()
        => HeadlessSession.RunAsync(() =>
        {
            InvalidOperationException error = Should.Throw<InvalidOperationException>(() => GraphPalette.From(new ResourceDictionary()));

            error.Message.ShouldContain("'CanvasBrush'", Case.Sensitive);
        });

    [ Fact ]
    public Task ThePaletteReadsTheApplicationsColours()
        => HeadlessSession.RunAsync(() =>
        {
            GraphPalette palette = GraphPalette.From(Avalonia.Application.Current!);

            palette.Canvas.Color.ShouldBe(Color.Parse("#1A1A1E"));
        });
}
