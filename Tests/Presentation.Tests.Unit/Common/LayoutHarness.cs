namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Common;

/// <summary>A <see cref="LayoutCoordinator" /> wired to a sender that records every layout and finishes each only when the test says so.</summary>
public sealed class LayoutHarness
{
    /// <summary>Initialises the harness.</summary>
    public LayoutHarness()
    {
        Measurer.WidthOf(Arg.Any<string>()).Returns(call => call.Arg<string>().Length * 10d);

        ISender sender = Substitute.For<ISender>();

        sender.Send(Arg.Any<ArrangeGraphQuery>(), Arg.Any<CancellationToken>())
              .Returns(call =>
              {
                  TaskCompletionSource<ErrorOr<LayoutResult>> completion = new();

                  Runs.Add(new RecordedLayout(call.Arg<ArrangeGraphQuery>().Request, call.Arg<CancellationToken>(), completion));

                  return new ValueTask<ErrorOr<LayoutResult>>(completion.Task);
              });

        Coordinator = new LayoutCoordinator(sender, Measurer, Time, Logger);
        Coordinator.FitRequested += (_, _) => FitScenes.Add(Coordinator.Scene);
    }

    /// <summary>Gets the coordinator under test.</summary>
    public LayoutCoordinator Coordinator { get; }

    /// <summary>Gets the measurer, which makes every letter 10 pixels wide.</summary>
    public ILabelMeasurer Measurer { get; } = Substitute.For<ILabelMeasurer>();

    /// <summary>Gets the logger.</summary>
    public RecordingLogger<LayoutCoordinator> Logger { get; } = new();

    /// <summary>Gets the clock, which moves only when the test advances it.</summary>
    public ManualTimeProvider Time { get; } = new();

    /// <summary>Gets every layout asked for, in order.</summary>
    public List<RecordedLayout> Runs { get; } = [];

    /// <summary>Gets the scene on show each time a fit was requested.</summary>
    public List<GraphScene?> FitScenes { get; } = [];

    /// <summary>Finishes a layout with a result that puts each tag at (10 × its ID, the run's number), so a test can tell which run's result is on show.</summary>
    /// <param name="index">The run's position in <see cref="Runs" />.</param>
    /// <returns>A task that ends once the coordinator has had its turn.</returns>
    public async Task CompleteAsync(int index)
    {
        RecordedLayout run = Runs[index];

        Dictionary<int, Point2> positions = run.Request.Graph.Tags.ToDictionary(tag => tag.Id, tag => new Point2(tag.Id * 10, index));

        run.Completion.SetResult(new LayoutResult(positions, new Dictionary<TagLink, IReadOnlyList<Point2>>()));

        await SettleAsync();
    }

    /// <summary>Finishes a layout with an error.</summary>
    /// <param name="index">The run's position in <see cref="Runs" />.</param>
    /// <returns>A task that ends once the coordinator has had its turn.</returns>
    public async Task FailAsync(int index)
    {
        Runs[index].Completion.SetResult(Error.Failure("Test.Failed", "The layout failed."));

        await SettleAsync();
    }

    /// <summary>Moves the clock on, then lets what that released run.</summary>
    /// <param name="by">How far to move the clock.</param>
    /// <returns>A task that ends once the coordinator has had its turn.</returns>
    public async Task AdvanceAsync(TimeSpan by)
    {
        Time.Advance(by);

        await SettleAsync();
    }

    /// <summary>Lets everything queued on the UI thread run.</summary>
    /// <returns>A task that ends once it has.</returns>
    public static async Task SettleAsync()
    {
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
    }
}
