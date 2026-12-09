namespace Erdmier.TagStudioTagEditor.Application.Tests.Unit.Features.Documents;

public sealed class SaveGraphHandlerTests
{
    private static readonly GraphLocation Location = new(@"C:\graphs\a.json");
    private static readonly GraphDocument Document = new(TagGraph.Empty, Layout: null);

    private readonly IGraphStore _store = Substitute.For<IGraphStore>();
    private readonly RecordingLogger<SaveGraphHandler> _logger = new();

    private SaveGraphHandler CreateHandler() => new(_store, _logger);

    [ Fact ]
    public async Task SuccessPassesTheStoresValueThroughAndLogsInformation()
    {
        _store.SaveAsync(Document, Location, TestContext.Current.CancellationToken).Returns(Result.Success);

        ErrorOr<Success> result = await CreateHandler().Handle(new SaveGraphCommand(Document, Location), TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        _logger.Entries.ShouldContain(entry => entry.Level == LogLevel.Information);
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
    public async Task TheCancellationTokenIsPassedOn()
    {
        using CancellationTokenSource source = new();

        _store.SaveAsync(Document, Location, source.Token).Returns(Result.Success);

        await CreateHandler().Handle(new SaveGraphCommand(Document, Location), source.Token);

        await _store.Received(requiredNumberOfCalls: 1).SaveAsync(Document, Location, source.Token);
    }
}