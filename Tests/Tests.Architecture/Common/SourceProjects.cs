namespace Erdmier.TagStudioTagEditor.Tests.Architecture.Common;

/// <summary>Enumerates the product and test projects and their C# source files.</summary>
public static class SourceProjects
{
    private const string RootNamespacePrefix = "Erdmier.TagStudioTagEditor.";

    private static readonly string[] ExcludedDirectories =
    [
        "bin",
        "obj"
    ];

    /// <summary>Every project under <c>Source/</c> and <c>Tests/</c>, identified by the presence of a <c>.csproj</c>.</summary>
    public static IReadOnlyList<SourceProject> All()
    {
        DirectoryInfo root = RepositoryRoot.Locate();

        return new[] { "Source", "Tests" }
               .Select(folder => new DirectoryInfo(Path.Combine(root.FullName, folder)))
               .Where(folder => folder.Exists)
               .SelectMany(folder => folder.EnumerateDirectories())
               .Where(project => project.EnumerateFiles(searchPattern: "*.csproj")
                                        .Any())
               .Select(project => new SourceProject(project.Name, RootNamespacePrefix + project.Name, project))
               .ToList();
    }

    /// <summary>Every <c>.cs</c> file in the project, excluding build output directories.</summary>
    public static IEnumerable<FileInfo> CSharpFiles(SourceProject project)
        => project.Directory
                  .EnumerateFiles(searchPattern: "*.cs", SearchOption.AllDirectories)
                  .Where(file => !IsInExcludedDirectory(file, project.Directory));

    /// <summary>The path of <paramref name="file" /> relative to its project directory, using forward slashes.</summary>
    public static string RelativePath(FileInfo file, SourceProject project)
        => Path.GetRelativePath(project.Directory.FullName, file.FullName)
               .Replace(oldChar: '\\', newChar: '/');

    private static bool IsInExcludedDirectory(FileInfo file, DirectoryInfo projectDirectory)
    {
        string relative = Path.GetRelativePath(projectDirectory.FullName, file.FullName);

        return relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                       .Any(segment => ExcludedDirectories.Contains(segment, StringComparer.OrdinalIgnoreCase));
    }
}
