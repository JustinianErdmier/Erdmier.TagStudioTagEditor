# Milestone 6 — Shell and Documents Implementation Plan

**Date:** 2026-12-09

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task.
> Steps use checkbox (`- [ ]`) syntax for tracking. Tick each box in this file as the step is completed.

**Goal:** Graph files can be opened, saved and closed from a menu, a toolbar and the start screen, with toasts for what happened and a prompt before unsaved changes are lost.

**Architecture:** `DocumentService`, a Presentation singleton, owns the open document and exposes the File commands; the menu bar, the start message and the window's shortcuts all
bind to it. It reaches the user through `IDialogService` and `IToastService`, so it is tested without windows. Each region of the window is a small view and view-model pair, which
`MainWindow` only arranges.

**Tech Stack:** .NET 11, C# 15, Avalonia 12.2 + Fluent 2, CommunityToolkit.Mvvm, Mediator, xUnit v3 + Shouldly + NSubstitute, Avalonia.Headless. No new packages.

**Spec:** [`Docs/Specs/1-tagstudio-tag-editor-master-design.md`](../../Specs/1-tagstudio-tag-editor-master-design.md): §6.2–§6.4, §7.1, §7.2, §7.8, §9.1–§9.7, §10.1 and §11.1. Read
those a task names before starting it. Where it is silent on looks or wording, follow [`TagGraphApp.jsx`](../../UserInterfaceDesign/Prototype/TagGraphApp.jsx), lines 1323–1350
(toasts), 1824–1893 (the prompt), 2540–2640 (files) and 2780–3160 (the shell).

## Global Constraints

- One type per file, named after the type; file-scoped namespaces mirroring folders; nothing at a project root but the `.csproj`; `Common/GlobalUsings.cs` per assembly.
- XML docs on every public member in `Source/` (a missing one fails the build); British English; `[ Attribute ]` spacing; no inside whitespace in `<c>…</c>`; no
  `[ UsedImplicitly ]`. End every file with a newline.
- No new package. Every XAML file declares `x:DataType`. Every public `*ViewModel` has a `*View.axaml` at the parallel path, and vice versa. `MainWindow.axaml` stays ≤ 100 lines.
- `[ObservableProperty]` on `partial` properties; no hand-rolled INPC. Colours come from `Styles/Colours.axaml`, never literals.
- From Task 1 on, every word the user sees is in `Strings.resx`, as *Wording* gives it. Never log a tag's name, a file's name or a toast's text.
- UI tests run through `HeadlessSession`. Never add `Avalonia.Headless.XUnit`, and never dispose the session. Tests with real services use a temporary folder, as
  `MainWindowTests.LoadDemoShowsTheGraph` does.
- Shell commands via PowerShell; no background commands; no filesystem-wide searches. Close the app after running it.
- Commit each task automatically on `feat/milestone-6-shell-and-documents` as `type(emoji): subject` with the *why* in the body, ending with
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Stage only the task's files.

**Commands used below**

- *Presentation tests:* `dotnet test --project Tests/Presentation.Tests.Unit/Presentation.Tests.Unit.csproj`
- *Architecture tests:* `dotnet test --project Tests/Tests.Architecture/Tests.Architecture.csproj`

## What Waits for a Later Milestone

| Part of the sections above                                                                                                                    | Milestone |
|-----------------------------------------------------------------------------------------------------------------------------------------------|-----------|
| **+ New Tag**, in the toolbar and the start message; the sidebar; `Delete` and `Enter`; the delete prompt; toasts for tags                    | 7         |
| The search box, **Include child tags**, the result count and the lens chip; the legend and hint bar                                           | 8         |
| `CrashHandler` and its error dialogue; the app icon; tab order and screen readers, beyond a name for each button that shows only a symbol      | 9         |

Leave no hooks, disabled controls or comments for these. `DocumentService.EditAsync` is the one thing built before its first caller: FR-4 and FR-5 cannot be tested without it.

## Review Focus

1. **An edit made while a save is running** must stay unsaved. Task 4, `AnEditDuringASaveStaysUnsaved`.
2. **Two commands at once** (`Ctrl+O` twice, or Close during a slow open) must not open two pickers or swap documents. Task 4, `OnlyOneCommandRunsAtATime`.
3. **Cancelling** the prompt, the Open picker or the Save picker must change nothing, and never read as "go ahead". Task 4, `CancellingChangesNothing`.
4. **Pressing `Enter` in the discard prompt when Save is disabled** must not discard. Task 3, `EnterDoesNothingWhenSaveIsDisabled`.
5. **Closing the window with the prompt already open**, from the taskbar, must not lose the changes. Task 5, `ClosingAgainWhileAskingStaysOpen`.

