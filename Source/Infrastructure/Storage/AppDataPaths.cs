namespace Erdmier.TagStudioTagEditor.Infrastructure.Storage;

/// <summary>The per-user storage locations, rooted at a directory chosen by the composition root (normally <c>%LOCALAPPDATA%\TagStudioTagEditor\</c>).</summary>
/// <param name="rootDirectory">The per-user data root.</param>
public sealed class AppDataPaths(string rootDirectory) : IAppDataPaths
{
    /// <summary>The name of the per-user data folder under <c>%LOCALAPPDATA%</c>.</summary>
    public const string FolderName = "TagStudioTagEditor";

    /// <inheritdoc />
    public string RootDirectory { get; } = rootDirectory;

    /// <inheritdoc />
    public string LogDirectory => Path.Combine(RootDirectory, path2: "Logs");

    /// <inheritdoc />
    public string RecoveryDirectory => Path.Combine(RootDirectory, path2: "Recovery");

    /// <summary>Builds the default locations under the current user's <c>%LOCALAPPDATA%</c>.</summary>
    /// <returns>The default <see cref="AppDataPaths" />.</returns>
    public static AppDataPaths ForCurrentUser()
        => new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), FolderName));
}
