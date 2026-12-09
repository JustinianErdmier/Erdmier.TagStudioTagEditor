namespace Erdmier.TagStudioTagEditor.Application.Tests.Unit.Features.Editing;

public sealed class DeleteTagHandlerTests
{
    private static readonly TagGraph Graph = SampleDocuments.ThreeTagsOneLink.Graph;

    private readonly RecordingLogger<DeleteTagHandler> _logger = new();

    private DeleteTagHandler CreateHandler() => new(_logger);

    [ Fact ]
    public async Task ASuccessReturnsTheGraphsEdit()
    {
        ErrorOr<TagEdit> result = await CreateHandler().Handle(new DeleteTagCommand(Graph, TagId: 1001), TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        result.Value.TagId.ShouldBe(1001);
        result.Value.Graph.ById.ContainsKey(1001).ShouldBeFalse();
        result.Value.Graph.Links.ShouldBeEmpty();
        _logger.Entries.ShouldNotContain(entry => entry.Level == LogLevel.Warning);
    }

    [ Fact ]
    public async Task DeletingABuiltInTagIsRefusedAndLoggedAsAWarning()
    {
        TagGraph graph = TagGraph.From([ new Tag { Id = 2, Name = "Zanzibar" } ], []);

        ErrorOr<TagEdit> result = await CreateHandler().Handle(new DeleteTagCommand(graph, TagId: 2), TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.FirstError.ShouldBe(TagErrors.BuiltIn(2));
        _logger.Entries.ShouldContain(entry => entry.Level == LogLevel.Warning && entry.Text.Contains("Tag.BuiltIn"));
        _logger.Entries.ShouldNotContain(entry => entry.Text.Contains("Zanzibar"));
    }
}
