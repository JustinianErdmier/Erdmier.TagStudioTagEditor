using CommunityToolkit.Mvvm.Input;

using Erdmier.TagStudioTagEditor.Application.Features.Documents.LoadDemoGraph;
using Erdmier.TagStudioTagEditor.Application.Features.Documents.OpenGraph;
using Erdmier.TagStudioTagEditor.Application.Features.Documents.SaveGraph;
using Erdmier.TagStudioTagEditor.Application.Features.Editing.CreateTag;
using Erdmier.TagStudioTagEditor.Application.Features.Editing.DeleteTag;
using Erdmier.TagStudioTagEditor.Application.Features.Editing.UpdateTag;

using Microsoft.Extensions.Logging.Abstractions;

namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Common;

/// <summary>A <see cref="DocumentService" /> over a real <see cref="GraphViewModel" />, with substituted dialogues, toasts and sender that a test steers through its properties.</summary>
public sealed class DocumentFixture
{
    /// <summary>A tag a test can use.</summary>
    public static readonly Tag Alpha = new() { Id = 1000, Name = "Alpha" };

    /// <summary>Another tag a test can use.</summary>
    public static readonly Tag Beta = new() { Id = 1001, Name = "Beta" };

    /// <summary>Where the open picker points by default.</summary>
    public static readonly GraphLocation Somewhere = new(@"C:\graphs\one.json");

    /// <summary>Where the save picker points by default.</summary>
    public static readonly GraphLocation Elsewhere = new(@"C:\graphs\two.json");

    private DocumentFixture()
    {
        View = new GraphViewModel(Harness.Coordinator);
        Service = new DocumentService(Sender, Dialogs, Toasts, View, Logger);
        Tags = new TagCommands(Service, View, Dialogs, Sender, Toasts);

        // The editing slices are the real ones.
        Sender.Send(Arg.Any<CreateTagCommand>(), Arg.Any<CancellationToken>())
              .Returns(call => new CreateTagHandler(NullLogger<CreateTagHandler>.Instance).Handle(call.Arg<CreateTagCommand>(), call.Arg<CancellationToken>()));

        Sender.Send(Arg.Any<UpdateTagCommand>(), Arg.Any<CancellationToken>())
              .Returns(call => new UpdateTagHandler(NullLogger<UpdateTagHandler>.Instance).Handle(call.Arg<UpdateTagCommand>(), call.Arg<CancellationToken>()));

        Sender.Send(Arg.Any<DeleteTagCommand>(), Arg.Any<CancellationToken>())
              .Returns(call => new DeleteTagHandler(NullLogger<DeleteTagHandler>.Instance).Handle(call.Arg<DeleteTagCommand>(), call.Arg<CancellationToken>()));

        Dialogs.AskToDiscardAsync(Arg.Any<bool>()).Returns(call =>
        {
            Asked.Add(call.Arg<bool>());

            return AskGate is { } gate ? gate.Task : Task.FromResult(Answer);
        });

        Dialogs.PickFileToOpenAsync().Returns<Task<GraphLocation?>>(_ => OpenGate is { } gate ? gate.Task : Task.FromResult<GraphLocation?>(OpenPick));

        Dialogs.PickFileToSaveAsync(Arg.Any<string?>()).Returns<Task<GraphLocation?>>(call =>
        {
            SavePickedFor.Add(call.Arg<string?>());

            return Task.FromResult<GraphLocation?>(SavePick);
        });

        Sender.Send(Arg.Any<OpenGraphCommand>(), Arg.Any<CancellationToken>())
              .Returns(call =>
              {
                  Opened.Add(call.Arg<OpenGraphCommand>());

                  return OpenThrows ? throw new InvalidOperationException("The store broke.") : new ValueTask<ErrorOr<OpenedGraph>>(LoadGate?.Task ?? Task.FromResult(OpenResult));
              });

        Sender.Send(Arg.Any<LoadDemoGraphQuery>(), Arg.Any<CancellationToken>()).Returns(_ => new ValueTask<ErrorOr<GraphDocument>>(DemoGate?.Task ?? Task.FromResult(DemoResult)));

        Sender.Send(Arg.Any<SaveGraphCommand>(), Arg.Any<CancellationToken>())
              .Returns(call =>
              {
                  Saves.Add(call.Arg<SaveGraphCommand>());

                  return new ValueTask<ErrorOr<Success>>(SaveGate?.Task ?? Task.FromResult(SaveResult));
              });

        Toasts.When(toasts => toasts.Show(Arg.Any<ToastKind>(), Arg.Any<string>())).Do(call => Shown.Add((call.ArgAt<ToastKind>(0), call.ArgAt<string>(1))));
    }

