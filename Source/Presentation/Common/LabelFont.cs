namespace Erdmier.TagStudioTagEditor.Presentation.Common;

/// <summary>The font of a tag's label (SDD §10.1), shared by what measures a label and what draws it, so that a tag is always as wide as its text.</summary>
internal static class LabelFont
{
    /// <summary>The size, before zoom: 11 px.</summary>
    public const double Size = 11;

    /// <summary>The platform's default family, semibold.</summary>
    public static readonly Typeface Typeface = new(FontFamily.Default, FontStyle.Normal, FontWeight.SemiBold);
}
