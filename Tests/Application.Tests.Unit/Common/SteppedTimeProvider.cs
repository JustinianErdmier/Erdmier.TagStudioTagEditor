namespace Erdmier.TagStudioTagEditor.Application.Tests.Unit.Common;

/// <summary>A <see cref="TimeProvider" /> whose high-resolution timestamp moves only when told to, at one tick per millisecond.</summary>
public sealed class SteppedTimeProvider : TimeProvider
{
    private long _timestamp;

    /// <inheritdoc />
    public override long TimestampFrequency => 1000;

    /// <summary>Moves the timestamp on.</summary>
    /// <param name="milliseconds">How far to move it.</param>
    public void Advance(int milliseconds) => _timestamp += milliseconds;

    /// <inheritdoc />
    public override long GetTimestamp() => _timestamp;
}
