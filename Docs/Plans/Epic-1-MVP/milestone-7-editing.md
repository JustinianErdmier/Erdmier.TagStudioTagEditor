# Milestone 7 — Editing Implementation Plan

**Date:** 2026-12-09

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task.
> Steps use checkbox (`- [ ]`) syntax for tracking. Tick each box in this file as the step is completed.

**Goal:** Tags can be created, edited and deleted, from the toolbar, the start screen, the canvas, its context menu and a sidebar that shows the selected tag's details.

**Architecture:** `TagCommands`, a Presentation singleton, holds the four tag commands that every button, key and menu item binds to; all but New act on the selected tag. Each runs
inside `DocumentService`'s one-command-at-a-time gate, sends an Editing slice, and hands the new graph back. The editor is a modal dialogue behind `IDialogService`, so all of this
is tested without windows.

**Tech Stack:** .NET 11, C# 15, Avalonia 12.2 + Fluent 2, CommunityToolkit.Mvvm, Mediator, xUnit v3 + Shouldly + NSubstitute, Avalonia.Headless. No new packages.

**Spec:** [`Docs/Specs/1-tagstudio-tag-editor-master-design.md`](../../Specs/1-tagstudio-tag-editor-master-design.md): §4.8, §5.1–§5.4, §6.4, §7.1–§7.6, §8.7, §9, §10.1 and §12.4.
Read those a task names before starting it. Where it is silent on looks or wording, follow [`TagGraphApp.jsx`](../../UserInterfaceDesign/Prototype/TagGraphApp.jsx), lines
1353–1822 (the editor), 2128–2143 and 2420–2500 (the canvas), 2658–2730 (editing), 3180–3240 (the menu), 3244–3430 (the sidebar) and 3643–3687 (shared styles).

## Global Constraints

- One type per file, named after the type; file-scoped namespaces mirroring folders; nothing at a project root but the `.csproj`; `Common/GlobalUsings.cs` per assembly.
- XML docs on every public member in `Source/` (a missing one fails the build); British English; `[ Attribute ]` spacing; no inside whitespace in `<c>…</c>`; no
  `[ UsedImplicitly ]`. End every file with a newline.
- No new package. Every XAML file declares `x:DataType`. Every public `*ViewModel` has a `*View.axaml` at the parallel path, and vice versa. `MainWindow.axaml` stays ≤ 100 lines.
- `[ObservableProperty]` on `partial` properties; no hand-rolled INPC. Colours come from `Styles/Colours.axaml`, never literals.
- Every word the user sees is in `Strings.resx`, as *Wording* gives it. Never log a tag's name or aliases.
- UI tests run through `HeadlessSession`; a hit test needs `HeadlessFrames.Settle()` first; a test that awaits a held-open task hangs the run, so use `TaskCompletionSource` and
  assert on `IsCompleted`. Never add `Avalonia.Headless.XUnit`, and never dispose the session.
- Shell commands via PowerShell; no background commands; no filesystem-wide searches. Close the app after running it.
- Commit each task automatically on `feat/milestone-7-editing` as `type(emoji): subject` with the *why* in the body, ending with
  `Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>`. Stage only the task's files.

**Commands used below**

- *Presentation tests:* `dotnet test --project Tests/Presentation.Tests.Unit/Presentation.Tests.Unit.csproj`
- *Architecture tests:* `dotnet test --project Tests/Tests.Architecture/Tests.Architecture.csproj`

## What Waits for a Later Milestone

| Part of the sections above                                                                                                            | Milestone |
|---------------------------------------------------------------------------------------------------------------------------------------|-----------|
| **Add to Search** and the lens items in the context menu; opening a lens from a category chip; `Esc` closing the lens; the legend     | 8         |
| Tab order and screen readers, beyond a name for each button that shows only a symbol                                                  | 9         |

Leave no hooks, disabled items or comments for these. Category chips in the sidebar are plain labels until then.

## Review Focus

1. **An alias that holds a comma** (a graph file can have one) must survive an edit that does not touch the aliases. Task 2, `UntouchedAliasesAreKeptAsTheyWere`.
2. **`Enter` in the parent search box** must not save and close the half-finished tag. Task 2, `EnterInTheParentSearchAddsTheFirstMatch`.
3. **An edit and a File command at once** must not put one graph under another's file name. Task 1, `NothingElseStartsDuringAnEdit`.
4. **Right-clicking a tag that then slides clear of the sidebar** must still open its menu, and right-clicking empty canvas must open none. Task 5, `AMenuOpensOnlyOverATag`.
5. **A tag whose parents loop back to it** (legal, R-2) must open in the editor and the sidebar. Task 2, `ALoopOfParentsOpens`; Task 4, `ALoopOfParentsShows`.

