namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Common;

public sealed class DocumentEditRaceTests
{
    private static readonly Tag Alpha = DocumentFixture.Alpha;
    private static readonly Tag Beta = DocumentFixture.Beta;
    private static readonly Tag Gamma = new() { Id = 1002, Name = "Gamma" };
    private static readonly Tag Delta = new() { Id = 1003, Name = "Delta" };

    [ Fact ]
    public Task AnEditDuringTheLoadOfAFileIsAskedAbout()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            await f.RunAsync(f.Service.OpenCommand);

            f.Answer = DiscardChoice.Cancel;
            f.LoadGate = new TaskCompletionSource<ErrorOr<OpenedGraph>>();
            f.Opened.Clear();
            f.Shown.Clear();

            Task opening = f.Service.OpenCommand.ExecuteAsync(null);

            f.Opened.Count.ShouldBe(1);
            opening.IsCompleted.ShouldBeFalse();

            TagGraph edited = TagGraph.From([ Alpha, Beta, Gamma ], []);

            _ = f.Service.EditAsync(edited);

            f.LoadGate.SetResult(f.OpenResult);

            await f.FinishAsync(opening);

            f.Asked.ShouldBe([ true ]);
            f.Service.Graph.ShouldBeSameAs(edited);
            f.Service.IsModified.ShouldBeTrue();
            f.Shown.ShouldBeEmpty();
        });

    [ Fact ]
    public Task AnEditDuringTheOpenPickerIsAskedAbout()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            await f.RunAsync(f.Service.OpenCommand);

            f.Answer = DiscardChoice.Cancel;
            f.OpenGate = new TaskCompletionSource<GraphLocation?>();

            Task opening = f.Service.OpenCommand.ExecuteAsync(null);

            TagGraph edited = TagGraph.From([ Alpha, Beta, Gamma ], []);

            _ = f.Service.EditAsync(edited);

            f.OpenGate.SetResult(DocumentFixture.Elsewhere);

            await f.FinishAsync(opening);

            f.Asked.ShouldBe([ true ]);
            f.Service.Graph.ShouldBeSameAs(edited);
            f.Service.Location.ShouldBe(DocumentFixture.Somewhere);
        });

    [ Fact ]
    public Task AnEditDuringTheLoadOfTheDemoIsAskedAbout()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            await f.RunAsync(f.Service.NewCommand);

            f.Answer = DiscardChoice.Cancel;
            f.DemoGate = new TaskCompletionSource<ErrorOr<GraphDocument>>();

            Task loading = f.Service.LoadDemoCommand.ExecuteAsync(null);

            loading.IsCompleted.ShouldBeFalse();

            TagGraph edited = TagGraph.From([ Beta ], []);

            _ = f.Service.EditAsync(edited);

            f.DemoGate.SetResult(f.DemoResult);

            await f.FinishAsync(loading);

            f.Asked.ShouldBe([ true ]);
            f.Service.Graph.ShouldBeSameAs(edited);
            f.Shown.ShouldNotContain(toast => toast.Message == "Loaded the demo graph");
        });

    [ Fact ]
    public Task ADiscardAfterALateEditReplacesTheGraph()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            await f.RunAsync(f.Service.NewCommand);

            f.Answer = DiscardChoice.Discard;
            f.DemoGate = new TaskCompletionSource<ErrorOr<GraphDocument>>();

            Task loading = f.Service.LoadDemoCommand.ExecuteAsync(null);

            _ = f.Service.EditAsync(TagGraph.From([ Beta ], []));

            f.DemoGate.SetResult(f.DemoResult);

            await f.FinishAsync(loading);

            f.Asked.ShouldBe([ true ]);
            f.Service.Graph.Tags.ShouldBe([ Alpha ]);
            f.Service.IsModified.ShouldBeFalse();
        });

    [ Theory ]
    [ InlineData("New") ]
    [ InlineData("ConfirmLeave") ]
    public Task AnEditDuringThePromptsSaveIsAskedAbout(string how)
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.FileModifiedAsync();

            f.Answer = DiscardChoice.Save;
            f.SaveGate = new TaskCompletionSource<ErrorOr<Success>>();

            TagGraph before = f.Service.Graph;
            Task<bool> leaving = how == "New" ? Task.FromResult(false) : f.Service.ConfirmLeaveAsync();
            Task running = how == "New" ? f.Service.NewCommand.ExecuteAsync(null) : leaving;

            f.Saves.Count.ShouldBe(1);

            TagGraph edited = TagGraph.From([ Alpha, Beta, Gamma ], []);

            _ = f.Service.EditAsync(edited);

            f.Answer = DiscardChoice.Cancel;
            f.SaveGate.SetResult(Result.Success);

            await f.FinishAsync(running);

            f.Asked.ShouldBe([ true, true ]);
            f.Service.Graph.ShouldBeSameAs(edited);
            f.Service.IsModified.ShouldBeTrue();
            f.Service.Graph.ShouldNotBeSameAs(before);

            if (how == "ConfirmLeave")
            {
                leaving.Result.ShouldBeFalse();
            }
        });

    [ Fact ]
    public Task AnEditWhileTheSecondPromptIsUpIsSavedToo()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.FileModifiedAsync();

            f.Answer = DiscardChoice.Save;
            f.SaveGate = new TaskCompletionSource<ErrorOr<Success>>();

            Task running = f.Service.NewCommand.ExecuteAsync(null);

            _ = f.Service.EditAsync(TagGraph.From([ Alpha, Beta ], []));

            TagGraph latest = TagGraph.From([ Alpha, Beta, Gamma, Delta ], []);

            f.AskGate = new TaskCompletionSource<DiscardChoice>();
            f.SaveGate.SetResult(Result.Success);

            await LayoutHarness.SettleAsync();

            f.Asked.Count.ShouldBe(2);
            running.IsCompleted.ShouldBeFalse();

            _ = f.Service.EditAsync(latest);

            f.AskGate.SetResult(DiscardChoice.Save);

            await f.FinishAsync(running);

            f.Saves.Count.ShouldBe(2);
            f.Saves[ ^1 ].Document.Graph.ShouldBeSameAs(latest);
            f.Service.Graph.Tags.ShouldBeEmpty();
            f.Service.IsModified.ShouldBeFalse();
        });

    [ Fact ]
    public Task ReopeningTheOpenFileAfterALateSavedEditKeepsTheEdit()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.FileModifiedAsync();

            f.OpenPick = new GraphLocation(@"C:\GRAPHS\ONE.json");
            f.Answer = DiscardChoice.Discard;
            f.LoadGate = new TaskCompletionSource<ErrorOr<OpenedGraph>>();

            Task opening = f.Service.OpenCommand.ExecuteAsync(null);

            TagGraph edited = TagGraph.From([ Alpha, Beta, Gamma ], []);

            _ = f.Service.EditAsync(edited);

            // The second prompt saves the edit into the file that is being opened again.
            f.Answer = DiscardChoice.Save;
            f.LoadGate.SetResult(f.OpenResult);

            await f.FinishAsync(opening);

            f.Saves.ShouldHaveSingleItem().Document.Graph.ShouldBeSameAs(edited);
            f.Service.Graph.ShouldBeSameAs(edited);
            f.Service.IsModified.ShouldBeFalse();
            f.Service.Location.ShouldBe(DocumentFixture.Somewhere);
            f.Shown.ShouldNotContain(toast => toast.Message.StartsWith("Opened"));
        });

    [ Fact ]
    public Task OpeningTheOpenFileAgainUnmodifiedShowsTheNewCopy()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            await f.RunAsync(f.Service.OpenCommand);

            TagGraph fresh = TagGraph.From([ Alpha, Beta, Gamma ], []);

            f.OpenResult = new OpenedGraph(new GraphDocument(fresh, LayoutKind.Circular), []);

            await f.RunAsync(f.Service.OpenCommand);

            f.Service.Graph.ShouldBeSameAs(fresh);
            f.Service.Location.ShouldBe(DocumentFixture.Somewhere);
        });

    [ Fact ]
    public Task OpeningAnotherFileAfterALateSavedEditShowsThatFile()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.FileModifiedAsync();

            f.OpenPick = DocumentFixture.Elsewhere;
            f.Answer = DiscardChoice.Discard;
            f.LoadGate = new TaskCompletionSource<ErrorOr<OpenedGraph>>();

            Task opening = f.Service.OpenCommand.ExecuteAsync(null);

            _ = f.Service.EditAsync(TagGraph.From([ Alpha, Beta, Gamma ], []));

            f.Answer = DiscardChoice.Save;
            f.LoadGate.SetResult(f.OpenResult);

            await f.FinishAsync(opening);

            f.Service.Location.ShouldBe(DocumentFixture.Elsewhere);
            f.Service.Graph.Tags.ShouldBe([ Alpha, Beta ]);
            f.Service.IsModified.ShouldBeFalse();
        });

    [ Fact ]
    public Task DiscardingALateEditWhenReopeningTheOpenFileShowsTheFilesGraph()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.FileModifiedAsync();

            f.Answer = DiscardChoice.Discard;
            f.LoadGate = new TaskCompletionSource<ErrorOr<OpenedGraph>>();

            Task opening = f.Service.OpenCommand.ExecuteAsync(null);

            _ = f.Service.EditAsync(TagGraph.From([ Alpha, Beta, Gamma ], []));

            f.LoadGate.SetResult(f.OpenResult);

            await f.FinishAsync(opening);

            f.Service.Graph.Tags.ShouldBe([ Alpha, Beta ]);
            f.Service.IsModified.ShouldBeFalse();
        });
}
