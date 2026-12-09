namespace Erdmier.TagStudioTagEditor.Infrastructure.Logging;

/// <summary>Adds a <c>UtcTimestamp</c> property to every log event so log lines carry UTC rather than local time.</summary>
public sealed class UtcTimestampEnricher : ILogEventEnricher
{
    /// <inheritdoc />
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
        => logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty(name: "UtcTimestamp", logEvent.Timestamp.UtcDateTime));
}
