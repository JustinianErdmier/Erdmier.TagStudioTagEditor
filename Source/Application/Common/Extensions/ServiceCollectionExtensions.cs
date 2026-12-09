namespace Erdmier.TagStudioTagEditor.Application.Common.Extensions;

/// <summary>Registers the Application layer — the source-generated Mediator, its pipeline behaviours and every FluentValidation validator — with the dependency-injection container.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Adds the Application layer services to <paramref name="services" />.</summary>
    /// <param name="services">The service collection to register into.</param>
    /// <returns>The same <paramref name="services" /> instance, for chaining.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediator(options =>
        {
            options.ServiceLifetime = ServiceLifetime.Singleton;

            // Outermost first: the background hop wraps validation and the handler.
            options.PipelineBehaviors = [typeof(BackgroundBehaviour<,>), typeof(ValidationBehaviour<,>)];
        });

        // The engine holds no state, so one instance serves every request.
        services.AddSingleton<ILayoutEngine, LayoutEngine>();

        // Validators are stateless; singleton lifetime matches the Mediator so the behaviour resolves without a scope.
        services.AddValidatorsFromAssembly(typeof(ServiceCollectionExtensions).Assembly, ServiceLifetime.Singleton, includeInternalTypes: true);

        return services;
    }
}
