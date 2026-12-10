namespace Erdmier.TagStudioTagEditor.Presentation.Common;

/// <summary>Measures labels with Avalonia's <see cref="FormattedText" />, in the platform's default font family.</summary>
internal sealed class LabelMeasurer : ILabelMeasurer
{
    private const double FontSize = 11;

    private static readonly Typeface Typeface = new(FontFamily.Default, FontStyle.Normal, FontWeight.SemiBold);

    /// <inheritdoc />
    public double WidthOf(string label)
    {
        if (label.Length == 0)
        {
            return 0;
        }

        FormattedText text = new(label, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface, FontSize, null);

        return text.Width;
    }
}
