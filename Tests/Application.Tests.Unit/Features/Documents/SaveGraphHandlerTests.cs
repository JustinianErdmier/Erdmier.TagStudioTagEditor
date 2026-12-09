namespace Erdmier.TagStudioTagEditor.Application.Tests.Unit.Features.Documents;

public sealed class SaveGraphHandlerTests
{
    private const StringComparison Comparison = StringComparison.OrdinalIgnoreCase;

    private static readonly GraphLocation Location = new(@"C:\graphs\a.json");

    private static readonly GraphDocument Document = SampleDocuments.ThreeTagsOneLink;

    private readonly IGraphStore _store = Substitute.For<IGraphStore>();
    private readonly RecordingLogger<SaveGraphHandler> _logger = new();

    private SaveGraphHandler CreateHandler() => new(_store, _logger);

    [ Fact ]
    public async Task SuccessPassesTheStoresValueThroughAndLogsInformation()
    {
        _store.SaveAsync(Document, Location, TestContext.Current.CancellationToken).Returns(Result.Success);

        ErrorOr<Success> result = await CreateHandler().Handle(new SaveGraphCommand(Document, Location), TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        _logger.Entries.ShouldContain(entry => entry.Level == LogLevel.Information && entry.Text.Contains("3 tags") && entry.Text.Contains("1 links"));
        _logger.Entries.ShouldNotContain(entry => entry.Level == LogLevel.Warning);
    }

    [ Fact ]
    public async Task AnErrorPassesThroughUnchangedAndIsLoggedAsAWarning()
    {
        Error error = GraphFileErrors.WriteFailed(reason: "disk full");

        _store.SaveAsync(Document, Location, TestContext.Current.CancellationToken).Returns(error);

        ErrorOr<Success> result = await CreateHandler().Handle(new SaveGraphCommand(Document, Location), TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.FirstError.ShouldBe(error);
        _logger.Entries.ShouldContain(entry => entry.Level == LogLevel.Warning && entry.Text.Contains("GraphFile.WriteFailed") && entry.Text.Contains("disk full"));
    }

    [ Fact ]
    public async Task AnErrorWithoutAReasonLeavesTheReasonOut()
    {
        _store.SaveAsync(Document, Location, TestContext.Current.CancellationToken).Returns(GraphFileErrors.NotJson);

        await CreateHandler().Handle(new SaveGraphCommand(Document, Location), TestContext.Current.CancellationToken);

        _logger.Entries.ShouldContain(entry => entry.Level == LogLevel.Warning && entry.Text.Contains("GraphFile.NotJson") && !entry.Text.Contains("reason", Comparison) && !entry.Text.Contains("null"));
    }

    [ Fact ]
    public async Task TheCancellationTokenIsPassedOn()
    {
        using CancellationTokenSource source = new();

        _store.SaveAsync(Document, Location, source.Token).Returns(Result.Success);

        await CreateHandler().Handle(new SaveGraphCommand(Document, Location), source.Token);

        await _store.Received(requiredNumberOfCalls: 1).SaveAsync(Document, Location, source.Token);
    }
}
