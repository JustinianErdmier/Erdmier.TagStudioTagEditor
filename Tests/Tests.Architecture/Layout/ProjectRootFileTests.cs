namespace Erdmier.TagStudioTagEditor.Tests.Architecture.Layout;

/// <summary>
///     The only file at a project root is the <c>.csproj</c> (SDD §4.2). Everything else, Avalonia's start-up files included, lives under a folder that mirrors its namespace.
/// </summary>
public sealed class ProjectRootFileTests
{
    public static TheoryData<string> Projects
        => new(SourceProjects.All()
                             .Select(project => project.Name));

    [ Theory ]
    [ MemberData(nameof(Projects)) ]
    public void ProjectRootContainsOnlyTheProjectFile(string projectName)
    {
        SourceProject project = SourceProjects.All()
                                              .Single(candidate => candidate.Name == projectName);

        List<string> offenders = project.Directory
                                        .EnumerateFiles()
                                        .Select(file => file.Name)
                                        .Where(name => !name.EndsWith(value: ".csproj", StringComparison.OrdinalIgnoreCase))
                                        .ToList();

        offenders.ShouldBeEmpty($"{project.Name} has files at its root; move them under a folder that mirrors their namespace.");
    }
}
