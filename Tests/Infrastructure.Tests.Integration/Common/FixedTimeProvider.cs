namespace Erdmier.TagStudioTagEditor.Infrastructure.Tests.Integration.Common;

/// <summary>A time provider that always reports the same instant.</summary>
/// <param name="now">The instant to report.</param>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();
}
