namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.ViewModels.Shell;

public sealed class MenuBarViewModelTests
{
    [ Fact ]
    public Task TheCountsFollowTheGraph()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            MenuBarViewModel viewModel = new(f.Service);
            List<string?> changed = [];

            viewModel.PropertyChanged += (_, change) => changed.Add(change.PropertyName);

            viewModel.Counts.ShouldBe("0 tags · 0 relationships");

            // The demo's size: 28 tags in a ring, so 28 relationships.
            Tag[] tags = Enumerable.Range(1000, 28).Select(id => new Tag { Id = id, Name = "T" + id }).ToArray();
            TagLink[] links = Enumerable.Range(0, 28).Select(index => new TagLink(tags[ index ].Id, tags[ (index + 1) % 28 ].Id)).ToArray();

            f.DemoResult = new GraphDocument(TagGraph.From(tags, links), null);

            await f.RunAsync(f.Service.LoadDemoCommand);

            viewModel.Counts.ShouldBe("28 tags · 28 relationships");
            changed.ShouldContain(nameof(MenuBarViewModel.Counts));

            await f.RunAsync(f.Service.CloseCommand);

            viewModel.Counts.ShouldBe("0 tags · 0 relationships");
        });
}