## Files

```text
Source/Presentation/
├── Resources/            Strings.resx
├── Styles/               Buttons.axaml
├── Models/               Toast, ToastKind, DialogButton, DialogButtonKind, DiscardChoice
├── Common/               IToastService, IDialogService, DialogService, DocumentService, DocumentText
├── ViewModels/ + Views/  Shell/MenuBar…, Shell/Toolbar…, Graph/CanvasOverlay…, Dialogs/ConfirmDialog…, Toasts/ToastHost…
└── modified              Presentation.csproj, App.axaml, MainWindow.axaml(.cs), MainWindowViewModel, GraphViewModel, Composition/ServiceCollectionExtensions
Tests/
├── Presentation.Tests.Unit/  mirrors the folders above
└── Tests.Architecture/Presentation/LiteralTextTests.cs
```

`DocumentText` is `internal static`; the rest are `public`. All services and view models are singletons, but `ConfirmDialogViewModel`, which each prompt makes anew.

## Wording

The key is the resource's name. `{0}` and `{1}` are filled with `string.Format(CultureInfo.CurrentCulture, …)`. An `_` marks an access key.

| Key                                                                 | Text                                                                                                  |
|---------------------------------------------------------------------|-------------------------------------------------------------------------------------------------------|
| `AppTitle`                                                          | TagStudio — Tag Editor                                                                                |
| `TitleWithFile` / `TitleModified` / `Untitled`                      | `{0} — {1}` / `{0}  •` (two spaces) / Untitled                                                        |
| `MenuFile`, `MenuNew`, `MenuOpen`, `MenuSave`, `MenuSaveAs`         | _File, _New, _Open…, _Save, Save _As…                                                                 |
| `MenuClose`, `MenuLoadDemo`, `MenuExit`                             | _Close, _Load Demo, E_xit                                                                             |
| `Counts`                                                            | {0} tags · {1} relationships                                                                          |
| `NothingOpenHeading` / `NothingOpenLine`                            | No graph open / Create a tag, open a saved tag graph (.json), or load the demo graph to explore.      |
| `EmptyGraphHeading` / `EmptyGraphLine`                              | This graph is empty / Add a tag to start building it, or open a saved tag graph (.json) instead.      |
| `OpenButton` / `LoadDemoButton`                                     | Open… / Load Demo                                                                                     |
| `LayoutLabel`                                                       | Layout:                                                                                               |
| `ForceDirected` / `Hierarchical` / `Circular`                       | Force-Directed / Hierarchical / Circular                                                              |
| `RerunLayoutTip`                                                    | Click again to re-run this layout                                                                     |
| `ZoomPercent` / `ZoomOut` / `ZoomIn`                                | {0}% / Zoom out / Zoom in                                                                             |
| `Fit` / `FitTip`                                                    | Fit / Fit the whole graph in view                                                                     |
| `DiscardHeading`                                                    | Discard unsaved changes?                                                                              |
| `DiscardSave` / `DiscardDiscard` / `Cancel`                         | Save / Discard changes / Cancel                                                                       |
| `GraphFileType`                                                     | Tag graph                                                                                             |
| `ToastNew` / `ToastClosed` / `ToastDemo`                            | New empty graph / Closed / Loaded the demo graph                                                      |
| `ToastOpened` / `ToastSaved`                                        | Opened "{0}" ({1} tags) / Saved "{0}"                                                                 |
| `ToastRepairs`                                                      | Fixed while opening: {0} (the repairs joined with "; ")                                               |
| `OpenFailed` / `ReadFailed` / `SaveFailed` / `DemoFailed`           | Couldn't open "{0}": {1} / Couldn't read "{0}". / Couldn't save: {0} / Couldn't load the demo graph.  |
| `NotJson`, `WrongFormat`, `NewerVersion`, `NoTags`, `DuplicateId`   | SDD §6.3's five messages, word for word                                                               |
| `RepairTagWithoutId`, `RepairTagWithoutName`, `RepairLinkToMissingTag`, `RepairSelfLink`, `RepairDisambiguationCleared` | SDD §6.3's five repair wordings, word for word    |

The counts read "1 tags" for one tag, as the SDD's wording has it.

## Before Task 1 (controller)

