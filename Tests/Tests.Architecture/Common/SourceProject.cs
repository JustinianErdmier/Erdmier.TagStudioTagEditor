namespace Erdmier.TagStudioTagEditor.Tests.Architecture.Common;

/// <summary>One project directory in the solution.</summary>
/// <param name="Name">The folder / project name, e.g. <c>Domain</c> or <c>Domain.Tests.Unit</c>.</param>
/// <param name="RootNamespace">The root namespace declared in the <c>.csproj</c>, e.g. <c>Erdmier.TagStudioTagEditor.Domain</c>.</param>
/// <param name="Directory">The directory containing the <c>.csproj</c>.</param>
public sealed record SourceProject(string Name, string RootNamespace, DirectoryInfo Directory);
