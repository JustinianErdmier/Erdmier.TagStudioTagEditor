namespace Erdmier.TagStudioTagEditor.Application.Tests.Unit.Features.Documents;

public sealed class OpenGraphHandlerTests
{
    private const StringComparison Comparison = StringComparison.OrdinalIgnoreCase;

    private static readonly GraphLocation Location = new(@"C:\graphs\a.json");
    private static readonly GraphDocument Document = new(TagGraph.Empty, Layout: null);

    private readonly IGraphStore _store = Substitute.For<IGraphStore>();
    private readonly RecordingLogger<OpenGraphHandler> _logger = new();

    private OpenGraphHandler CreateHandler() => new(_store, _logger);

    [ Fact ]
    public async Task SuccessPassesTheStoresValueThroughAndLogsInformation()
    {
        OpenedGraph opened = new(SampleDocuments.ThreeTagsOneLink, []);

        _store.LoadAsync(Location, TestContext.Current.CancellationToken).Returns(opened);

        ErrorOr<OpenedGraph> result = await CreateHandler().Handle(new OpenGraphCommand(Location), TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        result.Value.ShouldBeSameAs(opened);
        _logger.Entries.ShouldContain(entry => entry.Level == LogLevel.Information && entry.Text.Contains("3 tags") && entry.Text.Contains("1 links"));
        _logger.Entries.ShouldNotContain(entry => entry.Level == LogLevel.Warning);
    }

    [ Fact ]
    public async Task AnErrorPassesThroughUnchangedAndIsLoggedAsAWarning()
    {
        Error error = GraphFileErrors.ReadFailed(reason: "disk on fire");

        _store.LoadAsync(Location, TestContext.Current.CancellationToken).Returns(error);

        ErrorOr<OpenedGraph> result = await CreateHandler().Handle(new OpenGraphCommand(Location), TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.FirstError.ShouldBe(error);
        _logger.Entries.ShouldContain(entry => entry.Level == LogLevel.Warning && entry.Text.Contains("GraphFile.ReadFailed") && entry.Text.Contains("disk on fire"));
    }

    [ Fact ]
    public async Task AnErrorWithoutAReasonLeavesTheReasonOut()
    {
        _store.LoadAsync(Location, TestContext.Current.CancellationToken).Returns(GraphFileErrors.NotJson);

        await CreateHandler().Handle(new OpenGraphCommand(Location), TestContext.Current.CancellationToken);

        _logger.Entries.ShouldContain(entry => entry.Level == LogLevel.Warning && entry.Text.Contains("GraphFile.NotJson") && !entry.Text.Contains("reason", Comparison) && !entry.Text.Contains("null"));
    }

    [ Fact ]
    public async Task TheCancellationTokenIsPassedOn()
    {
        using CancellationTokenSource source = new();

        _store.LoadAsync(Location, source.Token).Returns(new OpenedGraph(Document, []));

        await CreateHandler().Handle(new OpenGraphCommand(Location), source.Token);

        await _store.Received(requiredNumberOfCalls: 1).LoadAsync(Location, source.Token);
    }

    [ Fact ]
    public async Task RepairsAreLoggedWithoutNames()
    {
        OpenedGraph opened = new(Document,
                                 [
                                     new GraphRepair(GraphRepairKind.DisambiguationCleared, Subject: "Secret"),
                                     new GraphRepair(GraphRepairKind.DisambiguationCleared, Subject: "Secret too"),
                                     new GraphRepair(GraphRepairKind.SelfLink)
                                 ]);

        _store.LoadAsync(Location, TestContext.Current.CancellationToken).Returns(opened);

        await CreateHandler().Handle(new OpenGraphCommand(Location), TestContext.Current.CancellationToken);

        List<(LogLevel Level, string Text)> warnings = _logger.Entries.Where(entry => entry.Level == LogLevel.Warning).ToList();

        warnings.Count.ShouldBe(expected: 2);
        warnings.ShouldContain(entry => entry.Text.Contains("DisambiguationCleared") && entry.Text.Contains('2'));
        warnings.ShouldContain(entry => entry.Text.Contains("SelfLink") && entry.Text.Contains('1'));
        _logger.Entries.ShouldNotContain(entry => entry.Text.Contains("Secret"));
        _logger.Entries.ShouldContain(entry => entry.Level == LogLevel.Information);
    }
}
