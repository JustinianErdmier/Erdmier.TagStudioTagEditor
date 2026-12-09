namespace Erdmier.TagStudioTagEditor.Application.Common.Extensions;

/// <summary>Helpers for logging an <see cref="Error" /> without its free-text description.</summary>
internal static class ErrorExtensions
{
    /// <summary>Gets the reason a read or write failed, when the error carries one.</summary>
    /// <param name="error">The error.</param>
    /// <returns>The <see cref="GraphFileErrors.ReasonKey" /> metadata, or <c>null</c> when there is none.</returns>
    public static string? ReasonOrNull(this Error error) =>
        error.Metadata is not null && error.Metadata.TryGetValue(GraphFileErrors.ReasonKey, out object? reason) ? reason.ToString() : null;
}