using CommunityToolkit.Mvvm.Input;

using Erdmier.TagStudioTagEditor.Application.Features.Documents.SaveGraph;

namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Common;

public sealed class DocumentSavingTests
{
    private static readonly Tag Alpha = DocumentFixture.Alpha;
    private static readonly Tag Beta = DocumentFixture.Beta;
    private static readonly Tag Gamma = new() { Id = 1002, Name = "Gamma" };

    private static readonly GraphLocation Somewhere = DocumentFixture.Somewhere;
    private static readonly GraphLocation Elsewhere = DocumentFixture.Elsewhere;

    [ Fact ]
    public Task SaveWritesToTheOpenFile()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            PreservedStub preserved = new();

            f.OpenResult = new OpenedGraph(new GraphDocument(TagGraph.From([ Alpha ], []), LayoutKind.Hierarchical, preserved), []);

            await f.RunAsync(f.Service.OpenCommand);
            await f.FinishAsync(f.Service.EditAsync(TagGraph.From([ Alpha, Beta ], [])));

            f.Shown.Clear();

            await f.RunAsync(f.Service.SaveCommand);

            f.SavePickedFor.ShouldBeEmpty();

            SaveGraphCommand sent = f.Saves.ShouldHaveSingleItem();

            sent.Location.ShouldBe(Somewhere);
            sent.Document.Graph.ShouldBeSameAs(f.Service.Graph);
            sent.Document.Layout.ShouldBe(LayoutKind.Hierarchical);
            sent.Document.Preserved.ShouldBeSameAs(preserved);
            f.Service.IsModified.ShouldBeFalse();
            f.Shown.ShouldBe([ (ToastKind.Success, "Saved \"one.json\"") ]);
        });

    [ Fact ]
    public Task SaveWithoutAFileAsksWhere()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.UntitledModifiedAsync();

            await f.RunAsync(f.Service.SaveCommand);

            f.SavePickedFor.ShouldBe([ null ]);
            f.Saves.ShouldHaveSingleItem().Location.ShouldBe(Elsewhere);
            f.Service.Location.ShouldBe(Elsewhere);
            f.Service.FileName.ShouldBe("two.json");
            f.Service.IsModified.ShouldBeFalse();
            f.Shown.ShouldBe([ (ToastKind.Success, "Saved \"two.json\"") ]);
        });

    [ Fact ]
    public Task SaveAsAlwaysAsks()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.FileModifiedAsync();

            await f.RunAsync(f.Service.SaveAsCommand);

            f.SavePickedFor.ShouldBe([ "one.json" ]);
            f.Saves.ShouldHaveSingleItem().Location.ShouldBe(Elsewhere);
            f.Service.Location.ShouldBe(Elsewhere);
            f.Service.IsModified.ShouldBeFalse();
        });

    [ Fact ]
    public Task AFailedSaveStaysModified()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.FileModifiedAsync();

            f.SaveResult = GraphFileErrors.WriteFailed("The disk is full.");

            await f.RunAsync(f.Service.SaveAsCommand);

            f.Service.Location.ShouldBe(Somewhere);
            f.Service.IsModified.ShouldBeTrue();
            f.Shown.ShouldBe([ (ToastKind.Error, "Couldn't save: The disk is full.") ]);
        });

    [ Fact ]
    public Task AFailedFirstSaveLeavesTheGraphUntitled()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.UntitledModifiedAsync();

            f.SaveResult = GraphFileErrors.WriteFailed("The disk is full.");

            await f.RunAsync(f.Service.SaveCommand);

            f.Service.Location.ShouldBeNull();
            f.Service.IsModified.ShouldBeTrue();
        });

    [ Fact ]
    public Task AnEditDuringASaveStaysUnsaved()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.UntitledModifiedAsync();

            f.SaveGate = new TaskCompletionSource<ErrorOr<Success>>();

            Task saving = f.Service.SaveCommand.ExecuteAsync(null);

            f.Saves.Count.ShouldBe(1);
            saving.IsCompleted.ShouldBeFalse();

            _ = f.Service.EditAsync(TagGraph.From([ Alpha, Beta, Gamma ], []));

            f.SaveGate.SetResult(Result.Success);

            await f.FinishAsync(saving);

            f.Service.Location.ShouldBe(Elsewhere);
            f.Service.IsModified.ShouldBeTrue();
            f.Service.Graph.Tags.Count.ShouldBe(3);
        });

    [ Fact ]
    public Task SavingAsChangesTheFileName()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.FileModifiedAsync();

            List<string?> changed = [];

            f.Service.PropertyChanged += (_, change) => changed.Add(change.PropertyName);

            await f.RunAsync(f.Service.SaveAsCommand);

            changed.ShouldContain(nameof(DocumentService.FileName));
            f.Service.FileName.ShouldBe("two.json");
        });

    [ Fact ]
    public Task SaveAsSendsThePreservedData()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            PreservedStub preserved = new();

            f.OpenResult = new OpenedGraph(new GraphDocument(TagGraph.From([ Alpha ], []), null, preserved), []);

            await f.RunAsync(f.Service.OpenCommand);
            await f.RunAsync(f.Service.SaveAsCommand);

            f.Saves.ShouldHaveSingleItem().Document.Preserved.ShouldBeSameAs(preserved);
        });

    [ Fact ]
    public Task CloseForgetsThePreservedData()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            f.OpenResult = new OpenedGraph(new GraphDocument(TagGraph.From([ Alpha ], []), null, new PreservedStub()), []);

            await f.RunAsync(f.Service.OpenCommand);
            await f.RunAsync(f.Service.CloseCommand);
            await f.FinishAsync(f.Service.EditAsync(TagGraph.From([ Alpha, Beta ], [])));
            await f.RunAsync(f.Service.SaveCommand);

            f.Saves.ShouldHaveSingleItem().Document.Preserved.ShouldBeNull();
        });

    [ Fact ]
    public Task ALayoutThatThrowsSurfacesFromTheCommand()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            Task loading = f.Service.LoadDemoCommand.ExecuteAsync(null);

            f.Harness.Runs.ShouldHaveSingleItem().Completion.SetException(new InvalidOperationException("boom"));

            await Should.ThrowAsync<InvalidOperationException>(() => loading);

            f.Service.IsBusy.ShouldBeFalse();
        });
}