## Files

```text
Source/Presentation/
├── Models/               EditedParent, EditedCategory, TagChip, TagDetails
├── Common/               TagCommands; modified: DocumentService, IDialogService, DialogService
├── Styles/               Icons.axaml
├── ViewModels/ + Views/  Editor/TagEditor…, Sidebar/Sidebar…, Graph/GraphContextMenu…
└── modified              GraphCanvas(Input), GraphView(Model), CanvasOverlay…, Toolbar…, MainWindow(ViewModel), App.axaml, Strings.resx, ServiceCollectionExtensions
Tests/Presentation.Tests.Unit/   mirrors the folders above
```

`TagCommands`, `SidebarViewModel` and `GraphContextMenuViewModel` are singletons. Each editor dialogue makes its own `TagEditorViewModel`.

## Wording

The key is the resource's name. Section labels are drawn in capitals (SDD §10.1), so their text is in capitals.

| Key                                                   | Text                                                                                                                     |
|-------------------------------------------------------|--------------------------------------------------------------------------------------------------------------------------|
| `NewTagButton`                                        | + New Tag                                                                                                                |
| `CreateTag` / `EditTag` / `SaveChanges`               | Create Tag / Edit Tag / Save Changes                                                                                     |
| `AddChildTag` / `AddParentTag` / `DeleteTag`          | Add Child Tag / Add Parent Tag / Delete Tag                                                                              |
| `BuiltInTip`                                          | Built-in tags can't be deleted                                                                                           |
| `DeleteHeading` / `DeleteConfirm`                     | Delete "{0}"? / Delete                                                                                                   |
| `DeleteDetail`                                        | SDD §7.6's, word for word                                                                                                |
| `ToastCreated` / `ToastUpdated` / `ToastDeleted`      | Created tag "{0}" / Updated tag "{0}" / Deleted tag "{0}"                                                                |
| `EditFailed`                                          | Couldn't change the tag.                                                                                                 |
| `LabelName` / `NameHint` / `NameHelp`                 | NAME / Full tag name… / The base name of the tag. Does not have to be unique.                                            |
| `LabelShorthand` / `ShorthandHint` / `ShorthandHelp`  | SHORTHAND / Optional short name… / Abbreviation used when space is limited, for disambiguation labels, and for search.   |
| `LabelAliases` / `AliasesHint` / `AliasesHelp`        | ALIASES / Comma-separated alternate names… / Alternate names that are searchable alongside the tag name and shorthand.   |
| `IsCategory` / `IsHidden`                             | Is Category / Is Hidden                                                                                                  |
| `HiddenHelp`                                          | Hidden: files with this tag are left out of searches unless "Show Hidden Entries" is on. The tag itself stays visible.   |
| `LabelParents` / `ParentHint` / `NoMatches`           | PARENT TAGS / Search to add parent… / No matches                                                                         |
| `Disambiguate` / `DisambiguateTip`                    | Disambiguate / Use this parent tag for disambiguation (only one parent can be used)                                      |
| `DisambiguateHelp`                                    | Only one parent can disambiguate. Click the selected one again to clear it.                                              |
| `RemoveParent`                                        | Remove this parent (accessible name and tooltip of ×)                                                                    |
| `LabelVisibility` / `VisibilityLine`                  | CATEGORY VISIBILITY / Inherited from parent tags                                                                         |
| `VisibilityTip`                                       | Show tag in this category                                                                                                |
| `VisibilityHelp`                                      | Hide a category to stop showing the tag under it while keeping the parent tag. Categories only affect how tags are grouped, not searches. |
| `NoCategories`                                        | No categories. This tag appears in the general (uncategorised) group.                                                    |
| `ThisTag` / `ThisTagUnnamed`                          | {0} (this tag) / This tag                                                                                                |
| `LabelPreview`                                        | DISPLAY NAME PREVIEW                                                                                                     |
| `NameWithShorthand`                                   | {0} ({1})                                                                                                                |
| `BadgeCategory` / `BadgeBuiltIn` / `BadgeDisamb`      | CATEGORY / BUILT-IN / DISAMB                                                                                             |
| `DisambTip` / `BaseName` / `None`                     | Disambiguating parent / Base name: {0} / None                                                                            |
| `LabelShowsUnder` / `LabelHiddenFrom` / `LabelChildren` | SHOWS UNDER / HIDDEN FROM / CHILD TAGS                                                                                 |
| `CategoryChip` / `CategoryChipItself`                 | ◆ {0} / ◆ {0} (itself)                                                                                                   |
| `NoCategoryGroup`                                     | No category (general tag group)                                                                                          |
| `VisibilityNote`                                      | Change category visibility in Edit Tag.                                                                                  |
| `HiddenNote`                                          | Is Hidden: files with this tag are left out of searches unless 'Show Hidden Entries' is on.                              |

