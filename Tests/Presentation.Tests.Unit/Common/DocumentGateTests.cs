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

            await f.FinishAsync(f.Service.EditAsync(TagGraph.From([ Alpha ], [])));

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
}
