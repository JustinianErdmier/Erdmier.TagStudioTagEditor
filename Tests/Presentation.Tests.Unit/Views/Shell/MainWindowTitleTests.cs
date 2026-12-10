namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Views.Shell;

public sealed class MainWindowTitleTests
{
    [ Fact ]
    public Task TheTitleFollowsTheFileNameAndTheUnsavedMark()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            MainWindow window = ShellProbe.Show(f);

            window.Title.ShouldBe("TagStudio — Tag Editor");

            await f.RunAsync(f.Service.OpenCommand);
            Dispatcher.UIThread.RunJobs();

            window.Title.ShouldBe("TagStudio — Tag Editor — one.json");

            await f.FinishAsync(f.Service.EditAsync(TagGraph.From([ DocumentFixture.Alpha ], [])));
            Dispatcher.UIThread.RunJobs();

            window.Title.ShouldBe("TagStudio — Tag Editor — one.json  •");

            await f.RunAsync(f.Service.SaveCommand);
            Dispatcher.UIThread.RunJobs();

            window.Title.ShouldBe("TagStudio — Tag Editor — one.json");

            await f.RunAsync(f.Service.SaveAsCommand);
            Dispatcher.UIThread.RunJobs();

            window.Title.ShouldBe("TagStudio — Tag Editor — two.json");

            ShellProbe.Close(window);
        });
}