## Before Task 1 (controller)

- [x] Create `feat/milestone-7-editing` from `main`. If there is uncommitted work other than this plan and its `.slnx` entry, ask the owner first.
- [x] Commit this plan if it is not yet committed. Create `Docs/Ledgers/Epic-1-MVP/milestone-7-ledger.md` (rulings, plan defects, outstanding items, incidents), register it in the
  `.slnx` under `/Docs/Ledgers/Epic-1-MVP/`, and commit. Copy the rulings at the end of this plan into it.

---

### Task 1: Edits go through the gate

Milestone 6 let an edit arrive at any moment, and guarded the File commands against it. The editor is modal and an edit is quick, so this task runs edits one at a time with the
File commands instead. Those guards then have nothing left to guard against, and go.

**Files:**
- Modify: `Common/DocumentService.cs`
- Test: `Common/DocumentServiceTests.cs`, `DocumentGateTests.cs`, `DocumentSavingTests.cs`, `DocumentFixture.cs`, and the overlay's and main window's view model tests;
  delete `Common/DocumentEditRaceTests.cs`

**Interfaces:**
- Produces, replacing `EditAsync(TagGraph)`:

```csharp
// Runs an edit: hands it Graph (TagGraph.Empty with nothing open) and shows the graph it gives back; null changes nothing. Does nothing while IsBusy.
public Task EditAsync(Func<TagGraph, Task<TagGraph?>> edit);
```

**Rules (SDD §4.8 item 5, §6.4):**
- It runs through `ExclusiveAsync`, so `IsBusy` covers the editor being open, and the layout is awaited after the gate opens.
- A graph that comes back is shown, and marks the document modified, as before. The same instance back counts as `null`.
- `Graph` can no longer change while a File command runs. Remove what guarded against that: `StillAgreedAsync`, `agreed`, `editedSince` and the stale-copy check in `OpenAsync`; the
  second `LeaveAsync()` after a save; and the `ReferenceEquals(Graph, saving)` test. Keep every other behaviour.

- [x] **Step 1: Write the failing tests**, and move the existing ones to the new signature
  - `NothingElseStartsDuringAnEdit`: while `edit` is held open, `IsBusy` is true, every command's `CanExecute` is false, and `ConfirmLeaveAsync` and a second `EditAsync` do
    nothing; all is right again after.
  - `AnEditDoesNotStartDuringACommand` (theory: the Open picker, a load, a save and the discard prompt held open): `edit` is never called.
  - `AnEditThatGivesNothingChangesNothing`: `IsOpen`, `IsModified`, the graph and the scene are as before.
  - `AnEditThatThrowsEndsTheGate`; `ASlowLayoutDoesNotBlockTheNextEdit`.
- [x] **Step 2: Run them.** Presentation tests. Expected: FAIL to compile.
- [x] **Step 3: Implement.** Delete the tests of the removed guards: `DocumentEditRaceTests` and `AnEditDuringASaveStaysUnsaved`.
- [x] **Step 4: Run the Presentation and architecture tests.** Expected: all pass.
- [x] **Step 5: Commit.** `refactor(♻️): run edits one at a time with the File commands`

---

### Task 2: The tag editor

**Files:**
- Create: `Models/EditedParent.cs`, `Models/EditedCategory.cs`, `ViewModels/Editor/TagEditorViewModel.cs`, `Views/Editor/TagEditorView.axaml(.cs)`, `Styles/Icons.axaml`
- Modify: `Core/Views/App.axaml`, `Resources/Strings.resx`
- Test: `ViewModels/Editor/TagEditorViewModelTests.cs`, `Views/Editor/TagEditorViewTests.cs`

