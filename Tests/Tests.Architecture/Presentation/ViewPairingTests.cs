namespace Erdmier.TagStudioTagEditor.Tests.Architecture.Presentation;

public sealed class ViewPairingTests
{
    private const string ViewModelSuffix = "ViewModel.cs";

    private const string ViewSuffix = "View.axaml";

    private const string WindowExceptionStem = "MainWindow";

    private static DirectoryInfo PresentationDirectory
        => new(Path.Combine(RepositoryRoot.Locate()
                                          .FullName,
                            path2: "Source",
                            path3: "Presentation"));

    [ Fact ]
    public void EveryViewHasAViewModelAtTheParallelPath()
    {
        DirectoryInfo views = new(Path.Combine(PresentationDirectory.FullName, path2: "Views"));

        List<string> offenders = views.EnumerateFiles("*" + ViewSuffix, SearchOption.AllDirectories)
                                      .Select(view => Path.GetRelativePath(views.FullName, view.FullName))
                                      .Select(relative => relative[..^ViewSuffix.Length])
                                      .Where(stem => !File.Exists(Path.Combine(PresentationDirectory.FullName, path2: "ViewModels", stem + ViewModelSuffix)))
                                      .Select(stem => $"Views/{stem}{ViewSuffix} has no ViewModels/{stem}{ViewModelSuffix}")
                                      .ToList();

        offenders.ShouldBeEmpty();
    }

    [ Fact ]
    public void EveryViewModelHasAViewAtTheParallelPath()
    {
        DirectoryInfo viewModels = new(Path.Combine(PresentationDirectory.FullName, path2: "ViewModels"));

        if (!viewModels.Exists)
        {
            return; // Nothing to pair yet.
        }

        List<string> offenders = viewModels.EnumerateFiles("*" + ViewModelSuffix, SearchOption.AllDirectories)
                                           .Select(viewModel => Path.GetRelativePath(viewModels.FullName, viewModel.FullName))
                                           .Select(relative => relative[..^ViewModelSuffix.Length])
                                           .Where(stem => Path.GetFileName(stem) != WindowExceptionStem)
                                           .Where(stem => !File.Exists(Path.Combine(PresentationDirectory.FullName, path2: "Views", stem + ViewSuffix)))
                                           .Select(stem => $"ViewModels/{stem}{ViewModelSuffix} has no Views/{stem}{ViewSuffix}")
                                           .ToList();

        offenders.ShouldBeEmpty();
    }
}
