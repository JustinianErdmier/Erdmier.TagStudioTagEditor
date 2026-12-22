namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.ViewModels.Sidebar;

public sealed class SidebarViewModelTests
{
    private static readonly Tag Favourite = new() { Id = 1, Name = "Favorite" };
    private static readonly Tag Zoo = new() { Id = 1000, Name = "zoo", IsCategory = true };
    private static readonly Tag Animals = new() { Id = 1001, Name = "Animals", IsCategory = true };
    private static readonly Tag Plants = new() { Id = 1002, Name = "Plants", IsCategory = true };
    private static readonly Tag Mammal = new() { Id = 1003, Name = "Mammal", Shorthand = "M" };
    private static readonly Tag Cat = new()
    {
        Id = 1004, Name = "Cat", Shorthand = "C", Aliases = [ "Feline", "Moggy" ], IsHidden = true, DisambiguationId = 1003, ExclusionIds = [ 1002 ]
    };
    private static readonly Tag Tabby = new() { Id = 1005, Name = "Tabby", DisambiguationId = 1004 };

    private static TagGraph Graph()
        => TagGraph.From(
            [ Favourite, Zoo, Animals, Plants, Mammal, Cat, Tabby ],
            [ new TagLink(1004, 1003), new TagLink(1004, 1000), new TagLink(1004, 1002), new TagLink(1003, 1001), new TagLink(1005, 1004), new TagLink(1, 1004) ]);

    private static async Task<(DocumentFixture Fixture, SidebarViewModel Sidebar)> OpenAsync()
    {
        DocumentFixture f = await DocumentFixture.CreateAsync();
        SidebarViewModel sidebar = new(f.Service, f.View, f.Tags);

        await f.ShowAsync(Graph());

        return (f, sidebar);
    }

    [ Fact ]
    public void TheDetailsAreWorkedOut()
    {
        TagGraph graph = Graph();
        TagDetails details = TagDetails.Of(graph, graph.ById[1004]);

        details.DisplayName.ShouldBe("Cat (M)");
        details.BaseName.ShouldBe("Cat");
        details.BaseNameLine.ShouldBe("Base name: Cat");
        details.IsCategory.ShouldBeFalse();
        details.IsBuiltIn.ShouldBeFalse();
        details.IsHidden.ShouldBeTrue();
        details.Shorthand.ShouldBe("C");
        details.Aliases.ShouldBe([ "Feline", "Moggy" ]);
        details.Parents.ShouldBe([ new TagChip(1003, "Mammal (M)", true), new TagChip(1000, "zoo"), new TagChip(1002, "Plants") ]);
        details.ShownUnder.ShouldBe([ new TagChip(1001, "◆ Animals"), new TagChip(1000, "◆ zoo") ]);
        details.HiddenFrom.ShouldBe([ new TagChip(1002, "Plants") ]);
        details.Children.ShouldBe([ new TagChip(1005, "Tabby (C)"), new TagChip(1, "Favorite") ]);
    }

    [ Fact ]
    public void TheEmptyPartsAreLeftOut()
    {
        TagGraph graph = TagGraph.From([ Favourite ], []);
        TagDetails details = TagDetails.Of(graph, graph.ById[1]);

        details.DisplayName.ShouldBe("Favorite");
        details.BaseName.ShouldBeNull();
        details.BaseNameLine.ShouldBeNull();
        details.IsBuiltIn.ShouldBeTrue();
        details.Shorthand.ShouldBeEmpty();
        details.Aliases.ShouldBeEmpty();
        details.Parents.ShouldBeEmpty();
        details.ShownUnder.ShouldBeEmpty();
        details.HiddenFrom.ShouldBeEmpty();
        details.Children.ShouldBeEmpty();
    }

    [ Fact ]
    public void ACategoryShowsUnderItself()
    {
        TagGraph graph = Graph();
        TagDetails details = TagDetails.Of(graph, graph.ById[1000]);

        details.IsCategory.ShouldBeTrue();
        details.ShownUnder.ShouldBe([ new TagChip(1000, "◆ zoo (itself)") ]);
    }

    [ Fact ]
    public void ALoopOfParentsShows()
    {
        TagGraph graph = TagGraph.From([ Zoo, Animals ], [ new TagLink(1000, 1001), new TagLink(1001, 1000) ]);
        TagDetails details = TagDetails.Of(graph, graph.ById[1000]);

        details.Parents.ShouldBe([ new TagChip(1001, "Animals") ]);
        details.Children.ShouldBe([ new TagChip(1001, "Animals") ]);
        details.ShownUnder.ShouldBe([ new TagChip(1001, "◆ Animals"), new TagChip(1000, "◆ zoo (itself)") ]);
    }

    [ Fact ]
    public Task TheSidebarFollowsTheSelection()
        => HeadlessSession.RunAsync(async () =>
        {
            (DocumentFixture f, SidebarViewModel sidebar) = await OpenAsync();
            List<string?> changed = [];

            sidebar.PropertyChanged += (_, change) => changed.Add(change.PropertyName);

            sidebar.Details.ShouldBeNull();

            f.View.SelectedTagId = 1004;

            sidebar.Details.ShouldNotBeNull().DisplayName.ShouldBe("Cat (M)");
            changed.ShouldContain(nameof(SidebarViewModel.Details));

            sidebar.SelectCommand.Execute(1003);

            f.View.SelectedTagId.ShouldBe(1003);
            sidebar.Details.ShouldNotBeNull().DisplayName.ShouldBe("Mammal");

            f.View.SelectedTagId = null;

            sidebar.Details.ShouldBeNull();
        });

    [ Fact ]
    public Task TheSidebarFollowsAnEdit()
        => HeadlessSession.RunAsync(async () =>
        {
            (DocumentFixture f, SidebarViewModel sidebar) = await OpenAsync();

            f.View.SelectedTagId = 1003;

            await f.ShowAsync(f.Service.Graph.Update(1003, new TagDraft { Name = "Beast" }).Value.Graph);

            sidebar.Details.ShouldNotBeNull().DisplayName.ShouldBe("Beast");
            sidebar.Details.Parents.ShouldBeEmpty();
        });

    [ Fact ]
    public Task DeletingTheTagHidesIt()
        => HeadlessSession.RunAsync(async () =>
        {
            (DocumentFixture f, SidebarViewModel sidebar) = await OpenAsync();

            f.View.SelectedTagId = 1003;

            await f.ShowAsync(f.Service.Graph.Delete(1003).Value.Graph);

            sidebar.Details.ShouldBeNull();
        });

    [ Fact ]
    public Task ClosingTheGraphHidesIt()
        => HeadlessSession.RunAsync(async () =>
        {
            (DocumentFixture f, SidebarViewModel sidebar) = await OpenAsync();

            f.View.SelectedTagId = 1003;

            await f.RunAsync(f.Service.CloseCommand);

            sidebar.Details.ShouldBeNull();
        });
}