**Interfaces:**
- Produces:

```csharp
public sealed record EditedParent(int Id, string Label, bool IsDisambiguating);
public sealed record EditedCategory(int? Id, string Label, bool IsShown);   // Id null: this tag

public sealed partial class TagEditorViewModel : ViewModelBase
{
    public TagEditorViewModel(TagGraph graph, int? tagId, int? parentId);    // tagId null: a new tag, with parentId as its parent if given
    public string Title { get; } public string SaveLabel { get; }
    public string Name, Shorthand, AliasText; public bool IsCategory, IsHidden;   // observable, settable
    public string ParentSearch { get; set; }
    public IReadOnlyList<EditedParent> Parents { get; }
    public IReadOnlyList<EditedParent> ParentMatches { get; }                // at most eight; empty while ParentSearch is blank
    public bool HasNoMatches { get; }
    public IReadOnlyList<EditedCategory> Categories { get; }
    public string? Preview { get; }                                          // null without a disambiguating parent
    public TagDraft? Draft { get; }                                          // null until saved
    public event EventHandler? CloseRequested;
    // AddParentCommand(int), AddFirstMatchCommand, RemoveParentCommand(int), ToggleDisambiguationCommand(int), ToggleCategoryCommand(EditedCategory), SaveCommand, CancelCommand
}
```

**Rules (SDD §5.1–§5.4, §7.6):**
- The fields, rows and preview are §7.6's. A parent's label is its name, or `NameWithShorthand`. A category's is its display name; this tag's row comes first, whatever its name.
- The categories are those among `TagHierarchy.WithAncestors(graph, chosen parents)`, less the tag itself, sorted by name ignoring case, ties by ID.
- Toggling a category adds it to, or removes it from, a copy of the tag's `ExclusionIds`, whose other entries are kept (R-7). An existing tag's own row toggles its own ID there; a
  new tag's sets `ExcludesItself`.
- `Aliases` is the text split on commas, unless the text is as it was when the editor opened; then it is the tag's own list. An alias holding a comma is legal in a file.
- The match is ordinal, ignoring case, on the trimmed search; `AddParentCommand` clears the search. `SaveCommand` needs a name that is not blank.
- The view is 400 px wide and scrolls between a fixed foot of buttons and the top: **Cancel** (plain, `IsCancel`) and the save button (primary, `IsDefault`). The window's title bar
  carries the title, so the view has no heading.
- **Keys and focus.** Name has the focus when the editor opens; Avalonia gives a new window none. `Enter` saves, except in the parent search, where it adds the first match and
  never saves. Every match, remove, radio and eye can be reached by `Tab`.
- The radio is one-way bound to `IsDisambiguating`, and its command does the toggling: Avalonia alone never clears a chosen radio. Tried while writing this plan.
- The eye buttons are toggles with `VisibilityTip` as tooltip and accessible name; a hidden row's label is at 50%. `Icons.axaml` holds the eye and eye-off shapes, from the
  prototype's `EyeIcon`.

- [x] **Step 1: Write the failing tests**
  - `AnExistingTagFillsTheFields`, `ANewTagStartsBlank`, `ANewChildStartsWithItsParent`; `SavingUnchangedKeepsEveryField`: `graph.Update(id, Draft)` gives a tag equal in every
    field, with the same parents, stale exclusions included.
  - `UntouchedAliasesAreKeptAsTheyWere`: an alias `Foo, Bar` survives a rename, and is split once the text is touched. `AliasesAreSplitAndTrimmed`: ` a, ,b ` gives `a`, `b`.
  - `ABlankNameCannotBeSaved`; `CancellingGivesNoDraft`.
  - `ThePickerOffersTheRightTags`: neither the tag nor its parents; by name, shorthand and alias; eight of ten; `HasNoMatches`.
  - `ASecondDisambiguatingParentReplacesTheFirst`, `ClickingTheChosenOneClearsIt`, `RemovingItClearsIt`, `ThePreviewFollows` (shorthand, then name).
  - `TheCategoriesFollowTheParents`: adding and removing a parent, two levels up, sorted; this tag's row with Is Category; `TogglingACategoryExcludesIt`; `ANewTagCanHideItself`.
  - `ALoopOfParentsOpens`: A → B → A.
  - The view, with real keys and clicks: `NameHasTheFocus`; `EnterSaves`; `EnterInTheParentSearchAddsTheFirstMatch` (and with no match, does nothing);
    `ClickingTheRadioTwiceClearsIt`; `SymbolButtonsHaveNames`; `TheButtonsStayInViewWithManyParents` (30 parents in a window 600 px tall).
