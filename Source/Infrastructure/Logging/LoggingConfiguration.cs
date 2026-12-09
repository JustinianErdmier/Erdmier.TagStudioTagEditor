namespace Erdmier.TagStudioTagEditor.Infrastructure.Logging;

/// <summary>Serilog file logging behind the <c>Microsoft.Extensions.Logging</c> abstractions: <c>Logs\app-yyyyMMdd.log</c>, rolling daily, seven files retained (SDD §11).</summary>
public static class LoggingConfiguration
{
    /// <summary>Registers <see cref="ILogger{TCategoryName}" /> backed by a Serilog file sink under <see cref="IAppDataPaths.LogDirectory" />.</summary>
    /// <param name="services">The service collection.</param>
    /// <param name="paths">Supplies the log directory.</param>
    /// <returns>The same collection, for chaining.</returns>
    public static IServiceCollection AddTagStudioTagEditorLogging(this IServiceCollection services, IAppDataPaths paths)
    {
        Logger logger = new LoggerConfiguration()
#if DEBUG
                        .MinimumLevel.Debug()
#else
                        .MinimumLevel.Information()
#endif
                        .Enrich.FromLogContext()
                        .Enrich.With<UtcTimestampEnricher>()
                        .WriteTo.File(Path.Combine(paths.LogDirectory, path2: "app-.log"),
                                      rollingInterval: RollingInterval.Day,
                                      retainedFileCountLimit: 7,
                                      outputTemplate: "{UtcTimestamp:yyyy-MM-dd HH:mm:ss.fff}Z [{Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}",
                                      shared: true)
                        .CreateLogger();

        services.AddLogging(builder => builder.AddSerilog(logger, dispose: true));

        return services;
    }
}
