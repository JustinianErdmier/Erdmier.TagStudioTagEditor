namespace Erdmier.TagStudioTagEditor.Presentation.Core;

/// <summary>The application entry point: the standard Avalonia desktop bootstrap.</summary>
public static class Program
{
    /// <summary>The Windows STA entry point. Don't touch Avalonia, third-party APIs or a synchronisation context before <see cref="BuildAvaloniaApp" /> runs.</summary>
    /// <param name="args">The command-line arguments.</param>
    [ STAThread ]
    public static void Main(string[] args)
        => BuildAvaloniaApp()
            .StartWithClassicDesktopLifetime(args);

    /// <summary>Builds the Avalonia <see cref="AppBuilder" />; the XAML previewer calls this too, so don't remove it.</summary>
    /// <returns>The configured app builder.</returns>
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
                     .UsePlatformDetect()
                     .With(new Win32PlatformOptions
                     {
                         // Avalonia's own choice, a WinUI composition surface, waits for extra refreshes of the screen on each frame (SDD §10.5).
                         CompositionMode = [ Win32CompositionMode.DirectComposition, Win32CompositionMode.WinUIComposition, Win32CompositionMode.RedirectionSurface ],
                         UseCompositionSwapChain = true
                     })
#if DEBUG
                     .WithDeveloperTools()
#endif
                     .LogToTrace();
}
