namespace Erdmier.TagStudioTagEditor.Application.Tests.Unit.Features.Documents;

public sealed class LoadDemoGraphHandlerTests
{
    private static readonly GraphDocument Document = new(TagGraph.Empty, Layout: null);

    private readonly IDemoGraphSource _source = Substitute.For<IDemoGraphSource>();
    private readonly RecordingLogger<LoadDemoGraphHandler> _logger = new();

    private LoadDemoGraphHandler CreateHandler() => new(_source, _logger);

    [ Fact ]
    public async Task SuccessPassesTheSourcesValueThrough()
    {
        _source.LoadAsync(TestContext.Current.CancellationToken).Returns(Document);

        ErrorOr<GraphDocument> result = await CreateHandler().Handle(new LoadDemoGraphQuery(), TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        result.Value.ShouldBeSameAs(Document);
        _logger.Entries.ShouldNotContain(entry => entry.Level == LogLevel.Warning);
    }

    [ Fact ]
    public async Task AnErrorPassesThroughUnchangedAndIsLoggedAsAWarning()
    {
        Error error = GraphFileErrors.NotJson;

        _source.LoadAsync(TestContext.Current.CancellationToken).Returns(error);

        ErrorOr<GraphDocument> result = await CreateHandler().Handle(new LoadDemoGraphQuery(), TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.FirstError.ShouldBe(error);
        _logger.Entries.ShouldContain(entry => entry.Level == LogLevel.Warning && entry.Text.Contains("GraphFile.NotJson"));
    }

    [ Fact ]
    public async Task TheCancellationTokenIsPassedOn()
    {
        using CancellationTokenSource source = new();

        _source.LoadAsync(source.Token).Returns(Document);

        await CreateHandler().Handle(new LoadDemoGraphQuery(), source.Token);

        await _source.Received(requiredNumberOfCalls: 1).LoadAsync(source.Token);
    }
}
