namespace Erdmier.TagStudioTagEditor.Application.Tests.Unit.Common;

/// <summary>An <see cref="ILogger{TCategoryName}" /> that keeps the level and rendered text of each entry.</summary>
/// <typeparam name="T">The category.</typeparam>
public sealed class RecordingLogger<T> : ILogger<T>
{
    /// <summary>The entries logged so far, in order.</summary>
    public List<(LogLevel Level, string Text)> Entries { get; } = [];

    /// <inheritdoc />
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    /// <inheritdoc />
    public bool IsEnabled(LogLevel logLevel) => true;

    /// <inheritdoc />
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        Entries.Add((logLevel, formatter(state, exception)));
}
