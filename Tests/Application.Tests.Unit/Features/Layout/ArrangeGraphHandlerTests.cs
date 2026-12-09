namespace Erdmier.TagStudioTagEditor.Application.Tests.Unit.Features.Layout;

public sealed class ArrangeGraphHandlerTests
{
    private static readonly LayoutRequest Request = new(TagGraph.Empty, new Dictionary<int, NodeSize>(), CanvasWidth: 1280, CanvasHeight: 700, LayoutKind.Hierarchical);

    private readonly ILayoutEngine _engine = Substitute.For<ILayoutEngine>();
    private readonly RecordingLogger<ArrangeGraphHandler> _logger = new();
    private readonly SteppedTimeProvider _time = new();

    private ArrangeGraphHandler CreateHandler() => new(_engine, _time, _logger);

    [ Fact ]
    public async Task PassesTheRequestAndTokenToTheEngineAndReturnsItsResult()
    {
        using CancellationTokenSource source = new();

        LayoutResult expected = new(new Dictionary<int, Point2> { [ 1 ] = new Point2(1, 2) }, new Dictionary<TagLink, IReadOnlyList<Point2>>());

        _engine.Run(Request, source.Token).Returns(expected);

        ErrorOr<LayoutResult> result = await CreateHandler().Handle(new ArrangeGraphQuery(Request), source.Token);

        result.IsError.ShouldBeFalse();
        result.Value.ShouldBeSameAs(expected);
        _engine.Received(requiredNumberOfCalls: 1).Run(Request, source.Token);
    }

    [ Fact ]
    public async Task CancellationPropagates()
    {
        using CancellationTokenSource source = new();

        await source.CancelAsync();

        _engine.Run(Request, source.Token).Returns(_ => throw new OperationCanceledException(source.Token));

        await Should.ThrowAsync<OperationCanceledException>(async () => await CreateHandler().Handle(new ArrangeGraphQuery(Request), source.Token));
    }

    [ Fact ]
    public async Task ASuccessfulRunLogsItsKindSizeAndDurationAtInformation()
    {
        LayoutRequest request = Request with { Graph = SampleDocuments.ThreeTagsOneLink.Graph, Kind = LayoutKind.Circular };

        _engine.Run(request, TestContext.Current.CancellationToken)
               .Returns(_ =>
               {
                   _time.Advance(milliseconds: 42);

                   return new LayoutResult(new Dictionary<int, Point2>(), new Dictionary<TagLink, IReadOnlyList<Point2>>());
               });

        await CreateHandler().Handle(new ArrangeGraphQuery(request), TestContext.Current.CancellationToken);

        _logger.Entries.ShouldContain(entry => entry.Level == LogLevel.Information
                                            && entry.Text.Contains("Circular")
                                            && entry.Text.Contains("3 tags")
                                            && entry.Text.Contains("1 links")
                                            && entry.Text.Contains("42 ms"));
    }

    [ Fact ]
    public async Task ACancelledRunLogsNothing()
    {
        using CancellationTokenSource source = new();

        await source.CancelAsync();

        _engine.Run(Request, source.Token).Returns(_ => throw new OperationCanceledException(source.Token));

        await Should.ThrowAsync<OperationCanceledException>(async () => await CreateHandler().Handle(new ArrangeGraphQuery(Request), source.Token));

        _logger.Entries.ShouldBeEmpty();
    }
}
