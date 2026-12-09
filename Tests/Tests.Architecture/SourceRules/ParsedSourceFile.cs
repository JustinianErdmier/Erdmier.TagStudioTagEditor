namespace Erdmier.TagStudioTagEditor.Tests.Architecture.SourceRules;

/// <summary>The structural facts about one <c>.cs</c> file that the source rules assert on.</summary>
/// <param name="TypeNames">Names of every top-level type (class, record, struct, interface, enum, delegate) declared in the file.</param>
/// <param name="FileScopedNamespace">The file-scoped namespace, or <see langword="null" /> when the file declares none.</param>
/// <param name="HasBlockNamespace">Whether the file uses a block-scoped <c>namespace X { }</c>.</param>
/// <param name="HasTypeOutsideNamespace">Whether any type is declared directly in the compilation unit.</param>
public sealed record ParsedSourceFile(IReadOnlyList<string> TypeNames,
                                      string?               FileScopedNamespace,
                                      bool                  HasBlockNamespace,
                                      bool                  HasTypeOutsideNamespace);
