namespace Erdmier.TagStudioTagEditor.Presentation.Composition;

/// <summary>Registers the Presentation layer's services and view models with the dependency-injection container.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Adds the Presentation layer services to <paramref name="services" />.</summary>
    /// <param name="services">The service collection to register into.</param>
    /// <returns>The same <paramref name="services" /> instance, for chaining.</returns>
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services.AddSingleton<ILabelMeasurer, LabelMeasurer>();
        services.AddSingleton<LayoutCoordinator>();

        services.AddSingleton<GraphViewModel>();

        services.AddSingleton<ToastHostViewModel>();
        services.AddSingleton<IToastService>(provider => provider.GetRequiredService<ToastHostViewModel>());

        services.AddTransient<MainWindowViewModel>();

        return services;
    }
}
