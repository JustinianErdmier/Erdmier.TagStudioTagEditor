namespace Erdmier.TagStudioTagEditor.Application.Tests.Unit.Features.Layout;

public sealed class ArrangeGraphHandlerTests
{
    private static readonly LayoutRequest Request = new(TagGraph.Empty, new Dictionary<int, NodeSize>(), CanvasWidth: 1280, CanvasHeight: 700, LayoutKind.Hierarchical);

    private readonly ILayoutEngine _engine = Substitute.For<ILayoutEngine>();

    private ArrangeGraphHandler CreateHandler() => new(_engine);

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
}