- [x] Create `feat/milestone-6-shell-and-documents` from `main`. If there is uncommitted work other than this plan and its `.slnx` entry, ask the owner first.
- [x] Commit this plan if it is not yet committed. Create `Docs/Ledgers/Epic-1-MVP/milestone-6-ledger.md` (rulings, plan defects, outstanding items, incidents), register it in the
  `.slnx` under `/Docs/Ledgers/Epic-1-MVP/`, and commit. Copy the rulings at the end of this plan into it.

---

### Task 1: String resources

**Files:**
- Create: `Source/Presentation/Resources/Strings.resx`, `Tests/Tests.Architecture/Presentation/LiteralTextTests.cs`
- Modify: `Presentation.csproj`, `Common/GlobalUsings.cs`, `Views/Shell/MainWindow.axaml`, `ViewModels/Shell/MainWindowViewModel.cs`, and the tests that use `StartTitle`

**Interfaces:**
- Produces: `Erdmier.TagStudioTagEditor.Presentation.Resources.Strings`, one `public static string` property for each key. XAML reads one with `{x:Static res:Strings.MenuFile}`.

**Rules (SDD §9.7):**
- MSBuild generates the class, so a build anywhere works and nothing generated is committed. Tried while writing this plan: it builds without a warning.

```xml
<EmbeddedResource Update="Resources\Strings.resx">
    <Generator>MSBuild:Compile</Generator>
    <StronglyTypedLanguage>CSharp</StronglyTypedLanguage>
    <StronglyTypedNamespace>Erdmier.TagStudioTagEditor.Presentation.Resources</StronglyTypedNamespace>
    <StronglyTypedClassName>Strings</StronglyTypedClassName>
    <StronglyTypedFileName>$(IntermediateOutputPath)Strings.g.cs</StronglyTypedFileName>
    <PublicClass>true</PublicClass>
</EmbeddedResource>
```