    /// <summary>Gets the layouts, which finish only when a test says so.</summary>
    public LayoutHarness Harness { get; } = new();

    /// <summary>Gets the sender for the document's own requests.</summary>
    public ISender Sender { get; } = Substitute.For<ISender>();

    /// <summary>Gets the dialogues.</summary>
    public IDialogService Dialogs { get; } = Substitute.For<IDialogService>();

    /// <summary>Gets the toasts.</summary>
    public IToastService Toasts { get; } = Substitute.For<IToastService>();

    /// <summary>Gets the service's log.</summary>
    public RecordingLogger<DocumentService> Logger { get; } = new();

    /// <summary>Gets the canvas's view model.</summary>
    public GraphViewModel View { get; }

    /// <summary>Gets the service under test.</summary>
    public DocumentService Service { get; }

    /// <summary>Gets the tag commands over <see cref="Service" />.</summary>
    public TagCommands Tags { get; }

    /// <summary>Gets or sets what the discard prompt answers.</summary>
    public DiscardChoice Answer { get; set; } = DiscardChoice.Discard;

    /// <summary>Gets or sets a task that holds the discard prompt open until the test completes it.</summary>
    public TaskCompletionSource<DiscardChoice>? AskGate { get; set; }

    /// <summary>Gets or sets a task that holds the reading of a file open until the test completes it.</summary>
    public TaskCompletionSource<ErrorOr<OpenedGraph>>? LoadGate { get; set; }

    /// <summary>Gets or sets a task that holds the loading of the demo open until the test completes it.</summary>
    public TaskCompletionSource<ErrorOr<GraphDocument>>? DemoGate { get; set; }

    /// <summary>Gets or sets the file the open picker returns.</summary>
    public GraphLocation? OpenPick { get; set; } = Somewhere;

    /// <summary>Gets or sets a task that holds the open picker open until the test completes it.</summary>
    public TaskCompletionSource<GraphLocation?>? OpenGate { get; set; }

    /// <summary>Gets or sets the file the save picker returns.</summary>
    public GraphLocation? SavePick { get; set; } = Elsewhere;

    /// <summary>Gets or sets what opening a file gives.</summary>
    public ErrorOr<OpenedGraph> OpenResult { get; set; } = new OpenedGraph(new GraphDocument(TagGraph.From([ Alpha, Beta ], []), LayoutKind.Circular), []);

    /// <summary>Gets or sets whether the store throws when asked to open a file.</summary>
    public bool OpenThrows { get; set; }

    /// <summary>Gets or sets what loading the demo gives.</summary>
    public ErrorOr<GraphDocument> DemoResult { get; set; } = new GraphDocument(TagGraph.From([ Alpha ], []), null);

    /// <summary>Gets or sets what saving gives.</summary>
    public ErrorOr<Success> SaveResult { get; set; } = Result.Success;

    /// <summary>Gets or sets a task that holds a save open until the test completes it.</summary>
    public TaskCompletionSource<ErrorOr<Success>>? SaveGate { get; set; }

    /// <summary>Gets what the discard prompt was asked, as <c>canSave</c>.</summary>
    public List<bool> Asked { get; } = [];

    /// <summary>Gets the names the save picker was asked to suggest.</summary>
    public List<string?> SavePickedFor { get; } = [];

