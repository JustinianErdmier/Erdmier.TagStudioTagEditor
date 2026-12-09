namespace Erdmier.TagStudioTagEditor.Application.Tests.Unit.Features.Editing;

public sealed class UpdateTagHandlerTests
{
    private static readonly TagGraph Graph = SampleDocuments.ThreeTagsOneLink.Graph;

    private readonly RecordingLogger<UpdateTagHandler> _logger = new();

    private UpdateTagHandler CreateHandler() => new(_logger);

    [ Fact ]
    public async Task ASuccessReturnsTheGraphsEdit()
    {
        TagDraft draft = new() { Name = "Renamed", ParentIds = [ 1002 ] };

        ErrorOr<TagEdit> result = await CreateHandler().Handle(new UpdateTagCommand(Graph, TagId: 1001, draft), TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        result.Value.TagId.ShouldBe(1001);
        result.Value.Graph.ById[ 1001 ].Name.ShouldBe("Renamed");
        result.Value.Graph.Links.ShouldBe([ new TagLink(ChildId: 1001, ParentId: 1002) ]);
        _logger.Entries.ShouldNotContain(entry => entry.Level == LogLevel.Warning);
    }

    [ Fact ]
    public async Task AnErrorPassesThroughUnchangedAndIsLoggedAsAWarningWithoutTheName()
    {
        TagDraft draft = new() { Name = "Zanzibar" };

        ErrorOr<TagEdit> result = await CreateHandler().Handle(new UpdateTagCommand(Graph, TagId: 4242, draft), TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.FirstError.ShouldBe(TagErrors.NotFound(4242));
        _logger.Entries.ShouldContain(entry => entry.Level == LogLevel.Warning && entry.Text.Contains("Tag.NotFound"));
        _logger.Entries.ShouldNotContain(entry => entry.Text.Contains("Zanzibar"));
    }
}