- Add only the keys this task uses (`AppTitle` and today's three menu items). Each later task adds its own. `MainWindowViewModel.StartTitle` goes.
- The architecture test reads every `.axaml` under `Views/` as XML, and fails on text that holds a letter and is not a `{…}` expression, in an element's content or in any of these
  attributes, plain or attached: `Text`, `Content`, `Header`, `Title`, `PlaceholderText`, `Watermark`, `Tip`, `Name` (only as `AutomationProperties.Name`), `HelpText`. Symbols
  such as `−`, `+` and `◆` pass, and `<Design.…>` elements are skipped. Put the check in a method that takes the XML, so it can be tested on samples.

- [x] **Step 1: Write the failing tests**
  - `NoViewHoldsLiteralText`: no offenders, each reported as `file: element.attribute = text`.
  - `LiteralTextIsFound` (theory): `<TextBlock Text="Hi" />`, `<Button>Hi</Button>`, `<Button ToolTip.Tip="Hi" />` and `<Button AutomationProperties.Name="Hi" />` each report one;
    `<Button Content="+" />`, `<TextBlock Text="{Binding Name}" />` and `<TextBlock Name="Hi" />` report none.
- [x] **Step 2: Run them.** Architecture tests. Expected: `NoViewHoldsLiteralText` fails on the menu in `MainWindow.axaml`.
- [x] **Step 3: Add the resources and use them.**
- [x] **Step 4: Run the architecture and Presentation tests.** Expected: all pass.
- [x] **Step 5: Commit.** `feat(✨): keep the words in resources`

---

### Task 2: Toasts

**Files:**
- Create: `Models/Toast.cs`, `Models/ToastKind.cs`, `Common/IToastService.cs`, `ViewModels/Toasts/ToastHostViewModel.cs`, `Views/Toasts/ToastHostView.axaml(.cs)`
- Modify: `Composition/ServiceCollectionExtensions.cs`
- Test: `ViewModels/Toasts/ToastHostViewModelTests.cs`, `Views/Toasts/ToastHostViewTests.cs`

**Interfaces:**
- Produces:

```csharp
public enum ToastKind { Success, Warning, Error }
public sealed class Toast(ToastKind kind, string message);   // Kind, Message; compared by reference, so equal toasts are separate
public interface IToastService { void Show(ToastKind kind, string message); }
public sealed partial class ToastHostViewModel : ViewModelBase, IToastService   // the real constructor takes TimeProvider
{
    public ObservableCollection<Toast> Toasts { get; }   // newest last
    // DismissCommand(Toast)
}
```

**Rules (SDD §7.8, §10.1):**
- A toast goes 3 s after it was shown, whatever happened to the others, or when clicked. Wait with `Task.Delay(…, timeProvider)`, which resumes on the UI thread, as
  `LayoutCoordinator` does.
- The view stacks them at the top right with a 12 px margin and 6 px gaps, at most 280 px wide. The message wraps, and is cut with an ellipsis after six lines: a badly damaged file
  can need hundreds of repairs.
- Outside a toast, the view lets clicks through to the canvas.

- [x] **Step 1: Write the failing tests** (`ManualTimeProvider` is the clock)
  - `AToastLastsThreeSeconds`: shown at 0 s and 1 s; at 2.9 s both are there; at 3 s only the second; at 4 s none.
  - `ClickingAToastDismissesIt`: in the view, a click on the first of two equal toasts leaves the second.
  - `DismissingTwiceIsHarmless`: dismissed, then its 3 s pass; no exception, and the other toast stays.
  - `EachKindHasItsColours` (theory): the border drawn around each kind is its brush in `Colours.axaml`.
  - `TheHostLetsClicksThrough`: with one toast showing, a hit test left of it finds what is behind.
- [x] **Step 2: Run them.** Presentation tests. Expected: FAIL, the types do not exist.
- [x] **Step 3: Implement.** Register `ToastHostViewModel` once, as itself and as `IToastService`.
- [x] **Step 4: Run the Presentation and architecture tests.** Expected: all pass.
- [x] **Step 5: Commit.** `feat(✨): add toasts`

---

### Task 3: The prompt and the file pickers

**Files:**
- Create: `Models/DialogButton.cs`, `Models/DialogButtonKind.cs`, `Models/DiscardChoice.cs`, `Common/IDialogService.cs`, `Common/DialogService.cs`,
  `ViewModels/Dialogs/ConfirmDialogViewModel.cs`, `Views/Dialogs/ConfirmDialogView.axaml(.cs)`, `Styles/Buttons.axaml`
- Modify: `Core/Views/App.axaml`, `Composition/ServiceCollectionExtensions.cs`
- Test: `Common/DialogServiceTests.cs`, `Views/Dialogs/ConfirmDialogViewTests.cs`

**Interfaces:**
- Produces:

```csharp
public enum DialogButtonKind { Plain, Primary, Destructive }
public sealed record DialogButton(string Label, DialogButtonKind Kind, bool IsDefault = false, bool IsCancel = false, bool IsEnabled = true);
public enum DiscardChoice { Cancel, Save, Discard }

public interface IDialogService
{
    Task<DiscardChoice> AskToDiscardAsync(bool canSave);
    Task<GraphLocation?> PickFileToOpenAsync();                        // null when cancelled
    Task<GraphLocation?> PickFileToSaveAsync(string? currentFileName);   // null when cancelled
}

public sealed partial class ConfirmDialogViewModel(string heading, string? detail, IReadOnlyList<DialogButton> buttons) : ViewModelBase
{
    public DialogButton? Chosen { get; }        // null when the dialogue was closed without choosing
    public event EventHandler? CloseRequested;
    // ChooseCommand(DialogButton)
}

public sealed class DialogService(Func<Window> owner, IGraphStore store) : IDialogService;
```

**Rules (SDD §6.2, §9.4, §10.1):**
- The prompt is a modal `Window` made in code: the view model as its content, 340 px wide, as tall as it needs, centred on its owner, not resizable, not in the taskbar, titled
  `AppTitle`, with the sidebar's fill. The heading is 14 px semibold; the detail, hidden when there is none, 12 px. `ConfirmDialogViewModel` is general, because milestones 7 and 9
  use it too.
- The buttons, in order: **Save** (primary, the default, enabled when `canSave`), **Discard changes** (destructive), **Cancel** (plain, `IsCancel`). Closing the window any other
  way is `DiscardChoice.Cancel`.
- Avalonia gives a new window no focus, and `IsDefault` and `IsCancel` handle `Enter` and `Esc` by themselves; tried while writing this plan. Do not focus a button.
- `Buttons.axaml` styles `Button.primary` and `Button.destructive`, also while hovered and pressed, where the Fluent theme would otherwise repaint them.
- Both pickers use the owner's `StorageProvider`, filtered by `store.Describe().FilePattern` under the name `GraphFileType`. Save suggests the current file's name or
  `Describe().DefaultFileName`, adds the extension, and lets Windows ask before overwriting. A file without a local path counts as cancelled.
- Headless tests cannot open a picker, so keep that code thin; Task 7 tries it in the app.

- [x] **Step 1: Write the failing tests** (a `DialogService` over a shown headless window, and `Substitute.For<IGraphStore>()`)
  - `EachAnswerIsReturned` (theory): clicking each button returns its choice, and the prompt closes.
  - `ClosingThePromptCancels`, `EscapeCancels`, `EnterSaves`.
  - `EnterDoesNothingWhenSaveIsDisabled`: with `canSave` false the prompt stays open, and `Esc` then cancels.
  - `NoDestructiveButtonIsTheDefault`.
  - `AButtonKeepsItsColourWhenHovered` (theory: primary, destructive): the pixel inside it is its fill, at rest and hovered.
- [x] **Step 2: Run them.** Presentation tests. Expected: FAIL, the types do not exist.
- [x] **Step 3: Implement.** Register `IDialogService` over the desktop lifetime's main window.
- [x] **Step 4: Run the Presentation and architecture tests.** Expected: all pass.
- [x] **Step 5: Commit.** `feat(✨): ask before discarding changes`

---

### Task 4: The document lifecycle

**Files:**
- Create: `Common/DocumentService.cs`, `Common/DocumentText.cs`
- Modify: `ViewModels/Graph/GraphViewModel.cs`, `Composition/ServiceCollectionExtensions.cs`, `Common/GlobalUsings.cs`
- Test: `Common/DocumentServiceTests.cs`, `Common/DocumentTextTests.cs`, `ViewModels/Graph/GraphViewModelTests.cs`

**Interfaces:**
- Consumes: Tasks 2 and 3; `OpenGraphCommand`, `SaveGraphCommand`, `LoadDemoGraphQuery`; `GraphViewModel.OpenAsync`, `Close`, `EditAsync` and `Kind`.
- Produces:

```csharp
public sealed partial class DocumentService(
    ISender sender, IDialogService dialogs, IToastService toasts, GraphViewModel view, ILogger<DocumentService> logger) : ObservableObject
{
    public bool IsOpen { get; }
    public bool IsModified { get; }
    public bool IsBusy { get; }                    // a command is running, its prompt and picker included
    public GraphLocation? Location { get; }
    public string? FileName { get; }               // the name in Location; null when untitled
    public TagGraph Graph { get; }                 // TagGraph.Empty when nothing is open
    // All raise PropertyChanged. NewCommand, OpenCommand, SaveCommand, SaveAsCommand, CloseCommand, LoadDemoCommand.

    public Task EditAsync(TagGraph graph);         // every edit of the graph comes through here
    public Task<bool> ConfirmLeaveAsync();         // asks if there are unsaved changes; true when they may go
}

internal static class DocumentText
{
    public static string OpenFailed(Error error, string fileName);
    public static string SaveFailed(Error error);
    public static string Repairs(IReadOnlyList<GraphRepair> repairs);
}
```

**Rules (SDD §6.2–§6.4, §7.2, §11.1):**
- **One command at a time.** Each command, and `ConfirmLeaveAsync`, does nothing while `IsBusy` (`ConfirmLeaveAsync` returns false), and sets it until it is done, even if it
  throws. Nothing can run while `IsBusy`; besides, Save and Save As need a graph with tags, and Close needs one open.
- **The layout is not waited for.** `IsBusy` ends when the document has changed, not when its layout is drawn, so a slow layout never blocks the menu. Await the layout after that,
  so that its exceptions still surface; the commands therefore allow concurrent executions, and rely on `IsBusy`.
- **Order.** New, Open, Close and Load Demo ask first when `IsModified`: Cancel stops; Save stops unless it saved; Discard goes on. Open asks, then picks, then loads. Only a file
  that loaded replaces anything, so a refusal leaves the graph, the view and the unsaved mark as they were.
- **Saving** sends `GraphDocument(Graph, view.Kind, preserved)`, where `preserved` is what the open document came with. Save with no `Location` picks one, as Save As always does; a
  cancelled picker is a save that failed, without a toast. A failed save keeps `Location` and the unsaved mark. `IsModified` clears only if `Graph` is still the one that was saved.
- **Editing** marks the graph modified. With nothing open it opens an untitled graph holding the edit.
- **Toasts:** *Wording*'s success toast for each command; a warning after Opened when there were repairs; an error for each failure. `GraphFile.ReadFailed` and any code that SDD
  §6.3 does not list read as `ReadFailed`. The values in `NewerVersion`, `DuplicateId` and `SaveFailed` are in the error's `Metadata`, under `GraphFileErrors`' keys. A demo that
  fails to load is also logged at Error, as `MainWindowViewModel` does now.
- **`GraphViewModel.OpenAsync`** also resets `Viewport` to its default when the graph has no tags: nothing will fit it (§8.7).

- [x] **Step 1: Write the failing tests** (substituted `ISender`, `IDialogService` and `IToastService`; a real `GraphViewModel` over `LayoutHarness`)
  - `NewOpensAnEmptyUntitledGraph`, `LoadDemoOpensItUntitled`, `OpeningAFileNamesIt`, `CloseGoesBackToTheStart`: the state, the canvas's scene and the toast after each.
  - `EditingMarksTheGraphModified`, `EditingWithNothingOpenStartsAnUntitledGraph`, `SwitchingLayoutIsNotAChange`.
  - `UnsavedChangesAreAskedAbout` (theory: New, Open, Close, Load Demo; × Save, Discard, Cancel): goes on after Discard and after a Save that succeeds; not after Cancel or a Save
    that fails. Unmodified: none asks.
  - `SaveIsOfferedOnlyWithTags`: a modified graph with none asks with `canSave` false.
  - `CancellingChangesNothing` (theory: the prompt, the Open picker, the Save picker): state, scene and toasts are as before.
  - `ARefusedFileLeavesTheGraphAlone`: a modified graph stays, with its selection, its unsaved mark and one error toast.
  - `SaveWritesToTheOpenFile` (no picker; the layout and `Preserved` are sent), `SaveWithoutAFileAsksWhere`, `SaveAsAlwaysAsks`, `AFailedSaveStaysModified`.
  - `AnEditDuringASaveStaysUnsaved`: the save finishes after an edit; `Location` is set, `IsModified` is still true.
  - `OnlyOneCommandRunsAtATime`: Open twice while the picker is up picks once; every command's `CanExecute` is false meanwhile, and right again after. `IsBusy` also ends after a
    throw.
  - `ASlowLayoutDoesNotBlockTheMenu`: after Load Demo, with the layout still running, `IsBusy` is false and New works.
  - `DocumentText`: one test for each row of SDD §6.3's two tables and §11.1's three, and an unknown code.
  - `OpeningAnEmptyGraphResetsTheViewport`.
- [x] **Step 2: Run them.** Presentation tests. Expected: FAIL, the types do not exist.
- [x] **Step 3: Implement.**
- [x] **Step 4: Run the Presentation and architecture tests.** Expected: all pass.
- [x] **Step 5: Commit.** `feat(✨): open, save and close graphs`

---

### Task 5: The menu bar, the title and closing

**Files:**
- Create: `ViewModels/Shell/MenuBarViewModel.cs`, `Views/Shell/MenuBarView.axaml(.cs)`
- Modify: `ViewModels/Shell/MainWindowViewModel.cs`, `Views/Shell/MainWindow.axaml(.cs)`, `Composition/ServiceCollectionExtensions.cs`
- Test: `ViewModels/Shell/MenuBarViewModelTests.cs`, `ViewModels/Shell/MainWindowViewModelTests.cs`, `Views/Shell/MainWindowTests.cs`

**Interfaces:**
- Consumes: `DocumentService`, `ToastHostViewModel`, `GraphViewModel`.
- Produces: `MenuBarViewModel(DocumentService documents)` with `Documents` and `Counts`; `MainWindowViewModel(DocumentService documents, GraphViewModel graph, MenuBarViewModel
  menuBar, ToastHostViewModel toasts)` with `Documents`, `Graph`, `MenuBar`, `Toasts` and `Title`. `MainWindowViewModel.LoadDemoCommand` goes; its tests move to `DocumentService`
  or the menu.

**Rules (SDD §7.2, §9.1, §9.5):**
- The menu: New, Open…, Save, Save As…, Close, separator, Load Demo, separator, Exit, showing the shortcuts of §7.2. The items bind to `Documents`' commands; Exit closes the
  window. The bar has its own fill and bottom border, and the counts sit on the right in the muted colour.
- The shortcuts are `Window.KeyBindings`, because a closed menu's items are not there to hear them. `Alt+F4` needs none.
- `Title` follows `IsOpen`, `FileName` and `IsModified` (§9.1). The file's name is the last part of its path, extension included.
- **Closing.** When nothing is modified and the service is not busy, the window closes at once. Otherwise cancel the close; if it is busy, that is all; if not, post to the
  dispatcher a call to `ConfirmLeaveAsync`, and close for good when it returns true. Never ask from inside the `Closing` event.
- The toasts lie over the canvas. Keep `MainWindow`'s `Alt` handling and its tests.

- [x] **Step 1: Write the failing tests**
  - `TheTitleFollowsTheDocument` (theory): nothing open; untitled; `C:\x\my.tags.json` → `TagStudio — Tag Editor — my.tags.json`; the same, modified → with `  •`.
  - `TheCountsFollowTheGraph`: `0 tags · 0 relationships`, then the demo's `28 tags · 28 relationships`, then 0 again after Close.
  - `EachMenuItemRunsItsCommand`, `EachShortcutRunsItsCommand` (theories): in a shown window; `Ctrl+Shift+S` runs Save As and not Save.
  - `ADisabledCommandGreysItsItem`: at the start, Save, Save As and Close.
  - `ClosingWithoutChangesAsksNothing`; `ClosingWithChangesAsks` (theory): the window stays after Cancel, and closes after Discard.
  - `ClosingAgainWhileAskingStaysOpen`: a second `Close()` while the prompt is up asks no second time and does not close; Cancel then leaves the graph modified.
  - `AToastLiesOverTheCanvas`: showing one does not change the canvas's size.
- [x] **Step 2: Run them.** Presentation tests. Expected: FAIL.
- [x] **Step 3: Implement.**
- [x] **Step 4: Run the Presentation and architecture tests.** Expected: all pass.
- [x] **Step 5: Commit.** `feat(✨): add the File menu`

---

### Task 6: The toolbar and the start messages

**Files:**
- Create: `ViewModels/Shell/ToolbarViewModel.cs`, `Views/Shell/ToolbarView.axaml(.cs)`, `ViewModels/Graph/CanvasOverlayViewModel.cs`, `Views/Graph/CanvasOverlayView.axaml(.cs)`
- Modify: `ViewModels/Graph/GraphViewModel.cs`, `Controls/GraphViewport.cs`, `ViewModels/Shell/MainWindowViewModel.cs`, `Views/Shell/MainWindow.axaml`,
  `Composition/ServiceCollectionExtensions.cs`
- Test: `ViewModels/Shell/ToolbarViewModelTests.cs`, `Views/Shell/ToolbarViewTests.cs`, `ViewModels/Graph/CanvasOverlayViewModelTests.cs`, `Views/Graph/CanvasOverlayViewTests.cs`,
  `ViewModels/Graph/GraphViewModelTests.cs`

**Interfaces:**
- Produces:

```csharp
public void ZoomBy(double factor);                                  // on GraphViewModel: about the centre of the canvas
public const double ButtonIn = 1.15; public const double ButtonOut = 0.85;   // on GraphViewport

public sealed partial class ToolbarViewModel : ViewModelBase        // the real constructor takes GraphViewModel
{
    public bool IsForceDirected { get; } public bool IsHierarchical { get; } public bool IsCircular { get; }
    public string ZoomText { get; }                                 // "87%", rounded half away from zero
    // SwitchLayoutCommand(LayoutKind), ZoomInCommand, ZoomOutCommand, FitCommand
}

public sealed partial class CanvasOverlayViewModel : ViewModelBase  // the real constructor takes DocumentService
{
    public DocumentService Documents { get; }
    public bool IsVisible { get; } public string Heading { get; } public string Line { get; }
}
```

**Rules (SDD §7.1, §7.3, §9.3, §10.1):**
- The toolbar, 44 px high, left to right: **Layout:** and its three buttons; a spacer; **−**, the percentage, **+**, **Fit**. The active layout's button has §10.1's colours, also
  while hovered, and the tooltip `RerunLayoutTip`. `−` and `+` have accessible names and tooltips.
- `SwitchLayoutCommand` allows concurrent executions: a click during a slow layout must count. Layout and zoom work with nothing open, as in the prototype.
- The start message shows while nothing is open or the graph has no tags, centred on the canvas, at most 360 px wide, with **Open…** and **Load Demo**. Outside it, clicks reach the
  canvas.

- [ ] **Step 1: Write the failing tests**
  - `ZoomingKeepsTheCentreStill`: canvas 800 × 600; the graph point at (400, 300) stays there after `ZoomBy(0.85)`; without a size, nothing changes.
  - `TheMinusButtonGoesBelowHalf`: from 50% it reaches 43%, and stops at 10%. `TheZoomTextFollowsTheViewport`, the wheel included.
  - `ALayoutButtonSwitches`; `TheActiveButtonRunsItAgain`; `OpeningAFileMovesTheHighlight`; `AClickDuringASlowLayoutCounts`.
  - `TheActiveButtonKeepsItsColourWhenHovered`; `SymbolButtonsHaveNames`.
  - `TheMessageFollowsTheDocument`: nothing open, empty, demo loaded (hidden), closed.
  - `TheMessageLetsClicksThrough`: a hit test beside it finds the canvas.
- [ ] **Step 2: Run them.** Presentation tests. Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run the Presentation and architecture tests.** Expected: all pass.
- [ ] **Step 5: Commit.** `feat(✨): add the toolbar and start screen`

---

### Task 7: The whole thing together

**Files:**
- Create: `Tests/Presentation.Tests.Unit/Views/Shell/AcceptanceTests.cs`
- Modify: `Docs/Specs/1-tagstudio-tag-editor-master-design.md`

- [ ] **Step 1: Write the acceptance tests**, in a shown `MainWindow` over the real services in a temporary folder, with a substituted `IDialogService` and real clicks and keys.
  They should pass at once; a failure is a defect to fix.
  - `As1StartUp`: "No graph open"; its two buttons; Close and Save disabled.
  - `As2LoadDemo`: 28 tags and 28 relationships, fitted.
  - `As7UnsavedChanges`: an edit through `DocumentService`, then `Ctrl+N` asks; after `Ctrl+S`, it does not.
  - `As8SaveAndReopen`: demo, Hierarchical, Save As, Close, Open: the same tags and links, in Hierarchical.
  - `As9ARefusedFile`: `{}` refused with "This isn't a tag graph file…"; the demo is still there.
- [ ] **Step 2: Try the app**, with the demo and files in the scratchpad only: the pickers (their filter, suggested name, extension and overwrite question), every menu item and
  shortcut, opening a damaged file, the layout and zoom buttons, and closing. Compare it with the prototype. If computer use cannot reach the app, drive it with UI Automation
  (`System.Windows.Automation`) and `PrintWindow`, and say what went untried.
- [ ] **Step 3: Amend the SDD:** a *Revision History* row; §3.4's component names; §4.5 (`IDialogService` and `IToastService` as built, `DocumentService`, the singletons); §4.8
  item 5 (`IsBusy`); §6.4 (one command at a time; an edit during a save); §7.1 and §9.3 (what arrives in which milestone); §7.8 (six lines); §9.4; §9.7 (how `Strings` is generated,
  and the check); §11.1; §12.1; Appendix A (the rulings below). Wrap at 180 characters and check with PowerShell.
- [ ] **Step 4: Commit** the tests, then the SDD: `test(✅): cover the document scenarios` and `docs(📝): align the SDD with the shell`.

## After Task 7 (controller)

- [ ] `dotnet clean Erdmier.TagStudioTagEditor.slnx; dotnet build Erdmier.TagStudioTagEditor.slnx`: no warnings or errors. Then `dotnet test --solution
  Erdmier.TagStudioTagEditor.slnx`: all pass.
- [ ] Final whole-branch review and its fix waves, as `CLAUDE.md` sets out; clean up the ledger.
- [ ] Push the branch and open a pull request.

## Rulings in This Plan

Taken without the owner. **The first two are the ones to look at**; the rest cost little to reverse.

| Ruling                                                                                                                  | Why                                                                                                                | Cost if wrong                  |
|-------------------------------------------------------------------------------------------------------------------------|--------------------------------------------------------------------------------------------------------------------|--------------------------------|
| **+ New Tag** waits for milestone 7, in the toolbar and on the start screen, though its message already says "Create a tag". | The editor it opens comes then, and a button that does nothing is worse than none.                            | Two buttons.                   |
| **Nothing can be edited yet**, so the discard prompt is built and tested but cannot be seen by using the app.            | FR-4 belongs here by §13.1, and milestone 7 then only calls `EditAsync`.                                           | None.                          |
| The window will not close while a file is being opened or saved.                                                        | Closing mid-save would lose it. A dead network drive could hold the window until Windows gives up on it.           | One condition.                 |
| Toasts for New, Close, Load Demo, Open and Save use the prototype's wording; cancelling a picker shows none.             | The SDD asks for a toast and does not word it.                                                                     | A few strings.                 |
| A toast is cut after six lines.                                                                                         | A damaged file can list hundreds of repairs, and would cover the window. The log still has the counts.             | One number.                    |
| "1 tags · 0 relationships" stays as the SDD words it.                                                                   | NFR-9 asks for the document's exact wording.                                                                       | One string.                    |
| `DocumentService` holds the File commands itself.                                                                       | The menu, the start screen and the shortcuts share them, so there is one set to enable and disable.                | Moving six methods.            |
