using Erdmier.TagStudioTagEditor.Application.Features.Documents.OpenGraph;

namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Common;

public sealed class DocumentServiceTests
{
    private static readonly Tag Alpha = DocumentFixture.Alpha;
    private static readonly Tag Beta = DocumentFixture.Beta;

    private static readonly GraphLocation Somewhere = DocumentFixture.Somewhere;
    private static readonly GraphLocation Elsewhere = DocumentFixture.Elsewhere;

    public static TheoryData<string> Replacing => [ "New", "Open", "Close", "LoadDemo" ];

    public static TheoryData<string, DiscardChoice, bool> Prompted
    {
        get
        {
            TheoryData<string, DiscardChoice, bool> data = [];

            foreach (string command in new[] { "New", "Open", "Close", "LoadDemo" })
            {
                data.Add(command, DiscardChoice.Discard, true);
                data.Add(command, DiscardChoice.Cancel, true);
                data.Add(command, DiscardChoice.Save, true);
                data.Add(command, DiscardChoice.Save, false);
            }

            return data;
        }
    }

    [ Fact ]
    public Task NewOpensAnEmptyUntitledGraph()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            await f.RunAsync(f.Service.NewCommand);

            f.Service.IsOpen.ShouldBeTrue();
            f.Service.IsModified.ShouldBeFalse();
            f.Service.Location.ShouldBeNull();
            f.Service.FileName.ShouldBeNull();
            f.Service.Graph.Tags.ShouldBeEmpty();
            f.View.Scene.ShouldNotBeNull().Graph.ShouldBeSameAs(f.Service.Graph);
            f.Shown.ShouldBe([ (ToastKind.Success, "New empty graph") ]);
        });

    [ Fact ]
    public Task LoadDemoOpensItUntitled()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            await f.RunAsync(f.Service.LoadDemoCommand);

            f.Service.IsOpen.ShouldBeTrue();
            f.Service.IsModified.ShouldBeFalse();
            f.Service.Location.ShouldBeNull();
            f.Service.Graph.Tags.ShouldBe([ Alpha ]);
            f.View.Scene.ShouldNotBeNull().Graph.ShouldBeSameAs(f.Service.Graph);
            f.Shown.ShouldBe([ (ToastKind.Success, "Loaded the demo graph") ]);
        });

    [ Fact ]
    public Task LoadingTheDemoThatFailsSaysSoAndLogsIt()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            f.DemoResult = Error.Failure("Demo.Missing", "Gone.");

            await f.RunAsync(f.Service.LoadDemoCommand);

            f.Service.IsOpen.ShouldBeFalse();
            f.Shown.ShouldBe([ (ToastKind.Error, "Couldn't load the demo graph.") ]);
            f.Logger.Entries.ShouldContain(entry => entry.Level == LogLevel.Error && entry.Message.Contains("Demo.Missing"));
        });

    [ Fact ]
    public Task OpeningAFileNamesIt()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            await f.RunAsync(f.Service.OpenCommand);

            f.Opened.ShouldBe([ new OpenGraphCommand(Somewhere) ]);
            f.Service.IsOpen.ShouldBeTrue();
            f.Service.IsModified.ShouldBeFalse();
            f.Service.Location.ShouldBe(Somewhere);
            f.Service.FileName.ShouldBe("one.json");
            f.View.Kind.ShouldBe(LayoutKind.Circular);
            f.View.Scene.ShouldNotBeNull().Graph.ShouldBeSameAs(f.Service.Graph);
            f.Shown.ShouldBe([ (ToastKind.Success, "Opened \"one.json\" (2 tags)") ]);
        });

    [ Fact ]
    public Task RepairsAreWarnedAboutAfterOpening()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            f.OpenResult = new OpenedGraph(new GraphDocument(TagGraph.From([ Alpha ], []), null), [ new GraphRepair(GraphRepairKind.SelfLink) ]);

            await f.RunAsync(f.Service.OpenCommand);

            f.Shown.ShouldBe([ (ToastKind.Success, "Opened \"one.json\" (1 tags)"), (ToastKind.Warning, "Fixed while opening: skipped a tag set as its own parent") ]);
        });

    [ Fact ]
    public Task CloseGoesBackToTheStart()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            await f.RunAsync(f.Service.OpenCommand);

            f.Shown.Clear();

            await f.RunAsync(f.Service.CloseCommand);

            f.Service.IsOpen.ShouldBeFalse();
            f.Service.IsModified.ShouldBeFalse();
            f.Service.Location.ShouldBeNull();
            f.Service.FileName.ShouldBeNull();
            f.Service.Graph.ShouldBeSameAs(TagGraph.Empty);
            f.View.Scene.ShouldBeNull();
            f.Shown.ShouldBe([ (ToastKind.Success, "Closed") ]);
        });

    [ Fact ]
    public Task EditingMarksTheGraphModified()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            await f.RunAsync(f.Service.LoadDemoCommand);

            TagGraph edited = TagGraph.From([ Alpha, Beta ], []);

            await f.ShowAsync(edited);

            f.Service.IsModified.ShouldBeTrue();
            f.Service.Graph.ShouldBeSameAs(edited);
            f.View.Scene.ShouldNotBeNull().Graph.ShouldBeSameAs(edited);
        });

    [ Fact ]
    public Task EditingWithNothingOpenStartsAnUntitledGraph()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();
            TagGraph edited = TagGraph.From([ Alpha ], []);

            await f.ShowAsync(edited);

            f.Service.IsOpen.ShouldBeTrue();
            f.Service.IsModified.ShouldBeTrue();
            f.Service.Location.ShouldBeNull();
            f.Service.Graph.ShouldBeSameAs(edited);
            f.View.Scene.ShouldNotBeNull().Graph.ShouldBeSameAs(edited);
        });

    [ Fact ]
    public Task OpeningTheOpenFileAgainUnmodifiedShowsTheNewCopy()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            await f.RunAsync(f.Service.OpenCommand);

            TagGraph fresh = TagGraph.From([ Alpha, Beta ], []);

            f.OpenResult = new OpenedGraph(new GraphDocument(fresh, LayoutKind.Circular), []);

            await f.RunAsync(f.Service.OpenCommand);

            f.Service.Graph.ShouldBeSameAs(fresh);
            f.Service.Location.ShouldBe(Somewhere);
        });

    [ Fact ]
    public Task SwitchingLayoutIsNotAChange()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            await f.RunAsync(f.Service.LoadDemoCommand);
            await f.FinishAsync(f.View.SwitchToAsync(LayoutKind.Hierarchical));

            f.Service.IsModified.ShouldBeFalse();
        });

    [ Theory ]
    [ MemberData(nameof(Prompted)) ]
    public Task UnsavedChangesAreAskedAbout(string command, DiscardChoice answer, bool saves)
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.FileModifiedAsync();

            f.Answer = answer;
            f.OpenPick = Elsewhere;

            if (!saves)
            {
                f.SaveResult = Error.Failure("GraphFile.WriteFailed", "No.");
            }

            TagGraph before = f.Service.Graph;

            await f.RunAsync(f.Command(command));

            f.Asked.ShouldBe([ true ]);
            f.Saves.Count.ShouldBe(answer == DiscardChoice.Save ? 1 : 0);

            if (answer == DiscardChoice.Save && !saves)
            {
                f.Shown.ShouldBe([ (ToastKind.Error, "Couldn't save: No.") ]);
            }

            bool wentOn = answer == DiscardChoice.Discard || (answer == DiscardChoice.Save && saves);

            if (wentOn)
            {
                f.Service.Graph.ShouldNotBeSameAs(before);
            }
            else
            {
                f.Service.Graph.ShouldBeSameAs(before);
                f.Service.IsModified.ShouldBeTrue();
                f.Service.Location.ShouldBe(Somewhere);
            }
        });

    [ Theory ]
    [ MemberData(nameof(Replacing)) ]
    public Task NothingIsAskedWhenNothingIsUnsaved(string command)
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.CreateAsync();

            await f.RunAsync(f.Service.OpenCommand);
            await f.RunAsync(f.Command(command));

            f.Asked.ShouldBeEmpty();
        });

    [ Fact ]
    public Task SaveIsOfferedOnlyWithTags()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.UntitledModifiedAsync();

            await f.ShowAsync(TagGraph.Empty);

            f.Answer = DiscardChoice.Cancel;

            await f.RunAsync(f.Service.NewCommand);

            f.Asked.ShouldBe([ false ]);
        });

    [ Fact ]
    public Task LeavingIsAskedAboutOnlyWhenThereAreChanges()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.UntitledModifiedAsync();

            f.Answer = DiscardChoice.Cancel;

            (await f.Service.ConfirmLeaveAsync()).ShouldBeFalse();

            f.Answer = DiscardChoice.Discard;

            (await f.Service.ConfirmLeaveAsync()).ShouldBeTrue();
            f.Service.IsModified.ShouldBeTrue();
            f.Service.IsBusy.ShouldBeFalse();

            await f.RunAsync(f.Service.LoadDemoCommand);

            f.Asked.Clear();

            (await f.Service.ConfirmLeaveAsync()).ShouldBeTrue();
            f.Asked.ShouldBeEmpty();
        });

    [ Theory ]
    [ InlineData("prompt") ]
    [ InlineData("openPicker") ]
    [ InlineData("savePicker") ]
    public Task CancellingChangesNothing(string where)
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await (where == "savePicker" ? DocumentFixture.UntitledModifiedAsync() : DocumentFixture.FileModifiedAsync());

            f.View.SelectedTagId = Alpha.Id;

            switch (where)
            {
                case "prompt":
                    f.Answer = DiscardChoice.Cancel;
                    break;
                case "openPicker":
                    f.OpenPick = null;
                    break;
                default:
                    f.Answer = DiscardChoice.Save;
                    f.SavePick = null;
                    break;
            }

            TagGraph graph = f.Service.Graph;
            GraphLocation? location = f.Service.Location;
            GraphScene? scene = f.View.Scene;

            await f.RunAsync(where == "savePicker" ? f.Service.NewCommand : f.Service.OpenCommand);

            f.Service.Graph.ShouldBeSameAs(graph);
            f.Service.Location.ShouldBe(location);
            f.Service.IsModified.ShouldBeTrue();
            f.Service.IsOpen.ShouldBeTrue();
            f.View.Scene.ShouldBeSameAs(scene);
            f.View.SelectedTagId.ShouldBe(Alpha.Id);
            f.Shown.ShouldBeEmpty();
            f.Saves.ShouldBeEmpty();
            f.Opened.ShouldBeEmpty();
        });

    [ Fact ]
    public Task ARefusedFileLeavesTheGraphAlone()
        => HeadlessSession.RunAsync(async () =>
        {
            DocumentFixture f = await DocumentFixture.FileModifiedAsync();

            f.View.SelectedTagId = Alpha.Id;
            f.OpenResult = GraphFileErrors.NotJson;

            TagGraph graph = f.Service.Graph;
            GraphScene? scene = f.View.Scene;

            await f.RunAsync(f.Service.OpenCommand);

            f.Service.Graph.ShouldBeSameAs(graph);
            f.Service.IsModified.ShouldBeTrue();
            f.Service.Location.ShouldBe(Somewhere);
            f.View.Scene.ShouldBeSameAs(scene);
            f.View.SelectedTagId.ShouldBe(Alpha.Id);
            f.Shown.ShouldBe([ (ToastKind.Error, "Couldn't open \"one.json\": This file isn't valid JSON.") ]);
        });
}
