namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Common;

/// <summary>A <see cref="TimeProvider" /> whose clock moves only when <see cref="Advance" /> says, and whose timers fire then, in the order they fall due.</summary>
public sealed class ManualTimeProvider : TimeProvider
{
    private readonly List<ManualTimer> _timers = [];

    private DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => _now;

    /// <inheritdoc />
    public override long GetTimestamp() => _now.Ticks;

    /// <inheritdoc />
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    /// <inheritdoc />
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        ManualTimer timer = new(this, callback, state);

        _timers.Add(timer);
        timer.Change(dueTime, period);

        return timer;
    }

    /// <summary>Moves the clock on and runs every timer that falls due, on the calling thread.</summary>
    /// <param name="by">How far to move the clock.</param>
    public void Advance(TimeSpan by)
    {
        DateTimeOffset target = _now + by;

        while (true)
        {
            ManualTimer? next = _timers.Where(timer => timer.Due is not null && timer.Due <= target).OrderBy(timer => timer.Due).FirstOrDefault();

            if (next is null)
            {
                break;
            }

            _now = next.Due!.Value > _now ? next.Due.Value : _now;
            next.Fire();
        }

        _now = target;
    }

    internal DateTimeOffset Now => _now;

    internal void Remove(ManualTimer timer) => _timers.Remove(timer);
}
