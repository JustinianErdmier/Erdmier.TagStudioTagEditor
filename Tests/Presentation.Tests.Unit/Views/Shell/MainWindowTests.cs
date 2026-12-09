namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Views.Shell;

public sealed class MainWindowTests
{
    [ Fact ]
    public Task OpensWithTheStartTitle()
        => HeadlessSession.RunAsync(() =>
        {
            MainWindow window = new()
            {
                DataContext = new MainWindowViewModel()
            };

            window.Show();

            window.IsVisible.ShouldBeTrue();
            window.Title.ShouldBe(MainWindowViewModel.StartTitle);

            window.Close();
        });
}