    /// <summary>Gets every file asked to be opened.</summary>
    public List<OpenGraphCommand> Opened { get; } = [];

    /// <summary>Gets every save sent.</summary>
    public List<SaveGraphCommand> Saves { get; } = [];

    /// <summary>Gets every toast shown, in order.</summary>
    public List<(ToastKind Kind, string Message)> Shown { get; } = [];

    /// <summary>Makes a fixture whose canvas is 1000 by 600.</summary>
    /// <returns>The fixture.</returns>
    public static async Task<DocumentFixture> CreateAsync()
    {
        DocumentFixture fixture = new();

        await fixture.View.ResizeCommand.ExecuteAsync(new Size(1000, 600));

        return fixture;
    }

    /// <summary>Makes a fixture with the demo (Alpha) open and then edited to Alpha and Beta: untitled and modified.</summary>
    /// <returns>The fixture.</returns>
    public static async Task<DocumentFixture> UntitledModifiedAsync()
    {
        DocumentFixture fixture = await CreateAsync();

        await fixture.RunAsync(fixture.Service.LoadDemoCommand);
        await fixture.ShowAsync(TagGraph.From([ Alpha, Beta ], []));

        fixture.Shown.Clear();

        return fixture;
    }

    /// <summary>Makes a fixture with a file opened and then edited: saved to <see cref="Somewhere" />, and modified.</summary>
    /// <returns>The fixture.</returns>
    public static async Task<DocumentFixture> FileModifiedAsync()
    {
        DocumentFixture fixture = await CreateAsync();

        await fixture.RunAsync(fixture.Service.OpenCommand);
        await fixture.ShowAsync(TagGraph.From([ Alpha ], []));

        fixture.Shown.Clear();
        fixture.Opened.Clear();

        return fixture;
    }

    /// <summary>Makes an edit that gives back a ready-made graph, and finishes the layout it waits for.</summary>
    /// <param name="graph">The graph after the edit.</param>
    /// <returns>A task that ends then.</returns>
    public Task ShowAsync(TagGraph graph) => FinishAsync(Service.EditAsync(_ => Task.FromResult<TagGraph?>(graph)));

    /// <summary>Runs a command to its end, finishing the layouts it waits for.</summary>
    /// <param name="command">The command.</param>
    /// <returns>A task that ends then.</returns>
    public Task RunAsync(IAsyncRelayCommand command) => FinishAsync(command.ExecuteAsync(null));

    /// <summary>Finishes the layouts a task waits for, and fails the test if it still has not ended.</summary>
    /// <param name="running">The task.</param>
    /// <returns>A task that ends then.</returns>
    public async Task FinishAsync(Task running)
    {
        for (int turn = 0; turn < 20 && !running.IsCompleted; turn++)
        {
            for (int index = 0; index < Harness.Runs.Count; index++)
            {
                if (!Harness.Runs[ index ].Completion.Task.IsCompleted)
                {
                    await Harness.CompleteAsync(index);
                }
            }

            await LayoutHarness.SettleAsync();
        }

        running.IsCompleted.ShouldBeTrue("the command should have ended");

        await running;
    }

    /// <summary>Gets a command by the name of its menu item.</summary>
    /// <param name="name">New, Open, Save, SaveAs, Close or LoadDemo.</param>
    /// <returns>The command.</returns>
    public IAsyncRelayCommand Command(string name)
        => name switch
        {
            "New"      => Service.NewCommand,
            "Open"     => Service.OpenCommand,
            "Save"     => Service.SaveCommand,
            "SaveAs"   => Service.SaveAsCommand,
            "Close"    => Service.CloseCommand,
            "LoadDemo" => Service.LoadDemoCommand,
            _          => throw new ArgumentOutOfRangeException(nameof(name))
        };

    /// <summary>Gets every command.</summary>
    public IEnumerable<IAsyncRelayCommand> AllCommands => [ Service.NewCommand, Service.OpenCommand, Service.SaveCommand, Service.SaveAsCommand, Service.CloseCommand, Service.LoadDemoCommand ];
}
