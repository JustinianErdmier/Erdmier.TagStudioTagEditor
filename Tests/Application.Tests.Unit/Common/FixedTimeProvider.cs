namespace Erdmier.TagStudioTagEditor.Application.Tests.Unit.Common;

/// <summary>A <see cref="TimeProvider" /> that always reports the same instant, and a local zone that is never UTC.</summary>
/// <param name="now">The instant to report.</param>
public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.CreateCustomTimeZone(id: "Fixed+05:30", TimeSpan.FromHours(5.5), displayName: "Fixed", standardDisplayName: "Fixed");

    /// <inheritdoc />
    public override TimeZoneInfo LocalTimeZone => Zone;

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();
}
