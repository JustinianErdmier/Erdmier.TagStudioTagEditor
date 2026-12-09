namespace Erdmier.TagStudioTagEditor.Tests.Architecture.Common;

/// <summary>Loads the product assemblies by name. Loading by name (rather than via a marker type) keeps this working while an assembly is still empty.</summary>
public static class SolutionAssemblies
{
    public static Assembly Application => Assembly.Load(new AssemblyName(Namespaces.Application));

    public static Assembly Domain => Assembly.Load(new AssemblyName(Namespaces.Domain));

    public static Assembly Infrastructure => Assembly.Load(new AssemblyName(Namespaces.Infrastructure));

    public static Assembly Presentation => Assembly.Load(new AssemblyName(Namespaces.Presentation));
}
