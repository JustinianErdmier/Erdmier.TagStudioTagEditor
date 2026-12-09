namespace Erdmier.TagStudioTagEditor.Tests.Architecture.Common;

/// <summary>Finds the repository root by walking up from the test assembly's directory until the solution file is found.</summary>
public static class RepositoryRoot
{
    private const string SolutionFileName = "Erdmier.TagStudioTagEditor.slnx";

    /// <summary>Locates the directory containing <c>Erdmier.TagStudioTagEditor.slnx</c>.</summary>
    /// <returns>The repository root directory.</returns>
    /// <exception cref="InvalidOperationException">The solution file could not be found in any ancestor directory.</exception>
    public static DirectoryInfo Locate()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, SolutionFileName)))
            {
                return directory;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException($"Could not find {SolutionFileName} above {AppContext.BaseDirectory}.");
    }
}
