namespace Erdmier.TagStudioTagEditor.Presentation.Common;

/// <summary>Measures labels with Avalonia's <see cref="FormattedText" />, in the platform's default font family.</summary>
internal sealed class LabelMeasurer : ILabelMeasurer
{
    /// <inheritdoc />
    public double WidthOf(string label)
    {
        if (label.Length == 0)
        {
            return 0;
        }

        FormattedText text = new(label, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, LabelFont.Typeface, LabelFont.Size, null);

        return text.Width;
    }
}
