namespace Erdmier.TagStudioTagEditor.Infrastructure.Common.Extensions;

/// <summary>
///     Registers the Infrastructure layer — file-system access, the clock, storage locations and logging — with the dependency-injection container. Only the composition root
///     calls this.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Adds the Infrastructure layer services to <paramref name="services" />, every location read from <paramref name="paths" />.</summary>
    /// <param name="services">The service collection to register into.</param>
    /// <param name="paths">The per-user storage locations; <see cref="AppDataPaths.ForCurrentUser" /> in the app.</param>
    /// <returns>The same <paramref name="services" /> instance, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="paths" /> is <see langword="null" />.</exception>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IAppDataPaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        services.AddSingleton(paths);
        services.AddTagStudioTagEditorLogging(paths);
        services.AddSingleton<IFileSystem, FileSystem>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IGraphStore, JsonGraphStore>();
        services.AddSingleton<IDemoGraphSource, EmbeddedDemoGraphSource>();

        return services;
    }
}
