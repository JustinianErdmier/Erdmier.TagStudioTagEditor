namespace Erdmier.TagStudioTagEditor.Presentation.Common;

/// <summary>The words a document's failures and repairs are shown in (SDD §6.3, §11.1). Tag names and file names go to the screen only, never to the log.</summary>
internal static class DocumentText
{
    private const string Unknown = "unknown";

    /// <summary>Words a file that could not be opened.</summary>
    /// <param name="error">Why. A code that SDD §6.3 does not list reads as a file that could not be read.</param>
    /// <param name="fileName">The file's name.</param>
    /// <returns>The error toast's text.</returns>
    public static string OpenFailed(Error error, string fileName)
    {
        string? message = Refusal(error);

        return message is null ? Format(Strings.ReadFailed, fileName) : Format(Strings.OpenFailed, fileName, message);
    }

    /// <summary>Words a graph that could not be saved.</summary>
    /// <param name="error">Why; its reason is shown.</param>
    /// <returns>The error toast's text.</returns>
    public static string SaveFailed(Error error) => Format(Strings.SaveFailed, MetadataOf(error, GraphFileErrors.ReasonKey) ?? error.Description);

    /// <summary>Words what was fixed while a graph was opened.</summary>
    /// <param name="repairs">The repairs, each listed once.</param>
    /// <returns>The warning toast's text.</returns>
    public static string Repairs(IReadOnlyList<GraphRepair> repairs) => Format(Strings.ToastRepairs, string.Join("; ", repairs.Select(Describe)));

    private static string? Refusal(Error error)
    {
        string code = error.Code;

        if (code == GraphFileErrors.NotJson.Code)
        {
            return Strings.NotJson;
        }

        if (code == GraphFileErrors.WrongFormat.Code)
        {
            return Strings.WrongFormat;
        }

        if (code == GraphFileErrors.NewerVersion("").Code)
        {
            return Format(Strings.NewerVersion, MetadataOf(error, GraphFileErrors.VersionKey) ?? Unknown);
        }

        if (code == GraphFileErrors.NoTags.Code)
        {
            return Strings.NoTags;
        }

        return code == GraphFileErrors.DuplicateId(0).Code ? Format(Strings.DuplicateId, MetadataOf(error, GraphFileErrors.IdKey) ?? Unknown) : null;
    }

    private static string Describe(GraphRepair repair)
        => repair.Kind switch
        {
            GraphRepairKind.TagWithoutId          => Strings.RepairTagWithoutId,
            GraphRepairKind.TagWithoutName        => Format(Strings.RepairTagWithoutName, repair.Subject ?? string.Empty),
            GraphRepairKind.LinkToMissingTag      => Strings.RepairLinkToMissingTag,
            GraphRepairKind.SelfLink              => Strings.RepairSelfLink,
            GraphRepairKind.DisambiguationCleared => Format(Strings.RepairDisambiguationCleared, repair.Subject ?? string.Empty),
            _                                     => throw new ArgumentOutOfRangeException(nameof(repair), repair.Kind, "A repair with no wording.")
        };

    // The error helpers in Application are internal, so the metadata is read here.
    private static string? MetadataOf(Error error, string key)
        => error.Metadata is not null && error.Metadata.TryGetValue(key, out object? value) ? Convert.ToString(value, CultureInfo.CurrentCulture) : null;

    private static string Format(string format, params object[] arguments) => string.Format(CultureInfo.CurrentCulture, format, arguments);
}
