using CommunityToolkit.Mvvm.Input;

using Erdmier.TagStudioTagEditor.Application.Features.Editing.CreateTag;

namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Common;

public sealed class TagCommandsTests
{
    private static readonly Tag Parent = new() { Id = 1000, Name = "Parent", Shorthand = "P" };

    private static readonly Tag Child = new() { Id = 1001, Name = "Child", DisambiguationId = 1000 };

    private static readonly Tag BuiltIn = new() { Id = 1, Name = "Favorite" };

    private static async Task<DocumentFixture> OpenAsync()
    {
        DocumentFixture f = await DocumentFixture.CreateAsync();

        f.OpenResult = new OpenedGraph(new GraphDocument(TagGraph.From([ BuiltIn, Parent, Child ], [ new TagLink(1001, 1000) ]), LayoutKind.Circular), []);

        await f.RunAsync(f.Service.OpenCommand);

        f.Shown.Clear();

        return f;
    }

    private static void Saves(DocumentFixture f, string name)
        => f.Dialogs.EditTagAsync(Arg.Any<TagGraph>(), Arg.Any<int?>(), Arg.Any<int?>()).Returns(Task.FromResult<TagDraft?>(new TagDraft { Name = name }));

    private static IEnumerable<IAsyncRelayCommand> Commands(TagCommands tags) => [ tags.NewTagCommand, tags.EditTagCommand, tags.AddChildTagCommand, tags.DeleteTagCommand ];

    private static IAsyncRelayCommand Command(TagCommands tags, string name)
        => name switch
        {
            "create" => tags.NewTagCommand,
            "edit"   => tags.EditTagCommand,
            _        => tags.DeleteTagCommand
        };

    [ Fact ]
    public Task CreatingWithNothingOpenStartsAGraph()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            Saves(f, "Lorry");

            await f.RunAsync(f.Tags.NewTagCommand);

