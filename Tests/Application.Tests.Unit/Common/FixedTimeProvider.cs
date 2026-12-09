namespace Erdmier.TagStudioTagEditor.Application.Tests.Unit.Common;

/// <summary>A <see cref="TimeProvider" /> that always reports the same instant.</summary>
/// <param name="now">The instant to report.</param>
public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();
}