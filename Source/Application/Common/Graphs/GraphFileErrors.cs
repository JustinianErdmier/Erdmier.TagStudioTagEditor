namespace Erdmier.TagStudioTagEditor.Application.Common.Graphs;

/// <summary>The expected failures of reading and writing a graph file. Codes are <c>GraphFile.</c> plus the member name; parameters sit in <see cref="Error.Metadata" />. Descriptions are for the log.</summary>
public static class GraphFileErrors
{
    /// <summary>The metadata key that holds a file's version.</summary>
    public const string VersionKey = "version";

    /// <summary>The metadata key that holds a duplicated tag ID.</summary>
    public const string IdKey = "id";

    /// <summary>The metadata key that holds the reason a read or write failed.</summary>
    public const string ReasonKey = "reason";

    /// <summary>The file is not valid JSON.</summary>
    public static Error NotJson { get; } = Error.Validation("GraphFile.NotJson", "The file is not valid JSON.");

    /// <summary>The file's <c>format</c> is missing or different.</summary>
    public static Error WrongFormat { get; } = Error.Validation("GraphFile.WrongFormat", "The file is not a tag graph file.");

    /// <summary>The file's <c>version</c> is not a number, or is above the one this version reads.</summary>
    /// <param name="version">The version as written in the file, or <c>unknown</c>.</param>
    /// <returns>A validation error carrying <see cref="VersionKey" />.</returns>
    public static Error NewerVersion(string version) =>
        Error.Validation("GraphFile.NewerVersion",
                         "The file was saved by a newer version of the tag graph.",
                         new Dictionary<string, object> { [ VersionKey ] = version });

    /// <summary>The file's <c>tags</c> is missing or not an array.</summary>
    public static Error NoTags { get; } = Error.Validation("GraphFile.NoTags", "The file has no tag list.");

    /// <summary>Two tags share an ID.</summary>
    /// <param name="id">The duplicated ID.</param>
    /// <returns>A validation error carrying <see cref="IdKey" />.</returns>
    public static Error DuplicateId(int id) =>
        Error.Validation("GraphFile.DuplicateId", "Two tags share an ID.", new Dictionary<string, object> { [ IdKey ] = id });

    /// <summary>The file could not be read.</summary>
    /// <param name="reason">The reason, for the log.</param>
    /// <returns>A failure carrying <see cref="ReasonKey" />.</returns>
    public static Error ReadFailed(string reason) =>
        Error.Failure("GraphFile.ReadFailed", "The file could not be read.", new Dictionary<string, object> { [ ReasonKey ] = reason });

    /// <summary>The file could not be written.</summary>
    /// <param name="reason">The reason, shown to the user and logged.</param>
    /// <returns>A failure carrying <see cref="ReasonKey" />.</returns>
    public static Error WriteFailed(string reason) =>
        Error.Failure("GraphFile.WriteFailed", "The file could not be written.", new Dictionary<string, object> { [ ReasonKey ] = reason });
}