            await f.Dialogs.Received(1).EditTagAsync(TagGraph.Empty, null, null);
            f.Service.IsOpen.ShouldBeTrue();
            f.Service.IsModified.ShouldBeTrue();
            f.Service.Location.ShouldBeNull();
            f.Service.Graph.Tags.ShouldHaveSingleItem().Name.ShouldBe("Lorry");
            f.View.SelectedTagId.ShouldBeNull();
            f.Shown.ShouldBe([ (ToastKind.Success, "Created tag \"Lorry\"") ]);
        });

    [ Fact ]
    public Task CreatingAddsATag()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await OpenAsync();

            f.View.SelectedTagId = 1000;
            Saves(f, "Lorry");

            await f.RunAsync(f.Tags.NewTagCommand);

            await f.Dialogs.Received(1).EditTagAsync(Arg.Any<TagGraph>(), null, null);
            f.Service.Graph.Tags.Count.ShouldBe(4);
            f.Service.IsModified.ShouldBeTrue();
            f.View.SelectedTagId.ShouldBe(1000);
            f.Shown.ShouldBe([ (ToastKind.Success, "Created tag \"Lorry\"") ]);
        });

    [ Fact ]
    public Task AddingAChildLinksIt()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await OpenAsync();
            TagGraph before = f.Service.Graph;

            f.View.SelectedTagId = 1000;
            f.Dialogs.EditTagAsync(Arg.Any<TagGraph>(), null, 1000).Returns(Task.FromResult<TagDraft?>(new TagDraft { Name = "Lorry", ParentIds = [ 1000 ] }));

            await f.RunAsync(f.Tags.AddChildTagCommand);

            await f.Dialogs.Received(1).EditTagAsync(before, null, 1000);

            Tag added = f.Service.Graph.Tags.Single(tag => tag.Name == "Lorry");

            f.Service.Graph.ParentsOf[ added.Id ].ShouldBe([ 1000 ]);
            f.Service.IsModified.ShouldBeTrue();
            f.View.SelectedTagId.ShouldBe(1000);
            f.Shown.ShouldBe([ (ToastKind.Success, "Created tag \"Lorry\"") ]);
        });

    [ Fact ]
    public Task EditingChangesTheTag()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await OpenAsync();

            f.View.SelectedTagId = 1001;
            Saves(f, "Renamed");

            await f.RunAsync(f.Tags.EditTagCommand);

            await f.Dialogs.Received(1).EditTagAsync(Arg.Any<TagGraph>(), 1001, null);
            f.Service.Graph.ById[ 1001 ].Name.ShouldBe("Renamed");
            f.Service.IsModified.ShouldBeTrue();
            f.View.SelectedTagId.ShouldBe(1001);
            f.Shown.ShouldBe([ (ToastKind.Success, "Updated tag \"Renamed\"") ]);
        });

    [ Fact ]
    public Task DeletingRemovesTheTag()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await OpenAsync();

            f.View.SelectedTagId = 1001;
            f.Dialogs.ConfirmDeleteAsync(Arg.Any<string>()).Returns(Task.FromResult(true));

            await f.RunAsync(f.Tags.DeleteTagCommand);

            // Asked by display name; told by name.
            await f.Dialogs.Received(1).ConfirmDeleteAsync("Child (P)");
            f.Service.Graph.ById.ContainsKey(1001).ShouldBeFalse();
            f.Service.IsModified.ShouldBeTrue();
            f.View.SelectedTagId.ShouldBeNull();
            f.Shown.ShouldBe([ (ToastKind.Warning, "Deleted tag \"Child\"") ]);
        });

    [ Theory ]
    [ InlineData("create") ]
    [ InlineData("edit") ]
    [ InlineData("delete") ]
    public Task CancellingChangesNothing(string command)
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await OpenAsync();
            TagGraph before = f.Service.Graph;

            f.View.SelectedTagId = 1001;

            await f.RunAsync(Command(f.Tags, command));

            f.Dialogs.ReceivedCalls().Count(call => call.GetMethodInfo().Name is "EditTagAsync" or "ConfirmDeleteAsync").ShouldBe(1);
            f.Service.Graph.ShouldBeSameAs(before);
            f.Service.IsModified.ShouldBeFalse();
            f.Service.IsBusy.ShouldBeFalse();
            f.View.SelectedTagId.ShouldBe(1001);
            f.Shown.ShouldBeEmpty();
        });

    [ Fact ]
    public Task OnlyOneDialogueOpensAtATime()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await OpenAsync();
            TaskCompletionSource<TagDraft?> editor = new();

            f.View.SelectedTagId = 1001;
            f.Dialogs.EditTagAsync(Arg.Any<TagGraph>(), Arg.Any<int?>(), Arg.Any<int?>()).Returns(editor.Task);

            Commands(f.Tags).ShouldAllBe(command => command.CanExecute(null));

            Task editing = f.Tags.NewTagCommand.ExecuteAsync(null);

            editing.IsCompleted.ShouldBeFalse();
            Commands(f.Tags).ShouldAllBe(command => !command.CanExecute(null));
            f.AllCommands.ShouldAllBe(command => !command.CanExecute(null));

            Task second = f.Tags.EditTagCommand.ExecuteAsync(null);

            second.IsCompleted.ShouldBeTrue();
            f.Dialogs.ReceivedCalls().Count(call => call.GetMethodInfo().Name == "EditTagAsync").ShouldBe(1);

            editor.SetResult(null);

            await f.FinishAsync(editing);

            Commands(f.Tags).ShouldAllBe(command => command.CanExecute(null));
        });

    [ Fact ]
    public Task BuiltInTagsCannotBeDeleted()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await OpenAsync();

            f.View.SelectedTagId = 1;

            f.Tags.DeleteTagCommand.CanExecute(null).ShouldBeFalse();
            f.Tags.EditTagCommand.CanExecute(null).ShouldBeTrue();
            f.Tags.AddChildTagCommand.CanExecute(null).ShouldBeTrue();
        });

    [ Fact ]
    public Task NothingSelectedMeansNothingToEdit()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await OpenAsync();

            f.Tags.NewTagCommand.CanExecute(null).ShouldBeTrue();
            f.Tags.EditTagCommand.CanExecute(null).ShouldBeFalse();
            f.Tags.AddChildTagCommand.CanExecute(null).ShouldBeFalse();
            f.Tags.DeleteTagCommand.CanExecute(null).ShouldBeFalse();

            // A selection the graph does not hold opens nothing.
            f.View.SelectedTagId = 4000;

            await f.RunAsync(f.Tags.EditTagCommand);
            await f.RunAsync(f.Tags.AddChildTagCommand);
            await f.RunAsync(f.Tags.DeleteTagCommand);

            f.Dialogs.ReceivedCalls().ShouldNotContain(call => call.GetMethodInfo().Name == "EditTagAsync" || call.GetMethodInfo().Name == "ConfirmDeleteAsync");
            f.Service.IsModified.ShouldBeFalse();
        });

    [ Fact ]
    public Task TheCommandsFollowTheSelection()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await OpenAsync();
            Dictionary<IAsyncRelayCommand, int> raised = Commands(f.Tags).Skip(1).ToDictionary(command => command, _ => 0);

            foreach (IAsyncRelayCommand command in raised.Keys)
            {
                command.CanExecuteChanged += (_, _) => raised[ command ]++;
            }

            f.View.SelectedTagId = 1001;

            raised.Values.ShouldAllBe(count => count == 1);

            f.View.SelectedTagId = null;

            raised.Values.ShouldAllBe(count => count == 2);
        });

    [ Fact ]
    public Task ASlowLayoutDoesNotDisableEditing()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            Saves(f, "Lorry");

            Task first = f.Tags.NewTagCommand.ExecuteAsync(null);

            first.IsCompleted.ShouldBeFalse();
            f.Tags.NewTagCommand.CanExecute(null).ShouldBeTrue();
            f.Shown.Count.ShouldBe(1);

            await f.RunAsync(f.Tags.NewTagCommand);

            f.Service.Graph.Tags.Count.ShouldBe(2);

            await f.FinishAsync(first);
        });

    [ Fact ]
    public Task AFailedEditIsAToast()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await OpenAsync();
            TagGraph before = f.Service.Graph;

            Saves(f, "Lorry");
            f.Sender.Send(Arg.Any<CreateTagCommand>(), Arg.Any<CancellationToken>()).Returns(new ValueTask<ErrorOr<TagEdit>>(Error.Validation("Tag.NameRequired", "A tag needs a name.")));

            await f.RunAsync(f.Tags.NewTagCommand);

            f.Service.Graph.ShouldBeSameAs(before);
            f.Service.IsModified.ShouldBeFalse();
            f.Shown.ShouldBe([ (ToastKind.Error, "Couldn't change the tag.") ]);
        });

    [ Fact ]
    public Task TheCanvasRequestsRunTheCommands()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await OpenAsync();

            f.View.SelectedTagId = 1001;
            f.View.RequestEdit();

            await f.FinishAsync(f.Tags.EditTagCommand.ExecutionTask.ShouldNotBeNull());

            f.View.RequestDelete();

            await f.FinishAsync(f.Tags.DeleteTagCommand.ExecutionTask.ShouldNotBeNull());

            await f.Dialogs.Received(1).EditTagAsync(Arg.Any<TagGraph>(), 1001, null);
            await f.Dialogs.Received(1).ConfirmDeleteAsync("Child (P)");
        });

    [ Fact ]
    public Task ARequestItsCommandCannotRunDoesNothing()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await OpenAsync();

            f.View.RequestEdit();
            f.View.SelectedTagId = 1;
            f.View.RequestDelete();

            f.Tags.EditTagCommand.ExecutionTask.ShouldBeNull();
            f.Tags.DeleteTagCommand.ExecutionTask.ShouldBeNull();
        });
}
