namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Common;

public sealed class LabelMeasurerTests
{
    [ Fact ]
    public Task ALongerLabelIsWider()
        => HeadlessSession.RunAsync(() =>
        {
            LabelMeasurer measurer = new();

            measurer.WidthOf("Character Name").ShouldBeGreaterThan(measurer.WidthOf("Character"));
        });

    [ Fact ]
    public Task AnEmptyLabelHasNoWidth()
        => HeadlessSession.RunAsync(() => new LabelMeasurer().WidthOf(string.Empty).ShouldBe(0));

    [ Fact ]
    public Task MeasuresSemiboldAtElevenPixels()
        => HeadlessSession.RunAsync(() =>
        {
            FormattedText expected = new("Character", CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                                         new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.SemiBold), 11, null);

            new LabelMeasurer().WidthOf("Character").ShouldBe(expected.Width);
        });
}
