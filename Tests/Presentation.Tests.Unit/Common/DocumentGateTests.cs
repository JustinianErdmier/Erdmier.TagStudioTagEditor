using CommunityToolkit.Mvvm.Input;

namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Common;

public sealed class DocumentGateTests
{
    private static readonly Tag Alpha = DocumentFixture.Alpha;

    [ Fact ]
    public Task OnlyOneCommandRunsAtATime()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            await f.RunAsync(f.Service.LoadDemoCommand);

            Dictionary<IAsyncRelayCommand, int> raised = f.AllCommands.ToDictionary(command => command, _ => 0);

            foreach (IAsyncRelayCommand command in raised.Keys)
            {
                command.CanExecuteChanged += (_, _) => raised[ command ]++;
                command.CanExecute(null).ShouldBeTrue();
            }

            f.OpenGate = new TaskCompletionSource<GraphLocation?>();

            Task first = f.Service.OpenCommand.ExecuteAsync(null);
            Task second = f.Service.OpenCommand.ExecuteAsync(null);

            f.Service.IsBusy.ShouldBeTrue();
            second.IsCompleted.ShouldBeTrue();
            first.IsCompleted.ShouldBeFalse();
            await f.Dialogs.Received(1).PickFileToOpenAsync();
            f.AllCommands.ShouldAllBe(command => !command.CanExecute(null));
            raised.Values.ShouldAllBe(count => count > 0);

            // Nothing else may start, whichever way it is asked.
            Task other = f.Service.CloseCommand.ExecuteAsync(null);

            other.IsCompleted.ShouldBeTrue();
            (await f.Service.ConfirmLeaveAsync()).ShouldBeFalse();
            f.Service.IsOpen.ShouldBeTrue();

            f.OpenGate.SetResult(null);

            await f.FinishAsync(first);

