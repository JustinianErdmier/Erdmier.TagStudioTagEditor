namespace Erdmier.TagStudioTagEditor.Tests.Architecture.SourceRules;

/// <summary>Parses a C# file with Roslyn and reports its top-level type declarations and namespace style.</summary>
public static class TopLevelTypes
{
    /// <summary>Parses <paramref name="file" />.</summary>
    public static ParsedSourceFile Parse(FileInfo file)
    {
        CompilationUnitSyntax root = CSharpSyntaxTree.ParseText(File.ReadAllText(file.FullName))
                                                     .GetCompilationUnitRoot();

        List<BaseNamespaceDeclarationSyntax> namespaces = root.Members.OfType<BaseNamespaceDeclarationSyntax>()
                                                              .ToList();

        List<string> typeNames = namespaces.SelectMany(ns => ns.Members)
                                           .Concat(root.Members.Where(member => member is not BaseNamespaceDeclarationSyntax))
                                           .Select(TypeName)
                                           .Where(name => name is not null)
                                           .Select(name => name!)
                                           .ToList();

        string? fileScoped = namespaces.OfType<FileScopedNamespaceDeclarationSyntax>()
                                       .Select(ns => ns.Name.ToString())
                                       .FirstOrDefault();

        bool hasBlock = namespaces.OfType<NamespaceDeclarationSyntax>()
                                  .Any();

        bool hasTypeOutside = root.Members.Any(member => TypeName(member) is not null);

        return new ParsedSourceFile(typeNames, fileScoped, hasBlock, hasTypeOutside);
    }

    private static string? TypeName(MemberDeclarationSyntax member)
        => member switch
        {
            BaseTypeDeclarationSyntax type      => type.Identifier.Text,
            DelegateDeclarationSyntax @delegate => @delegate.Identifier.Text,
            var _                               => null
        };
}
