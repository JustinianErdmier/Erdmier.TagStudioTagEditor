namespace Erdmier.TagStudioTagEditor.Presentation.Common;

/// <summary>Words a tag where more than one region names it the same way.</summary>
internal static class TagText
{
    /// <summary>A parent's label: the tag's name, with its shorthand when it has one.</summary>
    /// <param name="tag">The tag.</param>
    /// <returns>The label.</returns>
    public static string WithShorthand(Tag tag)
        => tag.Shorthand.Length > 0 ? string.Format(CultureInfo.CurrentCulture, Strings.NameWithShorthand, tag.Name, tag.Shorthand) : tag.Name;
}
