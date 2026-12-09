namespace Erdmier.TagStudioTagEditor.Tests.Architecture.Layout;

public sealed class MainWindowLineCapTests
{
    private const int MaximumLines = 100;

    [ Fact ]
    public void MainWindowXamlIsChromeOnly()
    {
        string path = Path.Combine(PresentationFiles.Directory.FullName, path2: "Views", path3: "Shell", path4: "MainWindow.axaml");

        File.Exists(path)
            .ShouldBeTrue($"Expected the shell window at {path}.");

        int lines = File.ReadAllLines(path)
                        .Length;

        lines.ShouldBeLessThanOrEqualTo(MaximumLines, customMessage: "MainWindow.axaml is chrome only; move content into a UserControl + ViewModel pair.");
    }
}
