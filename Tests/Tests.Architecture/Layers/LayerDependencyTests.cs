namespace Erdmier.TagStudioTagEditor.Tests.Architecture.Layers;

public sealed class LayerDependencyTests
{
    [ Fact ]
    public void DomainDoesNotDependOnAnyOuterLayer()
    {
        TestResult result = Types.InAssembly(SolutionAssemblies.Domain)
                                 .ShouldNot()
                                 .HaveDependencyOnAny(Namespaces.Application, Namespaces.Infrastructure, Namespaces.Presentation)
                                 .GetResult();

        (result.FailingTypeNames
         ??
         []).ShouldBeEmpty();

        result.IsSuccessful.ShouldBeTrue();
    }

    [ Fact ]
    public void ApplicationDoesNotDependOnInfrastructureOrPresentation()
    {
        TestResult result = Types.InAssembly(SolutionAssemblies.Application)
                                 .ShouldNot()
                                 .HaveDependencyOnAny(Namespaces.Infrastructure, Namespaces.Presentation)
                                 .GetResult();

        (result.FailingTypeNames
         ??
         []).ShouldBeEmpty();

        result.IsSuccessful.ShouldBeTrue();
    }

    [ Fact ]
    public void InfrastructureDoesNotDependOnPresentation()
    {
        TestResult result = Types.InAssembly(SolutionAssemblies.Infrastructure)
                                 .ShouldNot()
                                 .HaveDependencyOn(Namespaces.Presentation)
                                 .GetResult();

        (result.FailingTypeNames
         ??
         []).ShouldBeEmpty();

        result.IsSuccessful.ShouldBeTrue();
    }

    [ Fact ]
    public void PresentationReferencesInfrastructureOnlyFromTheCompositionRoot()
    {
        TestResult result = Types.InAssembly(SolutionAssemblies.Presentation)
                                 .That()
                                 .DoNotResideInNamespace(Namespaces.PresentationComposition)
                                 .ShouldNot()
                                 .HaveDependencyOn(Namespaces.Infrastructure)
                                 .GetResult();

        (result.FailingTypeNames
         ??
         []).ShouldBeEmpty();

        result.IsSuccessful.ShouldBeTrue();
    }

    [ Fact ]
    public void CompositionRootIsTheOnlyPlaceThatReferencesInfrastructure()
    {
        // Guards the exception itself: if the composition root ever stops referencing Infrastructure, the DI wiring has been moved somewhere else.
        Types.InAssembly(SolutionAssemblies.Presentation)
             .That()
             .ResideInNamespace(Namespaces.PresentationComposition)
             .And()
             .HaveNameEndingWith(end: "CompositionRoot")
             .GetTypes()
             .ShouldNotBeEmpty(customMessage: "the composition root has moved or been renamed; update Namespaces.PresentationComposition and this rule");

        TestResult result = Types.InAssembly(SolutionAssemblies.Presentation)
                                 .That()
                                 .ResideInNamespace(Namespaces.PresentationComposition)
                                 .And()
                                 .HaveNameEndingWith(end: "CompositionRoot")
                                 .Should()
                                 .HaveDependencyOn(Namespaces.Infrastructure)
                                 .GetResult();

        (result.FailingTypeNames
         ??
         []).ShouldBeEmpty();

        result.IsSuccessful.ShouldBeTrue();
    }
}
