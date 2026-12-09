namespace Erdmier.TagStudioTagEditor.Domain.Tags;

/// <summary>The expected failures of tag edits. Descriptions are for the log and never include a tag's name.</summary>
public static class TagErrors
{
    /// <summary>A built-in tag cannot be deleted.</summary>
    /// <param name="tagId">The ID of the built-in tag.</param>
    /// <returns>A forbidden error.</returns>
    public static Error BuiltIn(int tagId) => Error.Forbidden("Tag.BuiltIn", $"Tag {tagId} is built in and cannot be deleted.");

    /// <summary>A tag, or a parent, does not exist.</summary>
    /// <param name="tagId">The ID that was not found.</param>
    /// <returns>A not-found error.</returns>
    public static Error NotFound(int tagId) => Error.NotFound("Tag.NotFound", $"Tag {tagId} does not exist.");

    /// <summary>A tag needs a name.</summary>
    public static Error NameRequired { get; } = Error.Validation("Tag.NameRequired", "A tag needs a name.");
}
