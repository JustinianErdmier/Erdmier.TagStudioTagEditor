namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Common;

/// <summary>One timer of a <see cref="ManualTimeProvider" />.</summary>
internal sealed class ManualTimer(ManualTimeProvider owner, TimerCallback callback, object? state) : ITimer
{
    private TimeSpan _period = Timeout.InfiniteTimeSpan;

    /// <summary>Gets when the timer next fires, or <c>null</c> when it is not running.</summary>
    public DateTimeOffset? Due { get; private set; }

    /// <inheritdoc />
    public bool Change(TimeSpan dueTime, TimeSpan period)
    {
        _period = period;
        Due = dueTime == Timeout.InfiniteTimeSpan ? null : owner.Now + dueTime;

        return true;
    }

    /// <summary>Runs the callback and sets the next due time, if the timer repeats.</summary>
    public void Fire()
    {
        Due = _period == Timeout.InfiniteTimeSpan || _period == TimeSpan.Zero ? null : Due + _period;

        callback(state);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Due = null;
        owner.Remove(this);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        Dispose();

        return ValueTask.CompletedTask;
    }
}