- [x] **Step 2: Run them.** Presentation tests. Expected: FAIL, the types do not exist.
- [x] **Step 3: Implement.**
- [x] **Step 4: Run the Presentation and architecture tests.** Expected: all pass.
- [x] **Step 5: Commit.** `feat(✨): add the tag editor`

---

### Task 3: Creating, editing and deleting

**Files:**
- Create: `Common/TagCommands.cs`
- Modify: `Common/IDialogService.cs`, `Common/DialogService.cs`, `ViewModels/Shell/ToolbarViewModel.cs`, `ViewModels/Graph/CanvasOverlayViewModel.cs`, their views,
  `Composition/ServiceCollectionExtensions.cs`, `Resources/Strings.resx`
- Test: `Common/TagCommandsTests.cs`, `Common/DialogServiceTests.cs`, and the toolbar's and overlay's tests

**Interfaces:**
- Consumes: Tasks 1 and 2; `CreateTagCommand`, `UpdateTagCommand`, `DeleteTagCommand`; `GraphViewModel.SelectedTagId`.
- Produces:

```csharp
// on IDialogService
Task<TagDraft?> EditTagAsync(TagGraph graph, int? tagId, int? parentId = null);   // null when cancelled
Task<bool> ConfirmDeleteAsync(string displayName);

public sealed partial class TagCommands(DocumentService documents, GraphViewModel view, IDialogService dialogs, ISender sender, IToastService toasts) : ObservableObject
{
    // NewTagCommand, EditTagCommand, AddChildTagCommand, DeleteTagCommand. All but the first act on the selected tag.
}
```

**Rules (SDD §7.1, §7.6, §7.8, §9.3, §9.4, §11.1):**
- Each command is one `DocumentService.EditAsync`, its dialogue included. New runs while not `IsBusy`; Edit and Add Child also need a selected tag, and Delete one that is not built
  in. `CanExecute` follows `IsBusy` and `SelectedTagId`. They allow concurrent executions and rely on `IsBusy`, so a slow layout does not disable them.
- The toasts name the tag by `Name`, as it is in the graph: before the edit for a deletion, after it otherwise. Deleted is a warning; the others are successes. An error from the
  slice, which should not happen, shows `EditFailed`; the handlers log it already.
- A new tag is not selected, and an edited one stays selected.
- The editor window is like the discard prompt's: modal, fixed, centred, not in the taskbar, not minimisable, titled by the view model, as tall as it needs but at most 85% of its
  owner. Share the window-making code.
- The delete prompt has **Cancel** (plain, `IsCancel`) and **Delete** (destructive), in that order, and no default.
- **+ New Tag** is the primary button: last in the toolbar, after a separator, and first in the start message. `ToolbarViewModel` and `CanvasOverlayViewModel` take `TagCommands`
  and expose it as `Tags`.

