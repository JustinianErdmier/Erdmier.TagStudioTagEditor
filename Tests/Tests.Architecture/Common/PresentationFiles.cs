namespace Erdmier.TagStudioTagEditor.Tests.Architecture.Common;

/// <summary>Locates the Presentation project's files.</summary>
public static class PresentationFiles
{
    /// <summary>The <c>Source/Presentation</c> directory.</summary>
    public static DirectoryInfo Directory
        => new(Path.Combine(RepositoryRoot.Locate()
                                          .FullName,
                            path2: "Source",
                            path3: "Presentation"));
}