            f.Service.IsBusy.ShouldBeFalse();
            f.AllCommands.ShouldAllBe(command => command.CanExecute(null));
        });

    [ Fact ]
    public Task CommandsFollowTheDocument()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            f.Service.SaveCommand.CanExecute(null).ShouldBeFalse();
            f.Service.SaveAsCommand.CanExecute(null).ShouldBeFalse();
            f.Service.CloseCommand.CanExecute(null).ShouldBeFalse();
            f.Service.NewCommand.CanExecute(null).ShouldBeTrue();

            await f.RunAsync(f.Service.NewCommand);

            f.Service.CloseCommand.CanExecute(null).ShouldBeTrue();
            f.Service.SaveCommand.CanExecute(null).ShouldBeFalse();

            await f.ShowAsync(TagGraph.From([ Alpha ], []));

            f.Service.SaveCommand.CanExecute(null).ShouldBeTrue();
            f.Service.SaveAsCommand.CanExecute(null).ShouldBeTrue();

            await f.RunAsync(f.Service.CloseCommand);

            f.Service.CloseCommand.CanExecute(null).ShouldBeFalse();
            f.Service.SaveCommand.CanExecute(null).ShouldBeFalse();
        });

    [ Fact ]
    public Task IsBusyEndsAfterAThrow()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.FileModifiedAsync();

            f.OpenThrows = true;

            TagGraph graph = f.Service.Graph;

            await Should.ThrowAsync<InvalidOperationException>(() => f.Service.OpenCommand.ExecuteAsync(null));

            f.Service.IsBusy.ShouldBeFalse();
            f.Service.Graph.ShouldBeSameAs(graph);
            f.Service.IsModified.ShouldBeTrue();
            f.AllCommands.Count(command => command.CanExecute(null)).ShouldBe(6);
        });

    [ Fact ]
    public Task ASaveThatThrowsChangesNothing()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.FileModifiedAsync();
            GraphLocation? location = f.Service.Location;

            f.SaveGate = new TaskCompletionSource<ErrorOr<Success>>();

            Task saving = f.Service.SaveCommand.ExecuteAsync(null);

            f.Service.IsBusy.ShouldBeTrue();

            f.SaveGate.SetException(new InvalidOperationException("The store broke."));

            await Should.ThrowAsync<InvalidOperationException>(() => saving);

            f.Service.IsBusy.ShouldBeFalse();
            f.Service.IsModified.ShouldBeTrue();
            f.Service.Location.ShouldBe(location);
        });

    [ Fact ]
    public Task ASlowLayoutDoesNotBlockTheMenu()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            Task loading = f.Service.LoadDemoCommand.ExecuteAsync(null);

            f.Harness.Runs.ShouldHaveSingleItem().Completion.Task.IsCompleted.ShouldBeFalse();
            loading.IsCompleted.ShouldBeFalse();
            f.Service.IsBusy.ShouldBeFalse();
            f.Service.IsOpen.ShouldBeTrue();
            f.Service.NewCommand.CanExecute(null).ShouldBeTrue();

            await f.RunAsync(f.Service.NewCommand);

            f.Service.Graph.Tags.ShouldBeEmpty();

            await f.FinishAsync(loading);
        });

    [ Fact ]
    public Task ConfirmLeaveHoldsTheGateWhileItAsks()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.UntitledModifiedAsync();

            f.AskGate = new TaskCompletionSource<DiscardChoice>();

            Task<bool> first = f.Service.ConfirmLeaveAsync();

            f.Service.IsBusy.ShouldBeTrue();

            Task<bool> second = f.Service.ConfirmLeaveAsync();

            second.IsCompleted.ShouldBeTrue();
            (await second).ShouldBeFalse();
            f.Asked.Count.ShouldBe(1);
            f.AllCommands.ShouldAllBe(command => !command.CanExecute(null));

            f.AskGate.SetResult(DiscardChoice.Discard);

            (await first).ShouldBeTrue();
            f.Service.IsBusy.ShouldBeFalse();
            f.Asked.Count.ShouldBe(1);
        });

    [ Theory ]
    [ InlineData(true) ]
    [ InlineData(false) ]
    public Task ConfirmLeaveAnswersForTheSaveItChose(bool succeeds)
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.FileModifiedAsync();

            f.Answer = DiscardChoice.Save;

            if (!succeeds)
            {
                f.SaveResult = GraphFileErrors.WriteFailed("The disk is full.");
            }

            (await f.Service.ConfirmLeaveAsync()).ShouldBe(succeeds);

            f.Saves.ShouldHaveSingleItem();
            f.Service.IsModified.ShouldBe(!succeeds);
            f.Service.IsBusy.ShouldBeFalse();
        });

    [ Fact ]
    public Task TheCommandsAreToldWhenAnEditOpensAGraph()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            Dictionary<string, int> raised = [];

            foreach (string name in new[] { "Save", "SaveAs", "Close" })
            {
                raised[ name ] = 0;

                string captured = name;

                f.Command(name).CanExecuteChanged += (_, _) => raised[ captured ]++;
            }

            await f.ShowAsync(TagGraph.From([ Alpha ], []));

            raised.ShouldAllBe(entry => entry.Value > 0);
            f.Command("Save").CanExecute(null).ShouldBeTrue();
            f.Command("Close").CanExecute(null).ShouldBeTrue();
        });

    [ Fact ]
    public Task NothingElseStartsDuringAnEdit()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.FileModifiedAsync();

            TaskCompletionSource<TagGraph?> editor = new();
            TagGraph before = f.Service.Graph;
            TagGraph? given = null;
            int secondCalls = 0;

            Task editing = f.Service.EditAsync(graph =>
            {
                given = graph;

                return editor.Task;
            });

            given.ShouldBeSameAs(before);
            editing.IsCompleted.ShouldBeFalse();
            f.Service.IsBusy.ShouldBeTrue();
            f.AllCommands.ShouldAllBe(command => !command.CanExecute(null));

            Task<bool> leaving = f.Service.ConfirmLeaveAsync();

            leaving.IsCompleted.ShouldBeTrue();
            (await leaving).ShouldBeFalse();
            f.Asked.ShouldBeEmpty();

            Task second = f.Service.EditAsync(_ =>
            {
                secondCalls++;

                return Task.FromResult<TagGraph?>(null);
            });

            second.IsCompleted.ShouldBeTrue();
            secondCalls.ShouldBe(0);

            TagGraph after = TagGraph.From([ Alpha ], []);

            editor.SetResult(after);

            await f.FinishAsync(editing);

            f.Service.Graph.ShouldBeSameAs(after);
            f.Service.IsModified.ShouldBeTrue();
            f.Service.IsBusy.ShouldBeFalse();
            f.AllCommands.ShouldAllBe(command => command.CanExecute(null));
        });

    [ Theory ]
    [ InlineData("openPicker") ]
    [ InlineData("load") ]
    [ InlineData("demo") ]
    [ InlineData("save") ]
    [ InlineData("prompt") ]
    public Task AnEditDoesNotStartDuringACommand(string during)
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await (during is "save" or "prompt" ? DocumentFixture.FileModifiedAsync() : DocumentFixture.CreateAsync());

            Task running;
            Action release;

            switch (during)
            {
                case "openPicker":
                    f.OpenGate = new TaskCompletionSource<GraphLocation?>();
                    running = f.Service.OpenCommand.ExecuteAsync(null);
                    release = () => f.OpenGate.SetResult(null);
                    break;
                case "load":
                    f.LoadGate = new TaskCompletionSource<ErrorOr<OpenedGraph>>();
                    running = f.Service.OpenCommand.ExecuteAsync(null);
                    release = () => f.LoadGate.SetResult(f.OpenResult);
                    break;
                case "demo":
                    f.DemoGate = new TaskCompletionSource<ErrorOr<GraphDocument>>();
                    running = f.Service.LoadDemoCommand.ExecuteAsync(null);
                    release = () => f.DemoGate.SetResult(f.DemoResult);
                    break;
                case "save":
                    f.SaveGate = new TaskCompletionSource<ErrorOr<Success>>();
                    running = f.Service.SaveCommand.ExecuteAsync(null);
                    release = () => f.SaveGate.SetResult(Result.Success);
                    break;
                default:
                    f.AskGate = new TaskCompletionSource<DiscardChoice>();
                    running = f.Service.NewCommand.ExecuteAsync(null);
                    release = () => f.AskGate.SetResult(DiscardChoice.Cancel);
                    break;
            }

            running.IsCompleted.ShouldBeFalse();

            int calls = 0;

            Task editing = f.Service.EditAsync(_ =>
            {
                calls++;

                return Task.FromResult<TagGraph?>(null);
            });

            editing.IsCompleted.ShouldBeTrue();
            calls.ShouldBe(0);

            release();

            await f.FinishAsync(running);
        });

    [ Theory ]
    [ InlineData(false) ]
    [ InlineData(true) ]
    public Task AnEditThatGivesNothingChangesNothing(bool sameInstance)
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            Task Edit() => f.Service.EditAsync(graph => Task.FromResult<TagGraph?>(sameInstance ? graph : null));

            await f.FinishAsync(Edit());

            f.Service.IsOpen.ShouldBeFalse();
            f.Service.IsModified.ShouldBeFalse();
            f.Service.Graph.ShouldBeSameAs(TagGraph.Empty);
            f.View.Scene.ShouldBeNull();

            await f.RunAsync(f.Service.OpenCommand);

            TagGraph before = f.Service.Graph;
            GraphScene? scene = f.View.Scene;
            int layouts = f.Harness.Runs.Count;

            await f.FinishAsync(Edit());

            f.Service.IsOpen.ShouldBeTrue();
            f.Service.IsModified.ShouldBeFalse();
            f.Service.Graph.ShouldBeSameAs(before);
            f.View.Scene.ShouldBeSameAs(scene);
            f.Harness.Runs.Count.ShouldBe(layouts);
        });

    [ Fact ]
    public Task AnEditThatThrowsEndsTheGate()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.FileModifiedAsync();

            TagGraph graph = f.Service.Graph;
            bool wasModified = f.Service.IsModified;
            GraphLocation? location = f.Service.Location;
            TaskCompletionSource<TagGraph?> editor = new();

            Task editing = f.Service.EditAsync(_ => editor.Task);

            f.Service.IsBusy.ShouldBeTrue();

            editor.SetException(new InvalidOperationException("The editor broke."));

            await Should.ThrowAsync<InvalidOperationException>(() => editing);

            f.Service.IsBusy.ShouldBeFalse();
            f.Service.IsModified.ShouldBe(wasModified);
            f.Service.Location.ShouldBe(location);
            f.Service.Graph.ShouldBeSameAs(graph);
            f.AllCommands.ShouldAllBe(command => command.CanExecute(null));
        });

    [ Fact ]
    public Task ASlowLayoutDoesNotBlockTheNextEdit()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            TagGraph first = TagGraph.From([ Alpha ], []);
            TagGraph second = TagGraph.From([ Alpha, DocumentFixture.Beta ], []);

            Task slow = f.Service.EditAsync(_ => Task.FromResult<TagGraph?>(first));

            f.Harness.Runs.ShouldHaveSingleItem().Completion.Task.IsCompleted.ShouldBeFalse();
            slow.IsCompleted.ShouldBeFalse();
            f.Service.IsBusy.ShouldBeFalse();

            TagGraph? given = null;

            Task next = f.Service.EditAsync(graph =>
            {
                given = graph;

                return Task.FromResult<TagGraph?>(second);
            });

            given.ShouldBeSameAs(first);
            f.Service.Graph.ShouldBeSameAs(second);

            await f.FinishAsync(next);
            await f.FinishAsync(slow);
        });
}
