namespace Erdmier.TagStudioTagEditor.Tests.Architecture.SourceRules;

public sealed class FileScopedNamespaceTests
{
    [ Fact ]
    public void EveryTypeLivesInAFileScopedNamespace()
    {
        List<string> offenders =
            [];

        foreach (SourceProject project in SourceProjects.All())
        {
            foreach (FileInfo file in SourceProjects.CSharpFiles(project))
            {
                ParsedSourceFile parsed = TopLevelTypes.Parse(file);

                string relative = SourceProjects.RelativePath(file, project);

                if (parsed.HasBlockNamespace)
                {
                    offenders.Add($"{project.Name}/{relative}: uses a block-scoped namespace");
                }

                if (parsed.HasTypeOutsideNamespace)
                {
                    offenders.Add($"{project.Name}/{relative}: declares a type outside any namespace");
                }
            }
        }

        offenders.ShouldBeEmpty();
    }
}
