using Avalonia.Controls.ApplicationLifetimes;

namespace Erdmier.TagStudioTagEditor.Presentation.Core.Views;

/// <summary>The Avalonia application. Composes the service provider through <see cref="PresentationCompositionRoot" /> and shows the main window.</summary>
public sealed partial class App : Avalonia.Application
{
    /// <inheritdoc />
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <inheritdoc />
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            ServiceProvider services = PresentationCompositionRoot.BuildServiceProvider();

            desktop.MainWindow = new MainWindow
            {
                DataContext = services.GetRequiredService<MainWindowViewModel>()
            };

            desktop.Exit += (_, _) => services.Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
