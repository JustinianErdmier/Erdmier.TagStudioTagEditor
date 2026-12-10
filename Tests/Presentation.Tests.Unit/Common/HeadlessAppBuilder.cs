namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Common;

/// <summary>Builds the real <see cref="App" /> on Avalonia's headless platform, so views can be tested without a desktop.</summary>
/// <remarks>
///     <see cref="HeadlessSession" /> starts from this type rather than through <c>Avalonia.Headless.XUnit</c>, whose 12.2 release is not binary-compatible with xUnit v3 4.x
///     (SDD §12). Drawing is real Skia rather than headless drawing, so a test can read back the pixels a control painted.
/// </remarks>
public static class HeadlessAppBuilder
{
    /// <summary>The entry point <see cref="HeadlessUnitTestSession" /> looks for by name.</summary>
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
                     .UseSkia()
                     .UseHeadless(new AvaloniaHeadlessPlatformOptions
                     {
                         UseHeadlessDrawing = false
                     });
}
