using Erdmier.TagStudioTagEditor.Application.Common.Abstractions;
using Erdmier.TagStudioTagEditor.Infrastructure.Common.Extensions;
using Erdmier.TagStudioTagEditor.Infrastructure.Storage;

namespace Erdmier.TagStudioTagEditor.Presentation.Composition;

/// <summary>Wires every layer into one <see cref="ServiceProvider" /> before the first window opens (SDD §4.2).</summary>
public static class PresentationCompositionRoot
{
    /// <summary>Builds the fully composed service provider, rooting per-user storage at <c>%LOCALAPPDATA%\TagStudioTagEditor\</c>.</summary>
    /// <returns>The ready-to-use <see cref="ServiceProvider" />; the caller disposes it when the application exits.</returns>
    public static ServiceProvider BuildServiceProvider() => BuildServiceProvider(AppDataPaths.ForCurrentUser());

    /// <summary>Builds the fully composed service provider over the given storage locations, so that a test can keep its files out of the user's.</summary>
    /// <param name="paths">The per-user storage locations.</param>
    /// <returns>The ready-to-use <see cref="ServiceProvider" />; the caller disposes it.</returns>
    public static ServiceProvider BuildServiceProvider(IAppDataPaths paths)
    {
        ServiceCollection services = new();

        services.AddInfrastructure(paths);
        services.AddApplication();
        services.AddPresentation();

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes  = true
        });
    }
}
