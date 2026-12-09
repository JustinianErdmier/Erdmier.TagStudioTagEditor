namespace Erdmier.TagStudioTagEditor.Tests.Architecture.SourceRules;

public sealed class NamespaceMirrorsFolderTests
{
    [ Fact ]
    public void DeclaredNamespaceEqualsRootNamespacePlusFolderPath()
    {
        List<string> offenders =
            [];

        foreach (SourceProject project in SourceProjects.All())
        {
            foreach (FileInfo file in SourceProjects.CSharpFiles(project))
            {
                ParsedSourceFile parsed = TopLevelTypes.Parse(file);

                if (parsed.FileScopedNamespace is null)
                {
                    continue; // GlobalUsings.cs and similar type-less files; the one-type-per-file rule polices those.
                }

                string expected = ExpectedNamespace(project, file);

                if (parsed.FileScopedNamespace != expected)
                {
                    offenders.Add($"{project.Name}/{SourceProjects.RelativePath(file, project)}: namespace {parsed.FileScopedNamespace}, expected {expected}");
                }
            }
        }

        offenders.ShouldBeEmpty();
    }

    private static string ExpectedNamespace(SourceProject project, FileInfo file)
    {
        string? relativeDirectory = Path.GetDirectoryName(Path.GetRelativePath(project.Directory.FullName, file.FullName));

        if (string.IsNullOrEmpty(relativeDirectory))
        {
            return project.RootNamespace;
        }

        string suffix = relativeDirectory.Replace(Path.DirectorySeparatorChar, newChar: '.')
                                         .Replace(Path.AltDirectorySeparatorChar, newChar: '.');

        return $"{project.RootNamespace}.{suffix}";
    }
}
