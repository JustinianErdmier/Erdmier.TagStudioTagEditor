namespace Erdmier.TagStudioTagEditor.Tests.Architecture.SourceRules;

public sealed class OneTypePerFileTests
{
    private const string GlobalUsingsFileName = "GlobalUsings.cs";

    [ Fact ]
    public void EveryFileDeclaresAtMostOneTopLevelTypeNamedAfterTheFile()
    {
        List<string> offenders =
            [];

        foreach (SourceProject project in SourceProjects.All())
        {
            foreach (FileInfo file in SourceProjects.CSharpFiles(project))
            {
                ParsedSourceFile parsed = TopLevelTypes.Parse(file);

                string relative = SourceProjects.RelativePath(file, project);

                switch (parsed.TypeNames.Count)
                {
                    case 0 when file.Name != GlobalUsingsFileName:
                        offenders.Add($"{project.Name}/{relative}: declares no type (only GlobalUsings.cs may be type-less)");

                        break;

                    case > 1:
                        offenders.Add($"{project.Name}/{relative}: declares {parsed.TypeNames.Count} types ({string.Join(separator: ", ", parsed.TypeNames)})");

                        break;

                    case 1 when parsed.TypeNames[index: 0] != FileStem(file):
                        offenders.Add($"{project.Name}/{relative}: declares {parsed.TypeNames[index: 0]} but the file is named {FileStem(file)}");

                        break;
                }
            }
        }

        offenders.ShouldBeEmpty();
    }

    // MainWindow.axaml.cs → MainWindow; Foo.cs → Foo.
    private static string FileStem(FileInfo file)
    {
        const string codeBehindSuffix = ".axaml.cs";

        return file.Name.EndsWith(codeBehindSuffix, StringComparison.OrdinalIgnoreCase)
                   ? file.Name[..^codeBehindSuffix.Length]
                   : Path.GetFileNameWithoutExtension(file.Name);
    }
}
