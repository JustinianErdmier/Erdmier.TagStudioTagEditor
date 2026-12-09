namespace Erdmier.TagStudioTagEditor.Application.Tests.Unit.Features.Editing;

public sealed class CreateTagHandlerTests
{
    private static readonly TagGraph Graph = SampleDocuments.ThreeTagsOneLink.Graph;

    private readonly RecordingLogger<CreateTagHandler> _logger = new();

    private CreateTagHandler CreateHandler() => new(_logger);

    [ Fact ]
    public async Task ASuccessReturnsTheGraphsEdit()
    {
        TagDraft draft = new() { Name = "New", ParentIds = [ 1000 ] };

        ErrorOr<TagEdit> result = await CreateHandler().Handle(new CreateTagCommand(Graph, draft), TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        result.Value.TagId.ShouldBe(1003);
        result.Value.Graph.ById[ 1003 ].Name.ShouldBe("New");
        result.Value.Graph.Links.ShouldContain(new TagLink(ChildId: 1003, ParentId: 1000));
        _logger.Entries.ShouldNotContain(entry => entry.Level == LogLevel.Warning);
    }

    [ Fact ]
    public async Task AnErrorPassesThroughUnchangedAndIsLoggedAsAWarningWithoutTheName()
    {
        TagDraft draft = new() { Name = "Zanzibar", ParentIds = [ 4242 ] };

        ErrorOr<TagEdit> result = await CreateHandler().Handle(new CreateTagCommand(Graph, draft), TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.FirstError.ShouldBe(TagErrors.NotFound(4242));
        _logger.Entries.ShouldContain(entry => entry.Level == LogLevel.Warning && entry.Text.Contains("Tag.NotFound"));
        _logger.Entries.ShouldNotContain(entry => entry.Text.Contains("Zanzibar"));
    }
}