- [x] **Step 1: Write the failing tests** (`DocumentFixture`, with the Editing slices sent to their real handlers)
  - `CreatingWithNothingOpenStartsAGraph`; `CreatingAddsATag`; `AddingAChildLinksIt` (the dialogue is given the selected tag as parent); `EditingChangesTheTag`;
    `DeletingRemovesTheTag`: the graph, `IsModified`, the selection and the toast after each.
  - `CancellingChangesNothing` (theory: create, edit, delete).
  - `OnlyOneDialogueOpensAtATime`: every tag and File command is disabled while one is open.
  - `BuiltInTagsCannotBeDeleted`; `NothingSelectedMeansNothingToEdit`; `TheCommandsFollowTheSelection` (by `CanExecuteChanged`).
  - `ASlowLayoutDoesNotDisableEditing`; `AFailedEditIsAToast`.
  - The dialogues, in a shown window: `SavingReturnsTheDraft`; `ClosingTheEditorCancels` (theory: Cancel, `Esc`, the window's close button); `TheEditorFitsItsOwner`: 30 parents
    over an owner 600 px tall; `DeletingNeedsAClick` (`Enter` does nothing, `Esc` cancels).
  - `NewTagIsOnTheToolbarAndTheStartScreen`, with its colours at rest and hovered.
- [x] **Step 2: Run them.** Presentation tests. Expected: FAIL.
- [x] **Step 3: Implement.**
- [x] **Step 4: Run the Presentation and architecture tests.** Expected: all pass.
- [x] **Step 5: Commit.** `feat(✨): create, edit and delete tags`

---

### Task 4: The sidebar

**Files:**
- Create: `Models/TagChip.cs`, `Models/TagDetails.cs`, `ViewModels/Sidebar/SidebarViewModel.cs`, `Views/Sidebar/SidebarView.axaml(.cs)`
- Modify: `ViewModels/Graph/GraphViewModel.cs`, `ViewModels/Shell/MainWindowViewModel.cs`, `Views/Shell/MainWindow.axaml`, `Composition/ServiceCollectionExtensions.cs`,
  `Resources/Strings.resx`
- Test: `ViewModels/Sidebar/SidebarViewModelTests.cs`, `Views/Sidebar/SidebarViewTests.cs`, `ViewModels/Graph/GraphViewModelTests.cs`, and `ShellProbe`

**Interfaces:**
- Consumes: `TagCommands`, `DocumentService.Graph`, `GraphViewModel.SelectedTagId`, `TagGraph.CategoriesOf`.
- Produces:

```csharp
public sealed record TagChip(int Id, string Label, bool IsDisambiguating = false);

public sealed record TagDetails                                  // everything the sidebar shows of one tag, worked out at once
{
    public static TagDetails Of(TagGraph graph, Tag tag);
    // DisplayName, BaseName (null when the same), IsCategory, IsBuiltIn, IsHidden, Shorthand, Aliases; Parents, ShownUnder, HiddenFrom, Children (lists of TagChip)
}

public sealed partial class SidebarViewModel : ViewModelBase     // the real constructor takes DocumentService, GraphViewModel and TagCommands
{
    public TagDetails? Details { get; }                          // null when nothing is selected, and the sidebar is hidden
    public TagCommands Tags { get; }
    // SelectCommand(int)
}

public const double SidebarWidth = 270;                          // on GraphViewModel
```

**Rules (SDD §7.3, §7.5, §8.7, §9.1):**
- The content and order are §7.5's. A parent's chip reads as in the editor; a child's or a category's is its display name. Categories are sorted by name ignoring case, ties by ID;
  parents and children are in link order. **Parent Tags** and **Child Tags** read `None` when empty; Shorthand, Aliases and Hidden From are left out when empty.
- `Details` is worked out again when the graph or the selection changes. The chips of tags are buttons; those of categories are labels for now.
- The sidebar overlays the canvas's right edge, below the toasts and over the start message, scrolls when it is too tall, and keeps the pointer and wheel from the canvas under it.
  It is not animated.
- `GraphViewModel`, while a tag is selected: `Fit` uses the width less `SidebarWidth`, and `ZoomBy` the centre of what is left. Selecting a tag pans left just enough to put its
  right edge 24 px left of the sidebar; a tag with no position moves nothing, and deselecting moves nothing back.

- [x] **Step 1: Write the failing tests**
  - `TheDetailsAreWorkedOut`: a tag with every part; `TheEmptyPartsAreLeftOut`; `ACategoryShowsUnderItself`; `ALoopOfParentsShows`.
  - `TheSidebarFollowsTheSelection`, `TheSidebarFollowsAnEdit`, `DeletingTheTagHidesIt`, `ClosingTheGraphHidesIt`.
  - `ClickingAChipSelectsItsTag`; `BuiltInTagsCannotBeDeletedHere`: disabled, and `BuiltInTip` still shows on hover (`ToolTip.ShowOnDisabled`).
  - `SelectingUnderTheSidebarPansClear`: the tag's right edge lands at width − 294; a tag already clear does not move; at zoom 0.5 too.
  - `FitLeavesRoomForTheSidebar`; `TheZoomButtonsUseTheVisibleCentre`.
  - `TheSidebarDoesNotResizeTheCanvas`; `TheSidebarKeepsThePointer`: a click on it deselects nothing, and the wheel over it does not zoom.
  - `ALongTagScrolls`: 40 children at 960 × 600; the last can be scrolled into view. `AToastLiesOverTheSidebar`.
- [x] **Step 2: Run them.** Presentation tests. Expected: FAIL.
- [x] **Step 3: Implement.**
- [x] **Step 4: Run the Presentation and architecture tests.** Expected: all pass.
- [x] **Step 5: Commit.** `feat(✨): show the selected tag in a sidebar`

---

### Task 5: Double-clicks, keys and the context menu

**Files:**
- Create: `ViewModels/Graph/GraphContextMenuViewModel.cs`, `Views/Graph/GraphContextMenuView.axaml(.cs)`
- Modify: `Controls/GraphCanvas.cs`, `Controls/GraphCanvasInput.cs`, `ViewModels/Graph/GraphViewModel.cs`, `Views/Graph/GraphView.axaml(.cs)`, `Common/TagCommands.cs`,
  `ViewModels/Shell/MainWindowViewModel.cs`, `Views/Shell/MainWindow.axaml`, `Composition/ServiceCollectionExtensions.cs`
- Test: `Controls/GraphCanvasInputTests.cs`, `Views/Graph/GraphContextMenuViewTests.cs`, `Common/TagCommandsTests.cs`

**Interfaces:**
- Produces: `GraphCanvas.EditRequested` and `GraphCanvas.DeleteRequested`, events about the selected tag, which `GraphView` passes to `GraphViewModel` and that raises under the
  same names; `TagCommands` listens there, since `GraphViewModel` cannot depend on it. `GraphContextMenuViewModel(TagCommands tags)` with `Tags`; `MainWindowViewModel.ContextMenu`.

**Rules (SDD §7.3, §7.4, §9.5):**
- **Double-click.** The canvas remembers the tag that a left press with `ClickCount` 1 landed on, or that it landed on none. A left press with `ClickCount` 2 asks to edit that tag
  if it is still selected, wherever the second press lands; it selects nothing and starts no pan. With `Alt` it pans, as now.
- **Keys**, when the canvas has the focus and a tag is selected: `Enter` (either one) asks to edit it, and `Delete` to delete it. Act on the key going down: after `Enter` saves the
  editor, its release reaches the canvas.
- **Right-click** on a tag selects it on the press, which may slide it aside, and opens the menu on the release. On empty canvas it opens none and keeps the selection.
  `GraphCanvasInput` therefore remembers where the right press landed, and marks `ContextRequested` handled when that was no tag, or, from the keyboard (no position), when no tag
  is selected. Tried while writing this plan: a handler added in the canvas's constructor runs before the menu's.
- **The menu** is §7.4's, less what waits: **Edit Tag**, **Add Child Tag**, **Add Parent Tag** (the editor again), a separator, **Delete Tag** with `BuiltInTip` shown while
  disabled. `GraphContextMenuView` is a `ContextMenu` with `StyleKeyOverride` giving `typeof(ContextMenu)`, set in `MainWindow.axaml` on the canvas's `ContentControl`. Avalonia
  gives it the arrow keys, `Esc` and the menu key, and keeps it on the screen.

- [ ] **Step 1: Write the failing tests**
  - `ADoubleClickAsksToEdit`; `ADoubleClickEditsTheTagFirstClicked`: the view slides after the first click, so the second lands on another tag, then on empty canvas.
    `ADoubleClickOnEmptyCanvasDoesNothing`, also straight after a drag with a tag selected.
  - `TheKeysAskOnlyForASelectedTag` (theory: `Enter`, the keypad's `Enter`, `Delete`); `TheKeysNeedTheFocus`.
  - `SavingWithEnterDoesNotReopenTheEditor`: in a shown main window, with the real `DialogService`.
  - `AMenuOpensOnlyOverATag`: over a tag; over a tag that slides on selection; not over empty canvas, where the selection stays; by the menu key with and without a selection.
  - `EachMenuItemRunsItsCommand`; `DeleteIsGreyForABuiltInTag`; `EscapeClosesTheMenu`.
- [ ] **Step 2: Run them.** Presentation tests. Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run the Presentation and architecture tests.** Expected: all pass.
- [ ] **Step 5: Commit.** `feat(✨): edit tags from the canvas`

---

### Task 6: The whole thing together

**Files:**
- Modify: `Tests/Presentation.Tests.Unit/Views/Shell/AcceptanceTests.cs` and `AcceptanceHost.cs`, `Docs/Specs/1-tagstudio-tag-editor-master-design.md`

- [ ] **Step 1: Write the acceptance tests**, as `AcceptanceTests` has them, with real clicks and keys. They should pass at once; a failure is a defect to fix.
  - `As1StartUp`: now three buttons.
  - `As3EditsMoveWhatTheyShould`: an added alias moves no tag; Is Hidden moves none; a rename runs the layout and keeps the zoom.
  - `As4SelectingNearTheRightEdge`: the tag ends clear of the sidebar; double-clicking it opens the editor.
  - `As5Disambiguation`: in the real editor, over the demo: a second parent replaces the first, and the preview reads `Name (Shorthand)`.
  - `As7UnsavedChanges`: its edit is now made in the editor.
- [ ] **Step 2: Try the app**, with the demo and files in the scratchpad only: create, edit, add a child, delete; the menu near each edge of the window; the sidebar at 960 × 600;
  the editor with many parents; the keys; and at last the discard prompt, with closing. Compare it with the prototype. If computer use cannot reach the app, drive it with UI
  Automation (`System.Windows.Automation`), Win32 messages and `PrintWindow`, and say what went untried.
- [ ] **Step 3: Amend the SDD:** a *Revision History* row; §3.4's component names; §4.4 and §4.5 (`TagCommands`, `IDialogService`, the singletons); §4.8 item 5 and the diagram, and
  §6.4 (edits take the gate; an edit during a load or save is gone); §7.1, §7.4, §7.5 and §9.3 (what arrives in which milestone); §7.6 and §9.4 (the editor's keys and window);
  §7.8; §9.2; §12.4; Appendix A (the rulings below). Wrap at 180 characters and check with PowerShell.
- [ ] **Step 4: Commit** the tests, then the SDD: `test(✅): cover the editing scenarios` and `docs(📝): align the SDD with editing`.

## After Task 6 (controller)

- [ ] `dotnet clean Erdmier.TagStudioTagEditor.slnx; dotnet build Erdmier.TagStudioTagEditor.slnx`: no warnings or errors.
- [ ] `dotnet test --solution Erdmier.TagStudioTagEditor.slnx`: all pass.
- [ ] Final whole-branch review and its fix waves, as `CLAUDE.md` sets out; clean up the ledger.
- [ ] Push the branch and open a pull request.

## Rulings in This Plan

Taken without the owner. **The first three are the ones to look at**; the rest cost little to reverse.

| Ruling                                                                                                                     | Why                                                                                                                 | Cost if wrong                |
|----------------------------------------------------------------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------|------------------------------|
| While the editor or the delete prompt is open, the main window will not close, not even from the taskbar or by signing out. | Closing would lose what is being typed. §6.4 already holds the window while a prompt is up.                         | One condition.               |
| The context menu stays on the screen but may reach past the window's edge. The SDD says inside the window.                 | It is what Windows menus do, and Avalonia's own menu. The prototype could not draw outside its page.                | A custom popup.              |
| Search and lens parts of the menu and sidebar wait for milestone 8, rather than being shown doing nothing.                 | As with **+ New Tag** in milestone 6.                                                                               | None.                        |
| Edits run one at a time with the File commands, and milestone 6's guards against an edit during a load or save go.         | Settles milestone 6's outstanding item: a stale edit cannot happen. Less code, and fewer cases to test.             | Restoring one commit's code. |
| `Enter` in the parent search adds the first match, and never saves.                                                        | Saving a half-finished tag there would be a surprise. §9.4 says `Enter` runs the main button.                       | One key handler.             |
| A toolbar button or a chip keeps the focus after a click, so `Delete` and `Enter` need a click on the canvas first.        | It is how Windows apps behave, and `Tab` users rely on it. Settles milestone 6's other outstanding item.            | One line.                    |
| Aliases are left as they were unless their text is touched.                                                                | An alias may hold a comma, and splitting it would change the tag behind the user's back.                            | One condition.               |
| A new tag is not selected, and the view does not move to it.                                                               | The prototype's way, and §8.6 keeps the view. A tag added off-screen may need Fit.                                  | One line.                    |
| The sidebar is not animated, and its buttons have no emoji.                                                                | The SDD asks for neither.                                                                                           | A few lines of XAML.         |
