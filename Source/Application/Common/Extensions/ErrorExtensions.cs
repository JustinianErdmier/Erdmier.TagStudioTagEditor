namespace Erdmier.TagStudioTagEditor.Application.Common.Extensions;

/// <summary>Helpers for logging an <see cref="Error" /> without its free-text description.</summary>
internal static class ErrorExtensions
{
    /// <summary>Describes an error for the log: its code, and its reason when it carries one.</summary>
    /// <param name="error">The error.</param>
    /// <returns>The code, followed by <c>, reason: </c> and the <see cref="GraphFileErrors.ReasonKey" /> metadata when there is any.</returns>
    public static string ToLogText(this Error error) =>
        error.Metadata is not null && error.Metadata.TryGetValue(GraphFileErrors.ReasonKey, out object? reason) && reason?.ToString() is { Length: > 0 } text
            ? $"{error.Code}, reason: {text}"
            : error.Code;
}
