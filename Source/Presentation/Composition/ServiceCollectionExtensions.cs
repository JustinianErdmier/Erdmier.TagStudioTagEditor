using Avalonia.Controls.ApplicationLifetimes;

using Erdmier.TagStudioTagEditor.Application.Common.Abstractions;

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

        services.AddSingleton<IDialogService>(provider => new DialogService(MainWindowOfTheDesktop, provider.GetRequiredService<IGraphStore>()));

        services.AddSingleton<DocumentService>();
        services.AddSingleton<TagCommands>();

        services.AddSingleton<MenuBarViewModel>();
        services.AddSingleton<ToolbarViewModel>();
        services.AddSingleton<CanvasOverlayViewModel>();
        services.AddSingleton<SidebarViewModel>();
        services.AddSingleton<GraphContextMenuViewModel>();
        services.AddSingleton<MainWindowViewModel>();

        return services;
    }

    private static Window MainWindowOfTheDesktop()
        => Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: { } window }
            ? window
            : throw new InvalidOperationException("There is no main window to show a dialogue over.");
}
