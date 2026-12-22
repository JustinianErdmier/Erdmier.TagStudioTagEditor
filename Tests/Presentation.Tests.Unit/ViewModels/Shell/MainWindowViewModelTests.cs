namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.ViewModels.Shell;

public sealed class MainWindowViewModelTests
{
    private static MainWindowViewModel ViewModelOver(DocumentFixture f) => new(f.Service, f.View, new MenuBarViewModel(f.Service), new ToolbarViewModel(f.View, f.Tags), new CanvasOverlayViewModel(f.Service, f.Tags), new SidebarViewModel(f.Service, f.View, f.Tags), new GraphContextMenuViewModel(f.Tags), new ToastHostViewModel(new ManualTimeProvider()));

    [ Theory ]
    [ InlineData("nothing open", "TagStudio — Tag Editor") ]
    [ InlineData("untitled", "TagStudio — Tag Editor — Untitled") ]
    [ InlineData("untitled and modified", "TagStudio — Tag Editor — Untitled  •") ]
    [ InlineData("file", "TagStudio — Tag Editor — my.tags.json") ]
    [ InlineData("file and modified", "TagStudio — Tag Editor — my.tags.json  •") ]
    public Task TheTitleFollowsTheDocument(string state, string expected)
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            MainWindowViewModel viewModel = ViewModelOver(f);
            List<string?> changed = [];

            viewModel.PropertyChanged += (_, change) => changed.Add(change.PropertyName);

            f.OpenPick = new GraphLocation(@"C:\x\my.tags.json");

            if (state.StartsWith("untitled", StringComparison.Ordinal))
            {
                await f.RunAsync(f.Service.LoadDemoCommand);
            }
            else if (state.StartsWith("file", StringComparison.Ordinal))
            {
                await f.RunAsync(f.Service.OpenCommand);
            }

            if (state.EndsWith("modified", StringComparison.Ordinal))
            {
                await f.ShowAsync(TagGraph.From([ DocumentFixture.Alpha, DocumentFixture.Beta ], []));
            }

            viewModel.Title.ShouldBe(expected);

            if (state != "nothing open")
            {
                changed.ShouldContain(nameof(MainWindowViewModel.Title));
            }
        });

    [ Fact ]
    public Task ClosingTheDocumentRestoresTheStartTitle()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            MainWindowViewModel viewModel = ViewModelOver(f);

            await f.RunAsync(f.Service.OpenCommand);
            await f.RunAsync(f.Service.CloseCommand);

            viewModel.Title.ShouldBe(Strings.AppTitle);
        });
}
