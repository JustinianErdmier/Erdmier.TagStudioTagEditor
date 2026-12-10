namespace Erdmier.TagStudioTagEditor.Presentation.Common;

/// <summary>Measures how wide a tag's label is drawn.</summary>
public interface ILabelMeasurer
{
    /// <summary>Gets the width of <paramref name="label" /> in 11 px semibold type, in pixels.</summary>
    /// <param name="label">The label text.</param>
    /// <returns>The width in pixels; zero for an empty label.</returns>
    double WidthOf(string label);
}
