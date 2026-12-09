// The composition root is the one place in Presentation allowed to see Infrastructure, so its namespace stays out of Common/GlobalUsings.cs.
using Erdmier.TagStudioTagEditor.Infrastructure.Common.Extensions;
using Erdmier.TagStudioTagEditor.Infrastructure.Storage;

namespace Erdmier.TagStudioTagEditor.Presentation.Composition;

/// <summary>Wires every layer into one <see cref="ServiceProvider" /> before the first window opens (SDD §4.2).</summary>
public static class PresentationCompositionRoot
{
    /// <summary>Builds the fully composed service provider, rooting per-user storage at <c>%LOCALAPPDATA%\TagStudioTagEditor\</c>.</summary>
    /// <returns>The ready-to-use <see cref="ServiceProvider" />; the caller disposes it when the application exits.</returns>
    public static ServiceProvider BuildServiceProvider()
    {
        ServiceCollection services = new();

        services.AddInfrastructure(AppDataPaths.ForCurrentUser());
        services.AddApplication();
        services.AddPresentation();

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });
    }
}
