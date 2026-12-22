# TagStudio Tag Editor — Software Design Document

**Date:** 2026-12-09

## Document Control

| Field                | Value                                                                                                                                              |
|----------------------|----------------------------------------------------------------------------------------------------------------------------------------------------|
| Product              | TagStudio Tag Editor                                                                                                                               |
| Repository           | `JustinianErdmier/Erdmier.TagStudioTagEditor`                                                                                                      |
| Status               | Draft for Epic 1 (MVP)                                                                                                                             |
| Owner                | Justinian Erdmier                                                                                                                                  |
| Source specification | [`tag-graph-design-spec.md`](../UserInterfaceDesign/tag-graph-design-spec.md) ("the design spec")                                                  |
| Design reference     | [`TagGraphApp.jsx`](../UserInterfaceDesign/Prototype/TagGraphApp.jsx) ("the prototype"), also at https://claude.ai/artifact/7LaP3iyYqJX9LFYnP4mJj2 |

### Revision History

| Date       | Change                                                                                                                                   |
|------------|------------------------------------------------------------------------------------------------------------------------------------------|
| 2026-12-09 | First draft, written with the foundation wiring (milestone 1). Rulings taken without the owner are in [Appendix A](#appendix-a-rulings). |
| 2026-12-09 | Milestone 2 (domain model): aligned §1.3, §5, §7.7, D13 and §14.2 with the code and with TagStudio 9.6.4 (C10–C12).                      |
| 2026-12-09 | Milestone 3 (graph file): aligned §4.5, §5.6, §6, §11.2 and §14.2 (C13) with the code; added `IDemoGraphSource`.                         |
| 2026-12-09 | Milestone 4 (layout engine): aligned §4.5, §4.8, §8, §10.5, §12, D11, §14.2 (C14), §14.3 and Appendix A with the code; added figures.    |
| 2026-12-09 | Milestone 5 (graph canvas): aligned §3.3, §4.5–§4.8, §7.3, §8.6, §9.2, §10, §12.1, §14.3 and Appendices A, B to the code.                |
| 2026-12-09 | Milestone 6 (shell and documents): aligned §3.4, §4.5, §4.8, §6.4, §7, §9, §11.1, §12 and Appendix A with the code.                      |
| 2026-12-22 | Milestone 7 (editing): aligned §3.4, §4, §6.4, §7, §9, §10, §11.1, §12.4 and Appendix A with the code.                                   |

## Table of Contents

1. [Introduction](#1-introduction)
2. [Product Overview](#2-product-overview)
3. [Goals and Requirements](#3-goals-and-requirements)
4. [Architecture](#4-architecture)
5. [Domain Model](#5-domain-model)
6. [Persistence](#6-persistence)
7. [Functional Design](#7-functional-design)
8. [Layout Engine](#8-layout-engine)
9. [User Interface](#9-user-interface)
10. [Rendering and Visual Design](#10-rendering-and-visual-design)
11. [Errors and Logging](#11-errors-and-logging)
12. [Testing](#12-testing)
13. [Milestones, Build and Release](#13-milestones-build-and-release)
14. [Decisions, Conflicts and Risks](#14-decisions-conflicts-and-risks)
15. [Appendix A: Rulings](#appendix-a-rulings)
16. [Appendix B: Constants](#appendix-b-constants)

## 1. Introduction

### 1.1 Purpose

This document is the contract for TagStudio Tag Editor: its behaviour, its user interface, its architecture, and the conventions its code follows. When this document and any other
document (the design spec, a milestone plan, the prototype, a comment) disagree, this document wins. When a milestone changes behaviour, the architecture, the slice list, the view
pairs, a file format, or the folder layout, it amends this document in the same milestone.

Where this document is silent, match the design spec; where that is silent too, match the prototype. "Must" is a requirement, "should" is guidance, and "may" is optional. Nothing
outside this document is in scope.

### 1.2 Definitions

| Term                         | Meaning                                                                      |
|------------------------------|------------------------------------------------------------------------------|
| Tag                          | A node in the graph: a TagStudio tag with the properties in §5.1.            |
| Link                         | A child-to-parent relationship between two tags, drawn as an arrow.          |
| Ancestors / descendants of X | X plus every tag reached by following links up / down from it.               |
| Category                     | A tag with `IsCategory` set. Tags *show under* categories (§5.4).            |
| Lens                         | The category lens: a view mode that highlights one category (§7.7).          |
| Reach                        | The tags a lens covers: its category and all of that category's descendants. |
| Disambiguating parent        | The one parent whose shorthand or name is appended to a tag's display name.  |
| Fresh / warm layout          | A layout computed from scratch / from the current positions (§8.6).          |

### 1.3 Audience and References

The owner and Claude Code working milestone by milestone. It assumes familiarity with .NET, Avalonia and MVVM.

- TagStudio source: https://github.com/TagStudioDev/TagStudio, release 9.6.4. Key files: `qt/mixed/field_containers.py` (categories: `FieldContainers.get_tag_categories`),
  `qt/controllers/edit_tag_panel.py` (tag editor), and `core/library/alchemy/library.py` (tag rules), all under `src/tagstudio/`.
  `qt/controllers/tiles/tile_list.py` and `core/library/tag_cache.py` (inheritance, display names) are on TagStudio's `main` branch only; 9.6.4 does not have them, though the
  category rule reads the same in both.
- TagStudio tag documentation: https://docs.tagstud.io/tags/

## 2. Product Overview

TagStudio Tag Editor is a stand-alone Windows desktop application for building, exploring, and editing a [TagStudio](https://github.com/TagStudioDev/TagStudio) tag hierarchy as an
interactive graph. Tags are nodes and child-to-parent links are arrows. The app places every tag automatically.

The MVP (Epic 1) reads and writes a JSON graph file only. The first published version (Epic 2) will also read and write a TagStudio library's database, pinned to one TagStudio
release. The MVP is designed so that this can be added without reworking the domain, the layouts, or the user interface (§6.5).

**Naming.** The product is *TagStudio Tag Editor*; every namespace is `Erdmier.TagStudioTagEditor.*`. The window title is `TagStudio — Tag Editor` (§9.1).

## 3. Goals and Requirements

### 3.1 In Scope (MVP)

- A Windows 10 and 11 desktop app: one window, dark theme only.
- Create, edit, and delete tags, with every property in §5.1.
- Three automatic layouts: Force-Directed (default), Hierarchical, and Circular.
- Pan, zoom centred on the cursor, Fit, select, and hover highlighting.
- Verbatim search with an optional "Include child tags" mode, and the category lens.
- Details sidebar, tag editor dialogue, and right-click context menu.
- New, Open, Save, Close, and Load Demo, with unsaved-changes protection.

### 3.2 Out of Scope

Tag colours and colour groups; tag icons; manual positioning (tags cannot be dragged, and positions are never saved); reading or writing a TagStudio library (Epic 2); file counts
per tag; a light theme; translations; macOS and Linux packaging; undo and redo (D4).

### 3.3 Non-Functional Requirements

| ID    | Area            | Requirement                                                                                                                                                        |
|-------|-----------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| NFR-1 | Fresh layout    | ≤ 2 s for 500 tags and 1,000 links on a mid-range PC (4 cores, 2020 or later).                                                                                     |
| NFR-2 | Warm layout     | ≤ 0.5 s for the same graph.                                                                                                                                        |
| NFR-3 | Responsiveness  | Layout runs off the UI thread and a newer request cancels it. Progress shows after 300 ms. The old layout stays until the new is ready, except on opening (§4.8).  |
| NFR-4 | Rendering       | Pan and zoom at 60 fps with 1,000 tags.                                                                                                                            |
| NFR-5 | Start-up        | Window usable within 2 s.                                                                                                                                          |
| NFR-6 | Display scaling | Per-monitor DPI aware; crisp from 100% to 200%.                                                                                                                    |
| NFR-7 | Reliability     | Saves are atomic. A refused or failed open leaves the current graph untouched. An unhandled exception shows an error dialogue and offers to save a recovery file.  |
| NFR-8 | Accessibility   | Every command is reachable by keyboard. The canvas is focusable and exposes its tags to screen readers (§9.6).                                                     |
| NFR-9 | Strings         | All user-facing text lives in resource files, in this document's exact wording.                                                                                    |

### 3.4 Requirements Traceability

Test projects are abbreviated: **Dom** `Domain.Tests.Unit`, **App** `Application.Tests.Unit`, **Inf** `Infrastructure.Tests.Integration`, **Pre** `Presentation.Tests.Unit`, **Arc**
`Tests.Architecture`. **AS-n** is an acceptance scenario (§12.4).

| ID          | Requirement                                      | Section   | Component                                    | Covered by                        |
|-------------|--------------------------------------------------|-----------|----------------------------------------------|-----------------------------------|
| R-1         | A tag cannot be its own parent                   | §5.3      | `TagGraph`                                   | Dom                               |
| R-2         | Loops are allowed and every traversal terminates | §5.3      | `TagGraph`, `TagHierarchy`, `TagCategoriser` | Dom                               |
| R-3         | Display names                                    | §5.3      | `TagGraph.DisplayName`                       | Dom, AS-5                         |
| R-4         | Disambiguation integrity                         | §5.3      | `TagGraph`                                   | Dom, AS-5                         |
| R-5         | Built-in tags cannot be deleted                  | §5.3      | `TagGraph`, `DeleteTagHandler`               | Dom, App                          |
| R-6         | Deleting a tag cleans up every reference         | §5.3      | `TagGraph`                                   | Dom                               |
| R-7         | Removing a parent keeps exclusions               | §5.3      | `TagGraph`                                   | Dom                               |
| R-8         | Category grouping matches TagStudio              | §5.4      | `TagCategoriser`                             | Dom (parity fixtures)             |
| R-9         | Inheritance matches TagStudio                    | §5.5      | `TagHierarchy`                               | Dom                               |
| FR-1        | Starts with no graph open                        | §7.1      | `CanvasOverlayView`                          | Pre, AS-1                         |
| FR-2        | Empty-graph message                              | §7.1      | `CanvasOverlayView`                          | Pre                               |
| FR-3        | Window title and counts                          | §9.1      | `MainWindowViewModel`                        | Pre, AS-7                         |
| FR-4        | Unsaved changes are protected                    | §7.2      | `DocumentService`                            | Pre, AS-7                         |
| FR-5        | What counts as a change                          | §7.2      | `DocumentService`                            | Pre, AS-3                         |
| FR-6        | Opening resets the view                          | §7.2      | `GraphViewModel`                             | Pre, AS-2                         |
| FR-7        | File menu and shortcuts                          | §7.2      | `DocumentService`, `MenuBarViewModel`        | Pre, AS-1, AS-7, AS-8             |
| FR-8        | Toolbar                                          | §9.3      | `ToolbarViewModel`                           | Pre                               |
| FR-9        | Canvas interaction                               | §7.3      | `GraphCanvas`, `GraphViewport`               | Pre, AS-4, AS-10                  |
| FR-10       | Context menu                                     | §7.4      | `GraphContextMenuView`, `TagCommands`        | Pre, AS-6                         |
| FR-11       | Details sidebar                                  | §7.5      | `SidebarViewModel`, `TagDetails`             | Pre, AS-4                         |
| FR-12       | Tag editor                                       | §7.6      | `TagEditorViewModel`, `TagCommands`          | Pre, AS-5                         |
| FR-13       | Delete confirmation                              | §7.6      | `DialogService`, `TagCommands`               | Pre                               |
| FR-14       | Search                                           | §7.7      | `TagSearch`                                  | Dom, Pre                          |
| FR-15       | Category lens                                    | §7.7      | `CategoryLens`                               | Dom, Pre, AS-6                    |
| FR-16       | Toasts, legend and hint bar                      | §7.8      | `ToastHostViewModel`, `LegendViewModel`      | Pre                               |
| FR-17       | Graph file: save                                 | §6.2      | `JsonGraphStore`                             | Inf, AS-8                         |
| FR-18       | Graph file: validation and repair                | §6.3      | `GraphFileReader`                            | Inf, AS-9                         |
| FR-19       | Three layouts and their invariants               | §8        | `ILayoutEngine`                              | Dom                               |
| FR-20       | When the layout runs                             | §8.6      | `LayoutCoordinator`                          | Pre, AS-3                         |
| FR-21       | Fit                                              | §8.7      | `FitCalculator`                              | Dom, AS-2, AS-10                  |
| FR-22       | Visual design                                    | §10       | `GraphCanvas`                                | Pre, app check                    |
| NFR-1, 2    | Layout times                                     | §8.8      | `ILayoutEngine`                              | Dom (opt-in performance test)     |
| NFR-3       | Layout off the UI thread                         | §4.8      | `BackgroundBehaviour`, `LayoutCoordinator`   | App, Pre                          |
| NFR-4, 5, 6 | Rendering, start-up, scaling                     | §10.5     | `GraphCanvas`                                | App check, recorded in the ledger |
| NFR-7       | Reliability                                      | §6.2, §11 | `JsonGraphStore`, `CrashHandler`             | Inf, Pre, AS-9                    |
| NFR-8       | Accessibility                                    | §9.6      | `GraphCanvasAutomationPeer`                  | Pre                               |
| NFR-9       | Strings in resources                             | §9.7      | `Strings.resx`                               | Arc                               |

## 4. Architecture

### 4.1 Architectural Style

Clean Architecture with Vertical Slice Architecture and CQRS via the source-generated `Mediator` (martinothamar). Handlers return `ErrorOr<T>`: expected failures are values, not
exceptions. FluentValidation validators run as a Mediator pipeline behaviour (`ValidationBehaviour`), which is why every message must return an `IErrorOr` (architecture-tested).
Domain types are immutable; `Ardalis.SmartEnum` supplies richer enumerations.

### 4.2 Solution Structure

```text
Erdmier.TagStudioTagEditor.slnx
Source/
├── Domain/            # Erdmier.TagStudioTagEditor.Domain — tags, links, categories, search, lens, layouts
├── Application/       # Erdmier.TagStudioTagEditor.Application — Features/<Area>/<UseCase>/ slices, Common/Abstractions, Common/Behaviours, DI
├── Infrastructure/    # Erdmier.TagStudioTagEditor.Infrastructure — JSON graph store, storage locations, Serilog, DI
└── Presentation/      # Erdmier.TagStudioTagEditor.Presentation — Avalonia app: Core, Views, ViewModels, Models, Controls, Styles, Resources, Common, Composition (DI root)
Tests/
├── Domain.Tests.Unit/
├── Application.Tests.Unit/
├── Infrastructure.Tests.Integration/
├── Presentation.Tests.Unit/            # view models, and views on Avalonia's headless platform
└── Tests.Architecture/
```

Each project's folder is its layer name; its assembly name and root namespace are `Erdmier.TagStudioTagEditor.<Layer>`. Dependency direction: `Presentation → Application → Domain`;
`Infrastructure → Application → Domain`. Presentation references Infrastructure only from `Erdmier.TagStudioTagEditor.Presentation.Composition`, where `PresentationCompositionRoot`
registers `AddInfrastructure`, `AddApplication` and `AddPresentation` into one `ServiceProvider` (validated on build) before the first window opens. `Tests.Architecture` enforces
the direction.

The design spec suggests three UI-free libraries (domain, layout, persistence) and an app. The owner's scaffold already has those seams: the layouts are pure code under
`Domain/Layout/`, and persistence is Infrastructure. Nothing but Presentation references Avalonia.

Every file lives under a folder that mirrors its namespace, and **the only file at a project root is the `.csproj`** (architecture-tested). In Presentation, the Avalonia start-up
files live under `Core/` (`Program.cs`, `app.manifest`) and `Core/Views/` (`App.axaml`). Each assembly's `using` directives are consolidated in `Common/GlobalUsings.cs`.

### 4.3 Presentation

Avalonia 12 with the Fluent 2 theme, dark variant only, and CommunityToolkit.Mvvm with source-generated `[ObservableProperty]` and `[RelayCommand]`. Every XAML file declares
`x:DataType` (compiled bindings). Views are small `UserControl` + view-model pairs, one per screen region (§9.2); the context menu's view alone is a `ContextMenu`.
`ViewLocator` maps `…ViewModels.X.FooViewModel` to `…Views.X.FooView`.

### 4.4 Mediation and Slices

A slice lives under `Application/Features/<Area>/<UseCase>/` and holds its message, handler, validator and result types, one type per file. The MVP slices:

| Area      | Use case         | Message                                                            | Returns                                       |
|-----------|------------------|--------------------------------------------------------------------|-----------------------------------------------|
| Documents | OpenGraph        | `OpenGraphCommand(GraphLocation Location)`                         | `ErrorOr<OpenedGraph>` (document and repairs) |
| Documents | SaveGraph        | `SaveGraphCommand(GraphDocument Document, GraphLocation Location)` | `ErrorOr<Success>`                            |
| Documents | LoadDemoGraph    | `LoadDemoGraphQuery()`                                             | `ErrorOr<GraphDocument>`                      |
| Documents | SaveRecoveryCopy | `SaveRecoveryCopyCommand(GraphDocument Document)`                  | `ErrorOr<string>` (the path)                  |
| Editing   | CreateTag        | `CreateTagCommand(TagGraph Graph, TagDraft Draft)`                 | `ErrorOr<TagEdit>`                            |
| Editing   | UpdateTag        | `UpdateTagCommand(TagGraph Graph, int TagId, TagDraft Draft)`      | `ErrorOr<TagEdit>`                            |
| Editing   | DeleteTag        | `DeleteTagCommand(TagGraph Graph, int TagId)`                      | `ErrorOr<TagEdit>`                            |
| Layout    | ArrangeGraph     | `ArrangeGraphQuery(LayoutRequest Request)`                         | `ErrorOr<LayoutResult>`                       |

Presentation's `TagCommands` (§4.5) sends the three Editing commands. `TagEdit` holds the new `TagGraph` and the affected tag's ID. Because every edit is a command that returns a
new immutable graph, undo can be added later as a stack of graphs (D4).

Search, the lens, categories, and display names are **not** slices. They are pure, linear Domain functions over a graph already in memory, and the view models call them directly on
each keystroke or selection.

### 4.5 Abstractions

Application declares the seams in `Common/Abstractions/`; Infrastructure implements them:

| Abstraction                          | Purpose                               | Implementation                                        |
|--------------------------------------|---------------------------------------|-------------------------------------------------------|
| `System.IO.Abstractions.IFileSystem` | Every file-system read and write      | `FileSystem`                                          |
| `TimeProvider`                       | Timestamps (UTC) and timers           | `TimeProvider.System`                                 |
| `IAppDataPaths`                      | The per-user locations (§4.7)         | `AppDataPaths`                                        |
| `IGraphStore`                        | Load and save a graph document (§6.1) | `JsonGraphStore`; a TagStudio library store in Epic 2 |
| `IDemoGraphSource`                   | The demo graph that ships (§5.6)      | `EmbeddedDemoGraphSource`                             |

Domain declares `ILayoutEngine` and implements it as `LayoutEngine`; Application registers that in its DI (§8.1). Presentation keeps its own seams in `Presentation/Common/`:
`ILabelMeasurer` (text widths; §8.2), `IDialogService` and `IToastService`.

- `IDialogService` asks the questions that need a window: `AskToDiscardAsync(canSave)` (answering a `DiscardChoice`: Save, Discard or Cancel), `EditTagAsync(graph, tagId,
  parentId)` (a `TagDraft`, or null when cancelled; a null `tagId` is a new tag), `ConfirmDeleteAsync(displayName)`, `PickFileToOpenAsync()` and
  `PickFileToSaveAsync(currentFileName)` (each a `GraphLocation`, or null when the user cancelled). `DialogService` implements it over a `Func<Window>` for the main window, asked
  each time because the window does not exist when the service is made, and over `IGraphStore.Describe()` for the file filter and default name (§9.4).
- `IToastService` has one method, `Show(ToastKind kind, string message)`. `ToastHostViewModel` implements it (§7.8).
- `DocumentService` is the open document (§6.4): `IsOpen`, `Graph`, `Location`, `FileName`, `IsModified` and `IsBusy`; the six File commands (`NewCommand`, `OpenCommand`,
  `SaveCommand`, `SaveAsCommand`, `CloseCommand`, `LoadDemoCommand`); `ConfirmLeaveAsync()`, for the window's close and Exit; and `EditAsync(edit)`, which every edit comes
  through: it hands the delegate the graph and shows the graph it gives back. It takes `ISender`, `IDialogService`, `IToastService`, `GraphViewModel` and a logger.
- `TagCommands` holds `NewTagCommand`, `EditTagCommand`, `AddChildTagCommand` and `DeleteTagCommand`, which every button, key and menu item for them binds to or runs; all but
  New act on the selected tag. Each is one `EditAsync`, its dialogue included. `GraphViewModel` raises `EditRequested` and `DeleteRequested` for the canvas, and `TagCommands`
  listens, as the view model cannot depend on it.
- `HeldEnter` is a static class that takes away the repeats of a held `Enter` in every window of the app (§7.3); `App` starts it.

There is no `IUiDispatcher`: every `await` in `LayoutCoordinator` resumes on the UI thread (§4.8). `LayoutCoordinator`, `GraphViewModel`, `ToastHostViewModel`, `DialogService`,
`DocumentService`, `TagCommands`, `MenuBarViewModel`, `ToolbarViewModel`, `CanvasOverlayViewModel`, `SidebarViewModel`, `GraphContextMenuViewModel` and `MainWindowViewModel` are
singletons. The coordinator, `DocumentService` and `TagCommands` take Mediator's `ISender`, so a test gives them a substitute. `ConfirmDialogViewModel` and `TagEditorViewModel`
are the exceptions: each dialogue makes its own.

### 4.6 Packages

All versions live in `Directory.Packages.props` (central package management, transitive pinning on). No package is added without the owner's agreement.

| Layer          | Packages                                                                                                                                                                |
|----------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| All            | JetBrains.Annotations                                                                                                                                                   |
| Domain         | Ardalis.SmartEnum, ErrorOr                                                                                                                                              |
| Application    | Mediator.Abstractions + Mediator.SourceGenerator, FluentValidation (+ DI extensions), System.IO.Abstractions                                                            |
| Infrastructure | Microsoft.Extensions.Logging, Serilog, Serilog.Extensions.Logging, Serilog.Sinks.File, System.IO.Abstractions                                                           |
| Presentation   | Avalonia + Avalonia.Desktop + Avalonia.Themes.Fluent2 12.2, CommunityToolkit.Mvvm, Microsoft.Extensions.DependencyInjection, AvaloniaUI.DiagnosticsSupport (Debug only) |
| Tests          | xunit.v3, xunit.runner.visualstudio, Avalonia.Headless, Shouldly, NSubstitute, System.IO.Abstractions.TestingHelpers, NetArchTest.Rules, Microsoft.CodeAnalysis.CSharp  |

.NET 11 includes the dependency-injection and logging *abstractions*, so referencing those two packages explicitly is an error (`NU1510`). JSON uses the base library's
`System.Text.Json` with a source-generated context. The link mesh (§10.4) uses `Avalonia.Skia` and `SkiaSharp` types, which reach Presentation through `Avalonia.Desktop`; no
package was added for them.

Build settings (`Directory.Build.props`): .NET 11, C# 15, nullable on, `TreatWarningsAsErrors`, `GenerateDocumentationFile` (so a missing XML doc fails the build in product
projects), `EnforceCodeStyleInBuild`, deterministic builds. Tests run on Microsoft.Testing.Platform (`global.json`).

### 4.7 Storage Locations

Per-user data lives under `%LOCALAPPDATA%\TagStudioTagEditor\`. Graph files live wherever the user saves them.

| Path                                      | Content                                             |
|-------------------------------------------|-----------------------------------------------------|
| `Logs\app-yyyyMMdd.log`                   | Rolling daily log, seven files kept (§11.2)         |
| `Recovery\recovery-yyyyMMddTHHmmssZ.json` | A graph rescued after an unexpected failure (§11.1) |

The MVP has no settings file.

### 4.8 Threading and Data Flow

1. **Handlers run off the UI thread.** `BackgroundBehaviour`, the outermost Mediator pipeline behaviour, moves each message onto the thread pool, so no layout or file
   access runs on the UI thread.
2. **The graph is immutable.** A background layout can read a `TagGraph` while the user edits, because an edit makes a new one. No locks are needed.
3. **Newer work cancels older work.** `LayoutCoordinator` owes the canvas at most one layout, a `LayoutRun` with its own `CancellationTokenSource`; starting another cancels
   it. The layouts check the token on every iteration, and a result for a run that is no longer the one owed is dropped, even when the sender ignored the token.
4. **Results are applied once.** A finished `LayoutResult` is applied on the UI thread in a single step: the coordinator settles all its state, publishes a new `GraphScene`
   (the graph, each tag's display name and size, its positions and its routes) as `Scene`, clears `IsArranging`, and then raises `FitRequested` if the run is to be fitted. A
   handler of any of these may open, edit or close in turn, and finds the coordinator as it will stay. `Kind` is the layout in use. `IsArranging` turns true once a layout has
   been awaited for 300 ms, counted from the first one still unfinished.
5. **One command at a time.** `DocumentService` takes `IsBusy` before the first `await` of a File command, an edit or `ConfirmLeaveAsync`, and gives it back when it ends, its
   prompt, file picker or tag editor included. The layout it started is awaited after the gate opens, so a slow layout never blocks the menu or the next edit. While `IsBusy` is
   set the File and tag commands are disabled and a second call does nothing, so two edits are never made from the same graph, and no edit lands during a load or a save.
6. **One thread, one scene.** The coordinator is called from the UI thread alone, so it needs no lock. Opening a graph blanks the canvas: `Scene` becomes the new graph with
   no positions, and nothing is drawn until its first layout is applied. The same happens when an edit leaves a graph with no tags. A layout that fails is logged by its error
   code and leaves the scene as it was.

```mermaid
sequenceDiagram
    participant U as User
    participant T as TagCommands
    participant D as DocumentService
    participant E as Tag editor
    participant M as Mediator (thread pool)
    participant L as LayoutCoordinator
    participant C as GraphCanvas
    U->>T: Edit Tag
    T->>D: EditAsync (takes the gate)
    D->>T: The graph
    T->>E: EditTagAsync
    U->>E: Save Changes
    E-->>T: TagDraft
    T->>M: UpdateTagCommand
    M-->>T: TagEdit (new TagGraph)
    T-->>D: The new graph
    D->>L: Show it (through GraphViewModel), mark modified, open the gate
    L-->>C: Graph changed: redraw
    L->>M: ArrangeGraphQuery (only if the layout signature changed)
    M-->>L: LayoutResult
    L-->>C: Positions and routes: redraw
```

Between an edit and its new layout, a new tag has no position and is not drawn, and a deleted tag's position is ignored.

## 5. Domain Model

Every rule in this section mirrors TagStudio 9.6.4, except where §14.2 (C11 and C12) says otherwise. Do not simplify or "improve" one.

### 5.1 Types

| Type            | Shape                                                                                                                                                            |
|-----------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `Tag`           | Immutable record; fields below.                                                                                                                                  |
| `TagLink`       | `readonly record struct (int ChildId, int ParentId)`. Many-to-many; duplicates are ignored.                                                                      |
| `TagGraph`      | Immutable. `Tags` (in insertion order), `Links` (in insertion order), and indexes built once: `ById`, `ParentsOf`, `ChildrenOf`. Every edit returns a new graph. |
| `TagDraft`      | The editor's values for a tag: the tag's fields less `Id`, plus `ParentIds` and `ExcludesItself`.                                                                |
| `TagCategories` | `(IReadOnlySet<int> Shown, IReadOnlySet<int> OptedOut, bool Uncategorised)`; see §5.4.                                                                           |
| `LayoutKind`    | Smart enum whose names are the file format's: `Force-Directed`, `Hierarchical`, `Circular`.                                                                      |

Insertion order matters: the layouts and the z-order of tags depend on it.

| `Tag` field        | Type                    | Rules                                                                                                                                                                                          |
|--------------------|-------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `Id`               | `int`                   | Unique, non-negative. IDs 0–998 are built-in. A new tag gets `max(999, highest ID) + 1`, so user tags start at 1000; when the highest ID is `int.MaxValue`, the lowest unused ID from 1000 up. |
| `Name`             | `string`                | Required, trimmed, non-empty. Need not be unique.                                                                                                                                              |
| `Shorthand`        | `string`                | Trimmed; empty when absent.                                                                                                                                                                    |
| `Aliases`          | `IReadOnlyList<string>` | Trimmed; empty entries dropped.                                                                                                                                                                |
| `IsCategory`       | `bool`                  | See §5.4.                                                                                                                                                                                      |
| `IsHidden`         | `bool`                  | Hides the tag's *files* from TagStudio searches. The tag itself is always shown.                                                                                                               |
| `DisambiguationId` | `int?`                  | At most one; must be one of the tag's parents.                                                                                                                                                 |
| `ExclusionIds`     | `IReadOnlyList<int>`    | Categories the tag opts out of. May hold the tag's own ID. Duplicates are dropped.                                                                                                             |

### 5.2 Operations

`TagGraph` is the only type that changes a graph, and its checks mean an invalid graph cannot exist. `TagGraph.Empty` is the graph with no tags and no links.
`TagGraph.From(tags, links)` builds a graph: it normalises every tag, silently drops duplicate links, and throws `ArgumentException` for a caller that breaks its contract: a
duplicate or negative ID, a blank name, a link to a missing tag or from a tag to itself, or a disambiguating ID that is not one of the tag's parents. Stale exclusions are legal
and are not checked. Every edit below is re-checked in the same way, so no operation returns an invalid graph.

| Operation                                    | Enforces                                                                                                                                                                                                                                                                  |
|----------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `Create(TagDraft)` → `ErrorOr<TagEdit>`      | Assigns the ID, drops self and duplicate parents, clears a disambiguation that is not a parent, and turns `ExcludesItself` into the new ID in `ExclusionIds`. A blank name gives `Tag.NameRequired`, and a draft naming a parent that does not exist gives `Tag.NotFound` |
| `Update(int, TagDraft)` → `ErrorOr<TagEdit>` | As above, and replaces the tag's parent links. Every other tag is unchanged. An unknown tag gives `Tag.NotFound`, and a blank name `Tag.NameRequired`, checked in that order.                                                                                             |
| `Delete(int)` → `ErrorOr<TagEdit>`           | R-5 and R-6. `Tag.BuiltIn` for IDs 0–998, `Tag.NotFound` for an unknown ID                                                                                                                                                                                                |

### 5.3 Rules

1. **R-1 No self-parent.** The editor never offers a tag as its own parent, and the model drops it.
2. **R-2 Loops are allowed.** A → B → A is valid, as in TagStudio. Every traversal tracks visited tags, or uses the 1,024-step cut-off in §5.4.
3. **R-3 Display name.** With a disambiguating parent, `{Name} ({parent.Shorthand or parent.Name})`; otherwise `Name`.
4. **R-4 Disambiguation integrity.** Removing that parent link, or deleting that parent, sets `DisambiguationId` to null. Choosing a different disambiguating parent replaces the
   old one.
5. **R-5 Built-in tags** (IDs 0–998) can be edited but never deleted.
6. **R-6 Deleting a tag** removes its links in both directions, clears every `DisambiguationId` that points at it, and removes its ID from every other tag's `ExclusionIds`.
7. **R-7 Removing a parent does not prune exclusions.** Stale `ExclusionIds` stay until that category tag is deleted.

### 5.4 Categories (R-8)

`TagCategoriser` ports TagStudio 9.6.4's `FieldContainers.get_tag_categories` with identical results (`TileList.get_tag_categories` on `main` reads the same).
For one tag it returns the categories the tag shows under, those it has opted out of, and whether it falls into the uncategorised group:

```csharp
public static TagCategories GetTagCategories(Tag tag, IReadOnlyDictionary<int, Tag> byId, ILookup<int, int> parentsOf)
{
    var excluded = tag.ExclusionIds.ToHashSet();
    var shown = new HashSet<int>(); var optedOut = new HashSet<int>();
    var visited = new HashSet<int>();
    var hasCategoryParent = false; var loop = 0;
    var parentIds = parentsOf[tag.Id].ToList();
    while (parentIds.Count > 0)
    {
        if (++loop >= 1024) break;                 // TagStudio's loop cut-off
        var next = new HashSet<int>();
        foreach (var pid in parentIds)
        {
            if (!visited.Add(pid)) continue;       // not in TagStudio; see below
            if (!byId.TryGetValue(pid, out var p)) continue;
            if (p.IsCategory)
            {
                if (!excluded.Contains(p.Id)) { shown.Add(p.Id); hasCategoryParent = true; }
                else optedOut.Add(p.Id);
            }
            foreach (var gp in parentsOf[p.Id]) next.Add(gp);
        }
        parentIds = next.ToList();
    }
    var uncategorised = false;
    if (tag.IsCategory && !excluded.Contains(tag.Id)) shown.Add(tag.Id);
    else
    {
        if (tag.IsCategory) optedOut.Add(tag.Id);
        if (!hasCategoryParent) uncategorised = true;
    }
    optedOut.ExceptWith(shown);
    return new TagCategories(shown, optedOut, uncategorised);
}
```

In plain terms: a tag shows under every category among *all* its ancestors, except those in its own `ExclusionIds`. A category also shows under itself unless it excludes itself.
Opting out does not affect descendants.

The one departure from TagStudio's code is `visited`. TagStudio walks a loop again and again for all 1,023 steps, which made an edit to a 500-tag loop take 30 seconds.
Only *which* tags lie within 1,023 steps affects the answer, and the walk goes level by level, so skipping a tag already visited cannot change it. The starting tag is not
marked as visited, because in a loop it is its own ancestor.

The result is cached per graph: `TagGraph.CategoriesOf(id)` works out every tag's categories together on first use.

### 5.5 Inheritance (R-9)

`TagHierarchy.WithDescendants(graph, tagIds)` and `WithAncestors(graph, tagIds)` return the given tags plus everything reached downwards or upwards, with a visited
set. They mirror TagStudio's `TagCache.with_descendants` and `with_ancestors`, which are on `main`, not in 9.6.4.

### 5.6 Built-In and Demo Tags

A TagStudio library's built-in tags are Archived (0, hidden), Favorite (1) and Meta Tags (2, a category). A new graph is empty (D7); the demo graph includes all three.

The demo graph has 28 tags and 28 links, taken from the prototype's `INITIAL_TAGS` and `INITIAL_EDGES`. It ships embedded in Infrastructure, straight from the prototype's file,
[`demo-tag-graph.json`](../UserInterfaceDesign/Prototype/demo-tag-graph.json), and `IDemoGraphSource` (§4.5) reads it with the same reader as any graph file.

## 6. Persistence

### 6.1 The Store Interface

```csharp
public interface IGraphStore
{
    GraphStoreDescription Describe();                 // kind, file pattern and default file name

    Task<ErrorOr<OpenedGraph>> LoadAsync(GraphLocation location, CancellationToken cancellationToken);

    Task<ErrorOr<Success>> SaveAsync(GraphDocument document, GraphLocation location, CancellationToken cancellationToken);
}
```

`GraphDocument` is `(TagGraph Graph, LayoutKind? Layout, IPreservedData? Preserved)`. A null `Layout` leaves the current layout alone (§6.2). `Preserved` is opaque to everything
but the store that made it: a store puts there whatever it must write back unchanged (a TagStudio tag's colour and icon, say). The JSON store leaves it null. `OpenedGraph` is the
document plus the list of repairs.

`GraphStoreDescription` is `(Kind, FilePattern, DefaultFileName)`, for example `json`, `*.json` and `tag-graph.json`. It holds no display name: Presentation supplies that (§9.7).

A repair is a `GraphRepair`: a kind and, for two kinds, a subject (a tag's ID or name). Application returns codes and data, never wording; Presentation words each repair (§6.3).

### 6.2 The Graph File (FR-17)

One UTF-8 JSON file, interchangeable with the prototype in both directions:

```json
{
  "format": "tagstudio-tag-graph",
  "version": 1,
  "savedAt": "2026-12-09T13:20:02.000Z",
  "layout": "Force-Directed",
  "tags": [
    { "id": 1006, "name": "Freddy", "shorthand": "", "aliases": ["Freddy Fazbear"],
      "isCategory": false, "isHidden": false, "disambiguationId": 1007, "exclusionIds": [] }
  ],
  "edges": [ { "from": 1006, "to": 1007 } ]
}
```

- `edges[].from` is the child and `to` the parent. Property names are camelCase; indentation is two spaces.
- `layout` selects that layout on open. A missing or unknown value leaves the current layout alone.
  A null layout (`GraphDocument.Layout`) is left out of the file when saving.
- Unknown properties, including the older `positions` and `entryCount`, are ignored on open and not written back.
- `savedAt` keeps the prototype's name, without the house `Utc` suffix, because it is a published format. It is always UTC.

**Saving.** Write atomically: a temporary file in the same folder, named like the target plus a GUID and `.tmp`, flushed to disk, then `File.Move(overwrite: true)`. Afterwards
clear the unsaved flag, show the file name in the title and show a success toast.

- **Save (`Ctrl+S`)** writes to the current file. With no current file it behaves as Save As.
- **Save As (`Ctrl+Shift+S`, D5)** shows a dialogue filtered to `*.json`, defaulting to `tag-graph.json`.
- Both are disabled when the graph has no tags.

### 6.3 Validation and Repair (FR-18)

The file is refused with one of these messages in an error toast, and the current graph is left untouched:

| Code                     | Condition                                      | Message                                                                |
|--------------------------|------------------------------------------------|------------------------------------------------------------------------|
| `GraphFile.NotJson`      | Not valid JSON, or text that cannot be decoded | This file isn't valid JSON.                                            |
| `GraphFile.WrongFormat`  | `format` missing or different                  | This isn't a tag graph file (missing "format": "tagstudio-tag-graph"). |
| `GraphFile.NewerVersion` | `version` not a number, or above 1             | This file was saved by a newer version ({version}) of the tag graph.   |
| `GraphFile.NoTags`       | `tags` missing or not an array                 | This file has no tag list.                                             |
| `GraphFile.DuplicateId`  | Two tags share an ID                           | Two tags share the ID {id}.                                            |

Anything else opens. Repairs are listed once each in a warning toast ("Fixed while opening: …"):

| Problem                                                      | Repair       | Wording                                                  |
|--------------------------------------------------------------|--------------|----------------------------------------------------------|
| No valid non-negative `int` ID                               | Tag skipped  | skipped a tag without a valid ID                         |
| Empty name                                                   | Tag skipped  | skipped tag {id}, which has no name                      |
| Link to a missing tag                                        | Link skipped | skipped a link to a missing tag                          |
| Link from a tag to itself                                    | Link skipped | skipped a tag set as its own parent                      |
| Duplicate link                                               | Dropped      | (silent)                                                 |
| `disambiguationId` is not a parent                           | Cleared      | cleared {name}'s disambiguation (not one of its parents) |
| Non-integer exclusions or disambiguation, non-string aliases | Dropped      | (silent)                                                 |

{version} is the number as written, or `unknown` when `version` is not a number. IDs are `int`s: a whole number from 0 to 2,147,483,647, in any notation (`1006.0` and `1e3`
count), and a tag with a larger ID is skipped like one without an ID. Text that cannot be decoded (a lone surrogate, say) makes the file `NotJson`, rather than opening it with
replacement characters that a save would keep. A flag (`isCategory`, `isHidden`) is true only when it is `true`: `"yes"` and `1` are false (C13).

The reader works on a `JsonDocument`, not on strict deserialisation, because one wrongly typed field must not refuse the whole file.

### 6.4 Document Lifecycle

```mermaid
stateDiagram-v2
    [*] --> NothingOpen
    NothingOpen --> Untitled: New, Load Demo
    NothingOpen --> UntitledModified: create a tag
    NothingOpen --> Saved: Open
    Untitled --> UntitledModified: edit
    UntitledModified --> Saved: Save As
    Untitled --> Saved: Save As
    Saved --> Modified: edit
    Modified --> Saved: Save
    Saved --> NothingOpen: Close
    Modified --> NothingOpen: Close (after the prompt)
    UntitledModified --> NothingOpen: Close (after the prompt)
    Untitled --> NothingOpen: Close
```

New, Open and Load Demo also work from every state, after the prompt when there are unsaved changes. `DocumentService` (Presentation) owns the state: whether a graph is open
(`IsOpen`), the graph (`Graph`), its `GraphLocation` if any (`Location`), whether it is modified (`IsModified`) and whether a command is running (`IsBusy`). It knows nothing about
which store is in use. It holds the File commands itself, so the menu, the start message's buttons and the shortcuts share one set to enable and disable, and it runs the edits. A
failure is a toast; cancelling a prompt or a picker changes nothing and shows none.

- **One command at a time.** A command or an edit takes the `IsBusy` gate before its first `await` (§4.8, item 5). While it is held the File and tag commands are disabled, and
  `Ctrl+O` pressed twice, or Close during a slow open, does nothing the second time, so only one picker, prompt or editor is ever open. Closing the window, or Exit, while a command
  or an edit runs is refused without asking, even from the taskbar or by signing out, so what is being typed in the editor is not lost: the window stays, and the user closes it
  again once it has ended. A close that finds unsaved changes holds the gate while the prompt is up, so a second close from the taskbar stays closed.
- **Leaving a document.** New, Open, Close, Load Demo and the window's close ask when `IsModified`; Open asks before its picker. Discard goes on. Cancel, or closing the prompt,
  stops. Save saves first, to the current file or, for an untitled graph, by asking where, and goes on only if the save succeeded, so a cancelled picker or a failed save stops too.
- **A save** writes the graph on screen, which cannot change while it runs. A successful save makes the file written the document's `Location`, and the title shows its name.
- **A refused or failed open, or a failed demo load,** leaves the document, the canvas and `IsModified` as they were.
- **`EditAsync(edit)`** hands the delegate the graph (`TagGraph.Empty` with nothing open). A graph that comes back is shown, keeps the view (but for the first tag
  of an empty graph, §8.6) and marks the document modified; with nothing open it opens an untitled graph that holds the edit. Null, or the same graph, changes nothing.

### 6.5 Planned: TagStudio Library Store (Epic 2)

The MVP must not build this. It is designed here so the MVP leaves room for it. `TagStudioLibraryStore` will be a second `IGraphStore`, in its own project
(`Source/Infrastructure.TagStudio/`), with "Open library…" as a second File menu item.

- **Version pinning.** Each release supports exactly one TagStudio release and its database version. On open, read the version the way TagStudio's `Library.get_version` does, and
  refuse any other with a message naming both. Never migrate a library.
- **Mapping.** Tags ↔ `tags` (`id`, `name`, `shorthand`, `is_category`, `is_hidden`, `disambiguation_id`); links ↔ `tag_parents` (`parent_id`, `child_id`); aliases ↔ `tag_aliases`;
  exclusions ↔ the category exclusions table. Confirm every name against the pinned release's models.
- **Preservation.** Leave colours (`color_namespace`, `color_slug`), `icon`, entries, fields, and folders untouched on every write, carrying what is needed in
  `GraphDocument.Preserved`.
- **Semantics.** Port `Library.add_tag`, `update_tag`, `remove_tag`, `update_parent_tags`, and `update_aliases`. Deleting a tag also removes it from every file that has it, and the
  confirmation must say so.
- **Safety.** One transaction per save; one backup per session before the first write; detect a library that changed on disk, and reload or refuse rather than overwrite.
- **Testing.** Fixtures created by the pinned TagStudio release.

## 7. Functional Design

### 7.1 Start-Up (FR-1, FR-2)

The app opens with no graph. The canvas is blank but for a centred message and three buttons, **+ New Tag**, **Open…**, and **Load Demo**. The message shows while nothing is open
or the open graph has no tags, and only the message and its buttons take clicks: the rest of the overlay lets the pointer through to the canvas. The wording:

| State          | Heading             | Line                                                                             |
|----------------|---------------------|----------------------------------------------------------------------------------|
| Nothing open   | No graph open       | Create a tag, open a saved tag graph (.json), or load the demo graph to explore. |
| Open but empty | This graph is empty | Add a tag to start building it, or open a saved tag graph (.json) instead.       |

### 7.2 Documents (FR-4 to FR-7)

| File menu item | Shortcut       | Behaviour                                               |
|----------------|----------------|---------------------------------------------------------|
| New            | `Ctrl+N`       | An empty, untitled graph                                |
| Open…          | `Ctrl+O`       | A dialogue filtered to `*.json`, then §6.3              |
| Save           | `Ctrl+S`       | §6.2                                                    |
| Save As…       | `Ctrl+Shift+S` | §6.2 (D5)                                               |
| Close          | —              | Back to the start screen; disabled when nothing is open |
| Load Demo      | —              | The demo graph (§5.6), untitled                         |
| Exit           | `Alt+F4`       | Closes the app                                          |

- **Unsaved changes (FR-4).** New, Open, Close, Load Demo, Exit and the window's close button ask first: "Discard unsaved changes?", with **Save**, **Discard changes** and
  **Cancel** (D6). Save goes on only if the save succeeds. Save is disabled in the prompt when the graph has no tags, because an empty graph cannot be saved.
- **What counts as a change (FR-5).** Any create, edit or delete since the last New, Open, Load Demo or Save. Layout, zoom, selection, search and lens never count.
- **Opening resets the view (FR-6).** Opening or loading clears the selection, hover, search and lens, then runs a fresh layout with Fit. Search and the lens arrive in milestone 8;
  until then it clears the selection and hover.
- **Shortcuts** are key bindings on the window, because a closed menu's items are not in the tree to hear them. `Alt+F4` is the platform's own.

### 7.3 Canvas Interaction (FR-9)

| Input                        | Result                                                           |
|------------------------------|------------------------------------------------------------------|
| Hover a tag                  | Pointer cursor; the tag glows and its lines highlight            |
| Click a tag / empty canvas   | Select it and open the sidebar / deselect and close the sidebar  |
| Double-click a tag           | Open the editor for it                                           |
| Right-click a tag            | Select it and open its context menu                              |
| Mouse wheel                  | Zoom by ×1.08 or ×0.92, keeping the point under the cursor fixed |
| − and + buttons              | Zoom by ×0.85 or ×1.15 about the centre of the visible canvas    |
| `Alt`+left-drag, middle-drag | Pan. Left-drag on empty canvas also pans (D8).                   |
| `Esc`                        | Close any open menu, then the lens                               |

- Zoom is clamped to 10%–300%. Tags cannot be dragged.
- **Keeping the selection visible.** When selecting a tag would leave it under the sidebar, pan just enough to keep it 24 px clear.
- **Double-click after a pan.** The first click may slide the view or open the sidebar under the pointer, so the second may land anywhere; it is therefore heard on the window.
  A double-click edits the tag its first click selected, while that tag is still selected. With `Alt` it pans.
- **Keys.** With the canvas focused and a tag selected, `Enter` (either one) edits it and `Delete` asks to delete it. Both act as the key goes down, so the release of the `Enter`
  that saved the editor does not open it again.
- **Held `Enter`.** In every window of the app, a held `Enter` acts once: its repeats do nothing until the key comes up, or the app loses the activation. Other keys repeat as
  usual.
- **Right-click.** On a tag it selects on the press, which may slide the tag aside, and opens the menu on the release, also while the menu is open for another tag. On empty canvas
  it opens none and keeps the selection. A touch held on a tag does the same as a right-click.
- **Left-drag.** A left press on empty canvas becomes a pan only after moving 4 px; otherwise it is a click, which deselects.
- **Wheel steps.** A touchpad sends fractions of a notch. A step of d notches zooms by ×1.08^d towards the screen or ×0.92^−d away from it, so one swipe does not run from 10% to
  300%. A step at a zoom limit changes nothing.
- **One gesture at a time.** While a pan, or a press on empty canvas, holds the pointer, no other button or pointer starts one. Pressing on a tag selects it at once.
- **`Alt`-drag.** Letting go of `Alt` after an `Alt`-drag does not open the File menu or take the focus from the canvas; a tap of `Alt` alone still opens it.

### 7.4 Context Menu (FR-10)

**Edit Tag** · **Add Child Tag** (a new tag with this one as its parent) · **Add Parent Tag** (the editor) · separator · **Add to Search** (sets the search text to the tag's name)
· lens items · separator · **Delete Tag** (disabled for built-in tags, with the tooltip "Built-in tags can't be deleted").

The lens items: a category offers **Category Lens**; every tag also offers **Category Lens: {category}** for each other category it shows under, sorted by name. A tag with neither
shows a disabled "No categories". The menu stays on the screen, though it may reach past the window's edge. The menu key and `Shift+F10` open it for the selected tag, at the bottom
left of the tag's box, kept within the part of the canvas the sidebar does not cover. It closes when the selection goes from under it, as when `Ctrl+N` replaces the document.

Milestone 7 builds Edit Tag, Add Child Tag, Add Parent Tag, a separator and Delete Tag. Add to Search, the lens items and their separator arrive in milestone 8.

### 7.5 Details Sidebar (FR-11)

Shown for the selected tag, top to bottom:

1. The display name, with **Category** and **Built-in** badges; the base name below it when they differ.
2. **Shorthand** and **Aliases**, when present.
3. **Parent Tags** as chips (a click selects that tag); the disambiguating parent carries a DISAMB marker.
4. **Shows Under**: category chips (a click opens that lens), or "No category (general tag group)". **Hidden From**: opted-out categories, each with an eye-off icon. The note
   "Change category visibility in Edit Tag."
5. **Child Tags** as chips (a click selects that tag).
6. **Edit Tag** and **Delete Tag** (disabled for built-in tags).
7. For hidden tags: "Is Hidden: files with this tag are left out of searches unless 'Show Hidden Entries' is on."

A parent's chip reads `Name (Shorthand)`, or the name alone when it has no shorthand; a child's or a category's is its display name, and the tag's own category chip adds
"(itself)". Categories are sorted by name ignoring case, ties by ID; parents and children are in link order. Parent Tags and Child Tags read "None" when empty; Shorthand,
Aliases and Hidden From are left out. The sidebar scrolls when it is too tall, starting at the top for each tag, keeps the pointer and the wheel from the canvas under it, lies
below the toasts, and is not animated. Its category chips are plain labels until milestone 8 opens lenses from them.

### 7.6 Editing and Deleting (FR-12, FR-13)

The tag editor is a modal dialogue titled **Create Tag** or **Edit Tag**. It works on a copy: nothing changes until it is saved. In order:

- **Name** (required), **Shorthand**, **Aliases** (comma-separated), **Is Category** and **Is Hidden**, each but **Is Category** with the prototype's helper text.
- **Parent Tags**: the chosen parents, each with a **Disambiguate** radio and a remove button, and a search box to add more. The picker offers every tag but this one and its
  current parents, matching name, shorthand and aliases, eight at a time. One parent at most can disambiguate; clicking the chosen one clears it, and so does removing it.
- **Category Visibility** ("Inherited from parent tags"): one eye toggle per row; shown means not in `ExclusionIds`. The rows are this tag, labelled "(this tag)", when Is Category
  is ticked, then every other category among the chosen parents and their ancestors, sorted by name ignoring case, ties by ID. With no rows: "No categories. This tag appears in the
  general (uncategorised) group."
- **Display Name Preview**, while a disambiguating parent is set.
- **Cancel**, and **Create Tag** or **Save Changes** (disabled while the name is blank).

A chosen parent, and a match, reads `Name (Shorthand)`, or the name alone. The aliases are split on commas only when their text has been changed: one read from a file may hold
a comma, and is otherwise kept as it was.

**The window** is 400 px wide, fixed, and grows with its content up to 85% of the main window's height; past that the form scrolls above a fixed foot of buttons. When growing
would take its bottom off the screen it moves up just far enough; nothing else moves it.

**Keys.** Name has the focus when the editor opens. `Enter` saves, from a check box, radio or eye too, and `Space` presses them. Two places differ: in the parent search `Enter`
adds the first match, if any, and never saves; on a button reached by `Tab` (a match, a remove button (×) or **Cancel**) it presses that button. `Esc`, **Cancel** and closing
the window discard the changes.

**The parent search in a scrolling form.** Typing or adding a match keeps the whole search box in view and brings its suggestions into view, as many as fit. Nothing else scrolls
the form for the search, and a form that does not scroll does not move.

A new tag is not selected, and the view does not move to it; an edited tag stays selected.

TagStudio cannot show a brand-new tag's own row (a known bug); this app does, and `TagDraft.ExcludesItself` carries the choice until the tag has an ID.

**Deleting** asks "Delete "{display name}"?" with "This removes the tag, its aliases and all its parent/child relationships. Tags that used it for disambiguation go back to their
base name." and **Cancel** / **Delete** (destructive). Neither is the default.

### 7.7 Search and the Category Lens (FR-14, FR-15)

**Search** is a case-insensitive substring match on the trimmed text, against name, display name, shorthand and every alias. With **Include child tags** ticked, the highlight is
the matches plus all their descendants. `TagSearch.Find` returns a `TagSearchResult`: `Matches`, and `ChildTags`, the descendants that are not matches themselves (empty unless
**Include child tags** is ticked). A blank query matches nothing.

**The category lens** for category C works on four sets, computed by `CategoryLens`. `CategoryLens.For(graph, id)` gives null when the tag is missing or is not a category,
which is when the lens must close:

| Set       | Definition                                           |
|-----------|------------------------------------------------------|
| Reach     | C and all its descendants                            |
| Members   | Tags in reach whose shown categories include C       |
| Opted out | Tags in reach that would show under C but exclude it |
| On path   | Reach ∩ (members and all their ancestors)            |

- **Drawing** is in §10.3. While a lens is open it takes over dimming from search and selection.
- **Opening** a lens fits the view to the reach, clear of the sidebar.
- **Closing**: ×, `Esc`, or when C stops being a category or is deleted.

### 7.8 Toasts, Legend and Hint Bar (FR-16)

- **Toasts** stack top-right, at most 280 px wide, last 3 s and can be clicked away. Kinds: success, warning, error. Creating, updating and deleting tags, file actions and repairs
  all show one. The tag toasts are `Created tag "{name}"` and `Updated tag "{name}"` (successes) and `Deleted tag "{name}"` (a warning), by name rather than display name.
  A toast is cut with an ellipsis after six lines, because a damaged file can list hundreds of repairs and would cover the window; the log still has the counts. The wording is
  the prototype's: New shows "New empty graph", Close "Closed", Load Demo "Loaded the demo graph", Open `Opened "{file}" ({n} tags)` and Save `Saved "{file}"`; repairs are one
  warning, "Fixed while opening: …" (§6.3), and failures are §11.1's. Cancelling a picker shows none.
- **The legend** lists Tag (pill), Category tag (◆, rounded rect), Hidden tag (hides its files), → Child to parent, → Disambiguating parent; plus Search match and Child of a match
  while searching; plus Shows under the category and Hidden from the category while a lens is open.
- **The hint bar** reads: Click select · Double-click edit · Right-click menu · Scroll zoom · Alt+drag pan.

## 8. Layout Engine

### 8.1 Contract

Pure code under `Domain/Layout/`, with no UI dependency. One `ILayoutEngine` picks the layout for the request; its implementation, `LayoutEngine`, runs the layout `Kind` names:

```csharp
public sealed record LayoutRequest(
    TagGraph Graph,
    IReadOnlyDictionary<int, NodeSize> Sizes,
    double CanvasWidth, double CanvasHeight,
    LayoutKind Kind,
    IReadOnlyDictionary<int, Point2>? Previous = null,   // null = fresh run
    IReadOnlySet<int>? Affected = null);                 // tags free to move in a warm run

public sealed record LayoutResult(
    IReadOnlyDictionary<int, Point2> Positions,
    IReadOnlyDictionary<TagLink, IReadOnlyList<Point2>> Routes);

public interface ILayoutEngine
{
    LayoutResult Run(LayoutRequest request, CancellationToken cancellationToken);
}
```

`LayoutKind` is a SmartEnum: Force-Directed, Hierarchical and Circular, named as in the graph file. `Sizes` holds a size for every tag; a tag without one cannot be laid out. A
position is a tag's centre, and the Y axis points down. A canvas side below 1 counts as 1, so a minimised window gives no `NaN` positions. `Previous` and `Affected` matter only
to a warm Force-Directed run (§8.6); the other layouts ignore them. `Routes` holds the routed links only: for each, the waypoints from the child's end to the parent's, without the
two ends. Only Hierarchical routes links, and a link not listed is drawn as the single curve (§8.2). A cancelled run throws `OperationCanceledException`.

**Determinism.** The same request gives the same result. Four traps when porting from JavaScript:

- JavaScript's sort is stable and `List<T>.Sort` is not: use LINQ's `OrderBy`.
- Never depend on the enumeration order of a `Dictionary` or `HashSet`: iterate `Tags` and `Links`, or sort by ID.
- Never sum floating-point forces in parallel.
- Sort strings ordinally.

### 8.2 Shared Rules

- **Node size**: width max(50, label width + 32) at 11 px semibold, height 30. `ILabelMeasurer` measures display names in Presentation; tests pass fixed sizes.
- **Minimum gaps**: 24 px between unrelated tags, 60 px between linked tags, in every layout (D15).
- **Link geometry** (`LinkGeometry`): a quadratic curve bending left of child → parent, offset min(0.15 × length, 60) at its control point. Layouts that clear lines test this
  curve, not a straight line.

### 8.3 Force-Directed (Default)

1. **Spring length** k = 0.6 × √(W × H ÷ N).
2. **Start** (fresh): evenly on a ring of radius 0.35 × min(W, H), in tag order.
3. **Iterate** 300 times. Temperature starts at 0.08 × W and decays ×0.985; each tag's step is capped at it. Forces 1–4 are all computed from the positions at the start of the
   iteration:
    1. *Repulsion* between every pair closer than 2.5k: k² ÷ d × (1 − d ÷ 2.5k).
    2. *Attraction* along each link: d² ÷ k × 0.4.
    3. *Category grouping*: towards each category the tag shows under, except itself and its direct parents: d² ÷ k × 0.25.
    4. *Centring*: (W/2 − x) × 0.02 across, (H/2 − y) × 0.02 × max(1, W/H) down.
    5. *Overlap pass*: any pair closer than its gap moves apart along the axis of smaller overlap, each by 0.52 × the overlap.
    6. *Line clearing*, after the first 30% of iterations: a tag that another link runs through (12 px margin, the curve sampled as 6 segments) moves off it by half the overlap,
       and the link's ends move 0.2 × that the other way.
4. **No boundary.** Never clamp to the canvas; Fit brings the result into view.
5. **Final settle**, up to 40 rounds: one line-clearing pass, then up to 200 overlap passes pushing pairs fully apart. Stop when line clearing moves nothing.

### 8.4 Hierarchical

Parents above children, one row per depth, rows 130 px apart.

1. **Depth** is the longest chain of parents above a tag. Walk the graph down its child links, depth-first, first from each tag with no parent and then from each tag not yet
   visited, in tag order and with children in link order. A link that reaches a tag on the current path closes a loop and is skipped; the depth is the longest chain over the
   links left. A graph with no loop is unaffected, and which link of a loop is skipped depends on tag order. Use an explicit stack, not recursion.
2. **Placeholders**: a link spanning several rows gets a 14 px placeholder in each row it crosses.
3. **Ordering**: pack each row with 24 px gaps. Then 12 alternating down and up sweeps, each sorting a row by the mean x of its neighbours in the rows above (down) or below (up).
   Then swap neighbours in a row while that lowers the crossings with adjacent rows, up to 30 rounds.
4. **Placement**: four passes placing each tag as near as the gap allows to the mean x of all its neighbours; each row goes left to right, then right to left, then shifts to sit on
   average where its tags want to be.
5. **Compression**: an empty vertical band wider than 60 px shrinks to 60 px.
6. **Line clearing**, up to 40 rounds: a tag another link runs through (12 px margin) slides sideways in its row; then each row is re-packed in x order *without* re-centring.
7. **Routes**: links with placeholders are Catmull-Rom curves through them, and `Routes` (§8.1) holds their waypoints; the others use the shared curve.

### 8.5 Circular

One circle in tag order, from the top: the first tag's centre is at the top, so a lone tag sits there. Each tag's share is proportional to its width + 14. The radius is the larger
of 0.38 × min(W, H) and 1.15 × (total of width + 14) ÷ 2π, then grows by ×1.05 until every minimum gap holds (D15).

### 8.6 When the Layout Runs (FR-20)

| Trigger                                                 | Layout                                  | View      |
|---------------------------------------------------------|-----------------------------------------|-----------|
| Open, Load Demo, New, first tag added to an empty graph | Fresh                                   | Fit       |
| Switch layout, or click the active layout button        | Fresh                                   | Fit       |
| Canvas resized (after 150 ms without a further resize)  | Fresh                                   | Fit       |
| An edit that changes the layout signature               | Warm (Force-Directed) or fresh (others) | Unchanged |
| Any other edit (aliases, Is Hidden)                     | None                                    | Unchanged |

**The canvas's size.** The first size acts at once, with no pause, so a graph opened before the canvas had a size is laid out the moment it gets one. Later sizes wait
for 150 ms without a further one. A size under 1 px on either side, as a minimised window reports, is ignored, as is one equal to the last, and Fit keeps the last real size.

**Layout signature** (`LayoutSignature.Of`, a value that compares equal when no new layout is needed): the sorted tag IDs each with its width rounded half away from zero, plus the
sorted links, plus (Force-Directed only) each tag's shown categories. So renaming a tag, changing a disambiguating parent or its shorthand, adding or removing a tag or link, and
(Force-Directed) changing Is Category or category visibility all re-run the layout.

**Affected tags** (`LayoutChanges.Affected`, from the graph and sizes before and after an edit): new tags; tags whose rounded width, parents, children or shown categories changed;
and their direct neighbours. The set holds IDs in the graph after the edit: a deleted tag is never in it, but its former neighbours are, as their links changed.

**Warm run** (Force-Directed). It is warm when the request's previous positions hold any tag of the graph; otherwise it is fresh. Start from the previous positions. A new tag
starts beside the first tag linked to it that was placed before, 70 px below it and up to 40 px to either side, or within 30 px of the centre when there is none. Affected tags and
new tags move under the normal forces. Every other tag feels only a pull of strength 1.0 back to where it was: no repulsion, attraction, category grouping or centring (§14.2,
C14). The overlap passes and line clearing still move any tag. Run 40 iterations from a temperature of 0.01 × W, then the final settle.

When a warm run is cancelled by a newer edit, the newer run's affected set includes the cancelled run's, so no change is forgotten. When a fresh run is cancelled by an edit, the
newer run is fresh too, and keeps the cancelled run's Fit. The positions of another graph or layout are never passed as `Previous`.

### 8.7 Fit (FR-21)

Zoom and pan so every tag, plus 12 px above for the category marker, fits the visible canvas (less the sidebar when open) with 32 px padding. Clamp the zoom to 50%–300%; a graph
that does not fit at 50% is centred. Then, while any tag would sit under the legend (8 px margin), reduce the zoom by ×0.95, up to 20 times and never below 50%. `FitCalculator` is
pure and lives in Domain.

`FitCalculator.Fit(FitRequest)` returns a `FittedView(Zoom, PanX, PanY)`: a point on the screen is its graph position × `Zoom` + the pan. A `FitRequest` holds the positions of the
tags to fit, from which the caller leaves out any tag not to be fitted (a position with no size is ignored); their sizes; the visible width and height, less the sidebar's
width when it is open; and, if tags are to stay clear of it, the legend's box on the screen. A box of no width or height counts as 1 px. With nothing to fit the view is
zoom 1 and no pan.

### 8.8 Performance and Large Graphs (NFR-1, NFR-2, D11)

A line-by-line port will not meet NFR-1. The prototype, run in Node 22 on a generated graph of 100 tags and 200 links, took about 5 s for Force-Directed and 12 s for Hierarchical:
a fifth of the required graph, at several times the budget. On 500 tags and 1,000 links its Force-Directed layout took 193 s. The C# engine therefore changes the *data
structures* but not the *results*:

| Hot spot                      | Prototype                                                    | Approach                                                                                                                                                                                                                                                                                                                                                                                     |
|-------------------------------|--------------------------------------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Repulsion                     | Every pair, O(N²)                                            | Positions in packed arrays. Four tags at a time are rejected by comparing each coordinate difference with 2.5k: a distance is never less than either. The exact distance, in scalar code, decides.                                                                                                                                                                                           |
| Overlap passes                | Every pair, up to 200 × 40 times                             | Packed arrays and one "may be near" bit for each pair, worked out from where each tag was when last anchored, with room for both to drift (12 px either way). A tag is anchored again when it drifts further, so no pair the exact test would push is missed. A settle pass skips a pair neither tag of which has moved since the previous pass started: it was clear then and is clear now. Before the settle, a tag's bits are worked out on the spot from where the tags are, with no room to drift. |
| Line clearing, Force-Directed | Every tag × link × segment                                   | Links four at a time, rejected by a box that contains the curve, padded for a drift of 6 px of its ends from where the box was made. The curve of a link that is in reach is worked out from where its ends are now and its segments are tested four at a time.                                                                                                                              |
| Line clearing, Hierarchical   | Every tag × link × segment                                   | A uniform grid (`SpatialGrid`, cells one row gap wide) over the boxes of the links' groups of six samples                                                                                                                                                                                                                                                                                         |
| Crossing counts when swapping | Every pair of segments, recounted for the whole row per swap | Count only the two swapped tags' links: the change in crossings is local                                                                                                                                                                                                                                                                                                                     |
| Categories                    | Recomputed per tag per call                                  | Cached per `TagGraph`                                                                                                                                                                                                                                                                                                                                                                        |

Every filter only rejects; the prototype's own arithmetic, in its own operator order, decides. Pairs are handled in the prototype's order, against positions as they are at that
moment, so the result equals an all-pairs run bit for bit. A test compares the two (§12.3).

On a graph as crowded as 500 tags and 1,000 links on a 1280 × 700 canvas, the final settle can use all 40 rounds and leave a few pairs closer than their gap, as the prototype does
(22 pairs in its run). The speed budget is met either way, and the gap rule is asserted on the demo and the random graphs.

**Measured** in a Release build on an i7-11370H laptop, 500 tags and 1,000 links on 1280 × 700, the median of three runs:

| Layout         | Fresh                              | Warm (a rename) |
|----------------|------------------------------------|-----------------|
| Force-Directed | 1.57 s                             | 0.29 s          |
| Hierarchical   | 0.67 s (1.0 s on a cold first run) | n/a             |
| Circular       | 0.02 s                             | n/a             |

All are inside NFR-1 (2 s) and NFR-2 (0.5 s). The opt-in test that takes them is the only test that asserts the budget (§12.1):

```powershell
$env:TAGSTUDIO_PERFORMANCE='1'; dotnet test --project Tests/Domain.Tests.Unit/Domain.Tests.Unit.csproj -c Release --filter-class "*LayoutPerformanceTests" --output Detailed
```

**Possible future solution.** One exact algorithm serves every size for now (D11). The packed scans cost more as graphs grow: a fresh Force-Directed run on 2,000 tags and 4,000
links takes about 20 s, and above 500 tags a grid may beat them. If large graphs still perform poorly, switch to a faster, approximate algorithm (such as Barnes–Hut) above a size
threshold. The costs: a second algorithm to build and test, and layouts that change as a graph crosses the threshold.

## 9. User Interface

### 9.1 Main Window (FR-3)

Standard Windows title bar (D9); 1280 × 800 by default, 960 × 600 at least. `MainWindow.axaml` is chrome only, capped at 100 lines by an architecture test. Five regions:

1. **Menu bar**: the File menu on the left, `{n} tags · {m} relationships` on the right.
2. **Toolbar** (§9.3).
3. **Graph canvas**, filling the rest.
4. **Details sidebar**, 270 px, *overlaying* the canvas's right edge, so opening it never resizes the canvas.
5. **Overlays** on the canvas: legend bottom-left, hint bar bottom-right, toasts top-right, start message centred.

The title is `TagStudio — Tag Editor` with nothing open; `TagStudio — Tag Editor — {file name or Untitled}` once a graph is open; and a trailing `  •` while there are
unsaved changes.

### 9.2 View Composition

Every public `*ViewModel` has a `*View.axaml` at the parallel path under `Views/` and vice versa (architecture-tested). `MainWindow` is the one exception, and the Avalonia `App`
under `Core/Views/` is not a view. The pairs, of which `Graph/LegendViewModel`'s arrives in milestone 8:

| View model                        | Region                                                   |
|-----------------------------------|----------------------------------------------------------|
| `Shell/MainWindowViewModel`       | Window chrome and title                                  |
| `Shell/MenuBarViewModel`          | File menu and counts                                     |
| `Shell/ToolbarViewModel`          | Search, lens chip, layouts, zoom, New Tag                |
| `Graph/GraphViewModel`            | The canvas: selection, hover, search, lens, zoom and pan |
| `Graph/GraphContextMenuViewModel` | The context menu                                         |
| `Graph/CanvasOverlayViewModel`    | Start and empty messages                                 |
| `Graph/LegendViewModel`           | The legend and hint bar                                  |
| `Sidebar/SidebarViewModel`        | The details sidebar                                      |
| `Editor/TagEditorViewModel`       | The tag editor dialogue                                  |
| `Dialogs/ConfirmDialogViewModel`  | Discard, delete and error prompts                        |
| `Toasts/ToastHostViewModel`       | The toast stack                                          |

Rows and chips are plain models under `Presentation/Models/`. `GraphCanvas` (custom drawing) lives in `Presentation/Controls/`.

`LayoutCoordinator`, a singleton in `Presentation/Common/`, owns the scene (§4.8). `GraphViewModel` exposes its `Scene`, `Kind` and `IsArranging`, and holds the viewport, the
selection and the hover. `GraphView` binds them to the canvas, shows a thin progress bar along its top edge while `IsArranging`, reports the canvas's size, passes the canvas's
requests to edit or delete to the view model, and focuses the canvas when the view model asks. `GraphContextMenuView` is a `ContextMenu`, set on the canvas's `ContentControl` in
`MainWindow`.

### 9.3 Toolbar (FR-8)

Left to right:

1. **Search box** ("Search tags…", with a clear button).
2. **Include child tags** check box.
3. **Result count**, while searching: `{n} match` or `{n} matches`, plus ` + {k} child` when child tags add any.
4. **Lens chip**, while a lens is open, after its own separator: `◆ {category}: {n} shown · {k} hidden` (the hidden part only when k > 0) and ×.
5. Separator, then **Layout:** Force-Directed, Hierarchical, Circular. The active one is highlighted; clicking it again re-runs it from scratch.
6. Spacer, then **−**, the zoom percentage, **+** and **Fit**.
7. Separator, then **+ New Tag**.

Items 5 and 6 are: the layout buttons, whose active one is highlighted and carries the tooltip "Click again to re-run this layout"; the zoom percentage, rounded half away from
zero, between buttons named "Zoom out" and "Zoom in" (drawn − and +); and **Fit**, with the tooltip "Fit the whole graph in view". Item 7 is the primary button. Items 1 to 4
arrive in milestone 8.

### 9.4 Dialogues

File pickers use `TopLevel.StorageProvider`. The tag editor (400 px wide) and confirmations (340 px) are modal. `Esc` cancels and `Enter` runs the main button, except that a
destructive button is never the default; §7.6 gives the editor's exceptions. Document shortcuts do nothing while a dialogue is open.

As built:

- **The file pickers** are the Windows common dialogues over the main window, titled by the system ("Open" and "Save As"): the app sets no title and no start folder. Both filter to
  "Tag graph" (`*.json`, the store's file pattern). Save As suggests the open file's name, or `tag-graph.json` (the store's default name) for an untitled graph; adds `.json` to a
  name typed without an extension; and asks before overwriting ("Confirm Save As"), where answering No returns to the picker. A chosen file with no local path counts as cancelled.
- **The discard prompt** is a modal window over the main window, 340 px wide and as tall as its content, fixed in size, with no taskbar button, titled with the app's name. It shows
  the heading "Discard unsaved changes?" over three buttons: **Save**, primary and the default (`Enter`), disabled when the graph has no tags; **Discard changes**, destructive and
  never the default; and **Cancel**, which answers `Esc`. Closing the window any other way is Cancel. With Save disabled, `Enter` does nothing: it never discards.
- **The delete prompt** is the same kind of window: the heading, cut after six lines so that a long name cannot push the buttons off, the detail of §7.6, then **Cancel** and
  **Delete**. It has no default button and takes the focus itself, so `Enter` does nothing until `Tab` reaches a button.
- **The tag editor** is the same kind of window, titled **Create Tag** or **Edit Tag**, sized and keyed as §7.6 says.

### 9.5 Keyboard Map

| Key                                                    | Action                                            |
|--------------------------------------------------------|---------------------------------------------------|
| `Ctrl+N`, `Ctrl+O`, `Ctrl+S`, `Ctrl+Shift+S`, `Alt+F4` | New, Open, Save, Save As, Exit                    |
| `Alt+F`                                                | File menu                                         |
| `Esc`                                                  | Close the open menu, then the lens                |
| `Delete`, `Enter` (canvas focused)                     | Delete (with confirmation), edit the selected tag |
| Menu key, `Shift+F10` (canvas focused)                 | The selected tag's context menu                   |
| `Tab`                                                  | Menu bar → toolbar → canvas → sidebar             |

A toolbar button keeps the focus after a click, as is usual in Windows, so `Delete` and `Enter` then need a click on the canvas first. A chip in the sidebar hands the focus to
the canvas, by click or key, so they act on the tag it selected. So does a delete that succeeds, as the sidebar and its button go with the tag.

### 9.6 Accessibility (NFR-8)

`GraphCanvas` is focusable. Its automation peer exposes the tags as a list; each item's name gives the display name, whether it is a category, and its parents. Selecting an item
selects the tag. Icon-only buttons have accessible names.

### 9.7 Strings (NFR-9)

All user-facing text lives in `Presentation/Resources/Strings.resx`. Application and Infrastructure return error *codes* with their parameters, and Presentation turns them into
text. TagStudio's US spellings (such as "Favorite") stay. From milestone 6, an architecture test fails on literal text in a view.

`Strings` is generated at build time from the resource file: `Presentation.csproj` marks `Strings.resx` with the MSBuild resource generator (`Generator` `MSBuild:Compile`), which
writes a public class `Strings` in `Erdmier.TagStudioTagEditor.Presentation.Resources` under `obj`, so nothing generated is checked in and a view or view model that names a
key the file lacks fails the build. A view binds with `{x:Static res:Strings.Key}`; code reads `Strings.Key`, and fills `{0}` and `{1}` with
`string.Format(CultureInfo.CurrentCulture, …)`. An underscore in a menu header marks its access key. `DocumentText` words a document's refusals and repairs from SDD §6.3 and §11.1.

The check is `LiteralTextTests` in `Tests.Architecture`. It parses every `.axaml` under `Views/` and fails on any `Text`, `Content`, `Header`, `Title`, `PlaceholderText`,
`Watermark`, `Tip`, `HelpText` or `AutomationProperties.Name`, or any element text, that holds a letter and is not a `{…}` expression; `Design.*` blocks are skipped, and a bare
symbol such as + or − passes. It does not see words inside a binding's `StringFormat`, so none is used for wording.

## 10. Rendering and Visual Design

### 10.1 Colours

One dark theme. Each value is a named brush in `Presentation/Styles/Colours.axaml`, and views use `{StaticResource …}`, never literals.

| Element                                  | Value                                                     |
|------------------------------------------|-----------------------------------------------------------|
| Canvas                                   | `#1A1A1E`, grid lines every 40 px at white 2.5%           |
| Menu bar / toolbar / sidebar             | `#111113` / `#1F1F23` / `#1F1F23`; borders `#2A2A2E`      |
| Controls                                 | fill `#28282E`, border `#3A3A40`, text `#B0B0B8`          |
| Active layout button                     | fill `#3A5A80`, border `#4A7AB0`, text `#C0D8F0`          |
| Text: primary / secondary / muted        | `#D4D4D8` / `#8B8B92` / `#6B6B72`                         |
| Tag fill / border / hover border / label | `#2C2C32` / `#55555E` / `#9A9AA6` / `#E4E4E8`             |
| Selected tag                             | white border 2.5 px, radial glow `rgba(140,170,220,0.22)` |
| Search match / child of a match          | border `#6B9FD4` / `#4F7099`, 2 px                        |
| Lens accent                              | `rgb(212,178,106)`                                        |
| Primary button                           | fill `#2D6B3F`, border `#3A8A50`, text `#C0E8C8`          |
| Destructive button                       | fill `#6A2020`, border `#8A3030`, text `#F0A0A0`          |
| Help text                                | `#5A5A62`                                                 |
| Chosen disambiguation radio / shown eye  | text `#A0C8F0`; the eye's fill `#2F3A4A`                  |
| DISAMB marker in the sidebar             | `#6B9FD4`                                                 |
| Toast, success (fill · border · text)    | `#1A3A2A` · `#2A6A3A` · `#A0F0B0`                         |
| Toast, warning                           | `#4A3A1A` · `#7A6020` · `#F0D080`                         |
| Toast, error                             | `#4A1A1A` · `#7A2020` · `#F0A0A0`                         |

**Typography**: the platform UI font (Segoe UI Variable or Segoe UI). Section labels 10 px bold upper-case with 0.8 px letter spacing; body 12 px; dialogue titles 14 px semibold;
tag labels 11 px semibold.

### 10.2 Tags

- **Regular**: a pill 30 px tall, 1.2 px border, centred label.
- **Category**: corner radius 5 px, 2 px border, and a ◆ (10 px, white 60%) centred 7.5 px above the box.
- **Hidden**: dashed border (4 on, 3 off).
- **Selected, hovered**: a glow behind the box, a radial gradient that is solid out to 30% of a circle of 1.3 × the tag's longer side and then fades to clear; the border takes
  the colour in §10.1, and a selected tag's is 2.5 px.
- **Dimming**: with a tag selected, tags linked to neither it nor the hovered tag drop to 15%; while searching, tags that are not highlighted drop to 15%.
  A hovered tag alone dims no tags, only its links (§10.3). Dimmed tags are drawn first, as one group, each shape at 15%, and the rest after them in order (§10.4).

### 10.3 Links and the Lens

Each link runs from the edge of the child's outline to the edge of the parent's, found by searching along the curve for where it crosses each rounded rectangle (port `insideNode`
and `crossing`). When the tags overlap, nothing is drawn.

- **Arrowhead**: a filled triangle 11 px long, 0.42 rad half-angle, its tip 1 px outside the parent's outline and pointing along the line as it arrives. The line stops 30% of the
  way into it. Drawn only above 5% opacity.
- **Disambiguating link**: dashed (6 on, 3 off).

| State (first that applies)         | Colour             | Opacity | Width  |
|------------------------------------|--------------------|---------|--------|
| Link of the selected tag           | `rgb(130,180,255)` | 90%     | 2 px   |
| Link of the hovered tag            | `rgb(180,180,210)` | 80%     | 1.8 px |
| Searching, both ends highlighted   | `rgb(130,170,230)` | 40%     | 1.2 px |
| Searching, otherwise               | `rgb(160,160,180)` | 4%      | 1.2 px |
| Another tag is selected or hovered | `rgb(160,160,180)` | 3%      | 1.2 px |
| Resting                            | `rgb(160,160,180)` | 8%      | 1.2 px |

With a lens open, these replace the table above and the dimming in §10.2:

| Element                                         | Drawing                                                    |
|-------------------------------------------------|------------------------------------------------------------|
| The category / members                          | Lens outline, 3 px / 2 px, full opacity                    |
| Opted-out tags                                  | 55% opacity, with an eye-off badge on the top-right corner |
| Other tags in reach / all other tags            | 30% / 12% opacity                                          |
| Link: both ends in reach, child end on path     | Lens accent, 70%, 1.8 px                                   |
| Link: both ends in reach, child end not on path | Lens accent, 20%, 1.2 px                                   |
| Any other link                                  | 3%; at least 45% when hovered                              |

### 10.4 The Graph Control

`GraphCanvas` is a custom `Control` that overrides `Render(DrawingContext)`. Draw order: background and grid, links, tags (each tag's glow, box and marker, then all the labels).
The types below sit in `Presentation/Controls/`, and all but `GraphCanvas` and `GraphViewport` are `internal`:

- `GraphViewport` (public, pure) holds zoom and pan, `screen = graph × Zoom + Pan`, converts between screen and graph coordinates, and zooms about a point.
- `GraphPalette` holds the brushes, read once from `Colours.axaml`; `DrawingPens` the pens, made once per zoom and shared by state.
- `SceneDrawing` is built once per scene: a `DrawnTag` (box, label, marker, glow) for each tag that has a position and a size, and a `DrawnLink` (its `LinkPath` curve, with the
  line and arrowhead for the current zoom) for each link that has something to draw.
- `GraphHighlight` works out from the selected and hovered tags which links stand out and which tags dim; a tag that is not in the graph counts as none.
- `LinkPainter` and `TagPainter` draw them. `TagOutline` is the rounded-rectangle test, shared by drawing and hit testing, and `TagHitTester` finds a tag through a `SpatialGrid`
  (the layout's, now public) of 128-unit cells over the tags' boxes. `GraphCanvasInput` turns the pointer into hover, selection, zoom and pan, and it and the keys into
  requests to edit or delete the selected tag (§7.3).

How it draws:

- One transform applies zoom and pan. Labels scale with zoom; line widths, dashes and arrowheads are divided by the zoom so they keep their on-screen size.
- **Links are one mesh** of triangles, which Skia hands to the GPU; stroking each link on the CPU took most of a frame at 2,000 links. A line is a strip with a rim one pixel wide
  that fades out, in place of antialiasing, so a link's edge differs slightly from a stroked one (92–98% of pixels within 2 of 255, over 99% within 4). The mesh is
  rebuilt when the zoom, the highlight or the scene changes, or when a pan leaves its margin of 500 screen pixels past the visible area; a pan inside it draws the same mesh. The UI
  thread and the render thread share a mesh, and the last to let go frees it. Dashes are a repeating shader along the line, so a dashed link costs what a plain one does; dashed
  links are drawn over plain ones. A link's curve is cut into as many straight steps as its bend needs to stay within 0.3 px.
- **Labels** are laid out once for a scene (`TextLayout`); `FormattedText` laid them out again at every draw. The labels of each 512-unit cell are joined into one `GlyphRun`
  (`LabelBatch`), and drawn only when their cell is in view and the text is 4 px or more on the screen.
- **The glow** and a tag's other parts are drawn with the tag, and culled by the glow's square, which holds them all.
- **Dimmed tags** are drawn first as one group, each shape at 15%, then the others in order (Appendix A). Only a selection dims tags.
- **What is cached.** For a scene: the `SceneDrawing`, with every label laid out, and the hit tester. For a zoom: the pens, and each link's line and arrowhead. For a highlight: the
  dimmed and undimmed label batches. A pan changes none of these.
- **Hit testing** uses the rounded-rectangle test in graph coordinates, topmost (last in graph order) tag first.
- **Invalidation**: a change of scene, viewport, selected tag or hovered tag calls `InvalidateVisual`. Hover changes redraw only when the hovered tag changes.

### 10.5 Rendering Performance (NFR-4)

Skip tags and links outside the visible area; skip labels below 4 px on screen; share pens per state rather than making one per link; find the tag under the pointer through a
uniform grid over the tags' boxes. The app composes through DirectComposition with a flip swap chain (`Program.cs`), falling back to WinUI composition and then a redirection
surface: Avalonia's default, WinUI composition, waits for extra refreshes on each frame. DirectComposition rules out acrylic, which the app does not use.

Milestone 5 measured the real `GraphCanvas` on 1,000 tags and 2,000 links, in Release: an i7-11370H with an Iris Xe GPU, a 120 Hz screen, a 1920 × 1009 canvas at 100% scaling,
10 s a case, the first 5 frames dropped. Frame time in ms, median / 95th percentile, against a goal of 16.7 / 20:

| Case              | First attempt (strokes, `FormattedText`, default composition) | Built                  |
|-------------------|---------------------------------------------------------------|------------------------|
| Pan, fitted zoom  | 66.7 / 114                                                    | 4.8 / 9.0, 5.7 / 11.0  |
| Zoom, ×1.08 steps | 58.9 / 83                                                     | 4.4 / 9.1, 3.4 / 5.5   |
| Pan, selected tag | 51.0 / 82                                                     | 4.8 / 11.9, 5.0 / 8.4  |

"Built" gives two runs. Three changes were needed: links as one mesh, labels laid out once, and the composition mode. Without the composition mode the medians were 17.0 / 17.2 /
24.9 (pan, zoom, selected); with the old drawing, even in the new mode, 52.9 / 41.1 / 42.4. Joining labels into batches is headroom: without it the medians were 8.4 / 4.9 / 7.6.
About 1% of pan frames take about 30 ms, unexplained. Rebuilding the mesh, which a zoom step does on the UI thread, takes under 13 ms at the median for Force-Directed, Circular and
Hierarchical, dashed or not, at 10% to 300%. Hierarchical at 10% is the slowest, and on a slower run takes 18–31 ms. Not measured: frames in routed or heavily dashed graphs,
other graph sizes, screens scaled above 100%, resizing, remote desktop and other machines. The speed is measured once, by hand, not asserted by a test: headless drawing runs on
the CPU, so it would measure the wrong thing.

## 11. Errors and Logging

### 11.1 Errors

Expected failures are `ErrorOr` errors with stable codes; the UI shows them as toasts. `DocumentText` words a document's error toasts, and `TagCommands` the `Tag.*` ones. A toast
names a file by its name, not its path; a code from an open that §6.3 does not list reads as `GraphFile.ReadFailed`; and nothing a toast shows, a tag's name or a file's name, is
logged.

| Code                                              | Shown as                                                                   |
|---------------------------------------------------|----------------------------------------------------------------------------|
| `GraphFile.*` (§6.3)                              | Error toast: `Couldn't open "{file}": {message}`                           |
| `GraphFile.ReadFailed`                            | Error toast: `Couldn't read "{file}".`                                     |
| `GraphFile.WriteFailed`                           | Error toast: `Couldn't save: {reason}`. The graph stays modified.          |
| The demo graph cannot be loaded                   | Error toast: `Couldn't load the demo graph.`; logged at Error by its code  |
| `Tag.BuiltIn`, `Tag.NotFound`, `Tag.NameRequired` | Never reachable; logged at Warning; toast: `Couldn't change the tag.`      |

**Unexpected exceptions** (NFR-7) are logged at Error. `CrashHandler` then shows an error dialogue that offers to save the graph to the Recovery folder, and closes the app. It
catches exceptions on the UI thread, in unobserved tasks and in `AppDomain.UnhandledException`; where no dialogue can be shown, it writes the recovery file without asking. The
recovery file is an ordinary graph file.

### 11.2 Logging

Serilog behind `Microsoft.Extensions.Logging`, writing `Logs\app-yyyyMMdd.log`, rolling daily, seven files kept, every line stamped in UTC.

- **Information**: a graph opened or saved (tag and link counts); each layout's kind, size and duration.
- **Warning**: a refused file, repairs made on open (by kind and distinct count only, never the subject, which can be a tag's name), a failed save.
- **Error**: unexpected exceptions.

Tag names, aliases and file contents are never logged: a tag library is personal.

## 12. Testing

### 12.1 Test Projects

| Project                            | Covers                                                                                                                                                                                                                                                                    |
|------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `Domain.Tests.Unit`                | One test per rule in §5.3; category parity; search; lens; the layouts and their invariants; Fit; the opt-in performance test                                                                                                                                              |
| `Application.Tests.Unit`           | Handlers, validators and pipeline behaviours                                                                                                                                                                                                                              |
| `Infrastructure.Tests.Integration` | The JSON store against a temporary folder; the composition; logging                                                                                                                                                                                                       |
| `Presentation.Tests.Unit`          | View models with a substituted `IMediator`; views and acceptance scenarios on the headless platform (`AcceptanceTests`, §12.4)                                                                                                                                            |
| `Tests.Architecture`               | Layer direction and the composition-root exception; one type per file; file-scoped namespaces that mirror folders; nothing but the `.csproj` at a project root; every message returns `IErrorOr`; view pairing; no literal text in a view; `MainWindow.axaml` ≤ 100 lines |

xUnit v3 on Microsoft.Testing.Platform, with Shouldly and NSubstitute. Run with `dotnet test --solution Erdmier.TagStudioTagEditor.slnx`.

The headless platform runs real Skia drawing (`UseHeadlessDrawing = false`), so a test can read back the pixels a control painted, through `RenderedFrame`.

**Headless UI tests** go through `HeadlessSession`, over the plain `Avalonia.Headless` package. `Avalonia.Headless.XUnit` 12.2 is built against xUnit v3 3.2.2 and throws
`MissingMethodException` on the 4.x this solution uses.

### 12.2 Parity and Baseline Fixtures

`Tests/Domain.Tests.Unit/Fixtures/category-parity.json` holds 300 random graphs with TagStudio's own answers: 3–14 tags; 35% categories; any ordered pair linked with 18%
probability, loops included; each tag excluding each category with 20% probability. The Python script beside it, `generate_category_parity.py` (standard library only), builds
the file from a fixed seed, so every run gives identical bytes. It downloads the one pinned 9.6.4 file that holds `FieldContainers.get_tag_categories`, refuses to go on unless
the file's SHA-256 matches the constant in the script, and, with `ast`, compiles and runs only that function against stand-ins for TagStudio's library and tags (PySide6 is not
needed). TagStudio's source is never stored in this repository. The script is re-run only when the pinned release changes. The C# port must match all 300, including the
uncategorised group, and `CategoryParityTests` also asserts the file's `tagStudioVersion` is `9.6.4`. The fixture's graphs are too small to reach the 1,024-step
cut-off, which a unit test covers.

**Layout baselines.** `Tests/Domain.Tests.Unit/Fixtures/layout-baseline.json` and `hierarchical-baseline.json` hold what the prototype's own layouts did on a 1280 × 700 canvas. The
Node script beside them, `generate_layout_baseline.mjs` (no dependencies), reads the prototype from `Docs/UserInterfaceDesign/` and runs only the sections of it between its comment
markers; none of the prototype's code is copied into this repository. Every run gives identical bytes, and the script is re-run only when the prototype's layouts or the recipe
change. A label is 6.2 px a character, as in §14.2's measurements, and the category IDs of each tag are handed to the prototype in ID order, as the port uses them: their order
changes the last digit of a sum, which these layouts amplify.

- `layout-baseline.json`: the 50 random graphs of §12.3 item 4, from `mulberry32` seeds 1 to 50 and the recipe above (3–14 tags, 35% categories, links 18%, exclusions
  20%), each with the number of lines the prototype's Force-Directed and Hierarchical layouts leave running through tags.
- `hierarchical-baseline.json`: six graphs (seeds 6, 7, 11, 13, 41 and 44; 8–25 tags) from a loop-free recipe of their own, each with the width of every tag stated outright and the
  prototype's Hierarchical positions and routes. The C# layout must reproduce them to within 0.01 px (§12.3 item 4).

### 12.3 Automated Checks

1. **Category parity**: §12.2.
2. **Domain rules**: one test per rule.
3. **File format**: a round trip keeps every field; each refusal and repair in §6.3; files with `positions` or `entryCount` open and are saved without them; `demo-tag-graph.json`
   opens.
4. **Layout invariants**, on the demo graph and on 50 random graphs from a fixed seed (§12.2):
    - No two tags closer than 24 px, or 60 px when linked (all layouts).
    - No link through a tag other than its own ends: Force-Directed and Hierarchical. Strict on the demo graph, laid out on a 1280 × 700 canvas, where the prototype itself leaves
      one at some other sizes. On random graphs see D16, which compares the totals over the 50 graphs, not each graph: one graph's count can flip on the last digit of a cosine.
    - Hierarchical on the demo graph: at most 9 crossings.
    - The same input gives the same output.
    - A warm run after a rename, an Is Category change, a deletion and an added child: unaffected tags move ≤ 15 px on average and ≤ 40 px at most (§14.2, C14).
    - The packed scans of §8.8 give the same positions, bit for bit, as an all-pairs version kept in the test project, fresh and warm.
    - Hierarchical matches the prototype's positions and routes on the six baseline graphs. Invariants alone let three of its steps be deleted unnoticed.
5. **Fit**: never below 50%, and no tag under the legend unless the zoom is at 50% or the 20 steps of §8.7 are used up.

### 12.4 Acceptance Scenarios

Headless where possible; milestone 9 also runs all ten in the real app. `AcceptanceTests` runs AS-1 to AS-5 and AS-7 to AS-9, in a shown `MainWindow` over the real services and
a temporary folder, with only `IDialogService` substituted, and with real clicks and keys (`AcceptanceHost`). Where a scenario needs the tag editor, the substitute hands over to
the real `DialogService`.

| ID    | Scenario                                                                                                                                         |
|-------|--------------------------------------------------------------------------------------------------------------------------------------------------|
| AS-1  | Start-up shows "No graph open" and the three buttons; Close and Save are disabled.                                                               |
| AS-2  | Load Demo shows 28 tags and 28 relationships, fitted.                                                                                            |
| AS-3  | Adding an alias moves nothing; Is Hidden changes only that tag's outline; renaming re-runs the layout without changing the zoom.                 |
| AS-4  | Selecting a tag near the right edge pans it clear of the sidebar; double-clicking it opens the editor.                                           |
| AS-5  | Choosing a second disambiguating parent replaces the first; the preview reads "Name (Shorthand)".                                                |
| AS-6  | Right-clicking Jinx offers "Category Lens: Character". The Series lens reports 10 shown and 1 hidden (Jinx), drawn faded with the eye-off badge. |
| AS-7  | Editing then New asks to discard changes; after Save, New does not ask.                                                                          |
| AS-8  | Save, Close, then Open restores the same tags and links.                                                                                         |
| AS-9  | Opening a JSON file that is not a tag graph shows the refusal and leaves the graph unchanged.                                                    |
| AS-10 | The wheel zooms around the cursor; Fit returns to the fitted view; the − button goes below 50%.                                                  |

## 13. Milestones, Build and Release

### 13.1 Epic 1 (MVP)

Each milestone gets a plan (and a spec when it needs one) under `Docs/`.

| # | Milestone           | Delivers                                                                                                                                             |
|---|---------------------|------------------------------------------------------------------------------------------------------------------------------------------------------|
| 1 | Foundation          | Solution wiring, central packages, layer DI, logging, the chrome-only window, the test projects and architecture tests. **Done** with this document. |
| 2 | Domain model        | Tags, links, `TagGraph` and its operations, categories, inheritance, search, lens; `Domain.Tests.Unit`; the parity fixtures                          |
| 3 | Graph file          | `IGraphStore`, `JsonGraphStore`, validation and repair, the demo graph, the Documents and Editing slices                                             |
| 4 | Layout engine       | The three layouts, warm runs, Fit, `BackgroundBehaviour`, the performance work in §8.8 and its first figures                                         |
| 5 | Graph canvas        | Colours, `GraphCanvas`, viewport, hit testing, hover and selection, `LayoutCoordinator`, Load Demo, 60 fps at 1,000 tags                             |
| 6 | Shell and documents | Menu bar, toolbar, start messages, dialogues, toasts, the document lifecycle, string resources                                                       |
| 7 | Editing             | Sidebar, tag editor, context menu, delete                                                                                                            |
| 8 | Search and lens     | Search, the lens, the legend and hint bar                                                                                                            |
| 9 | Finish              | Accessibility, crash recovery, app icon, publish, manual test plan, NFR measurements, all acceptance scenarios                                       |

### 13.2 Epic 2

The TagStudio library store (§6.5), and the first published release.

### 13.3 Build and Release

Debug builds run from Rider (`Presentation` run configuration) or `dotnet run`. Releases are a self-contained single-file `win-x64` executable (D10), versioned by `Version` in
`Directory.Build.props`. It is neither trimmed nor compiled ahead of time: `ValidationBehaviour` uses `dynamic`, and FluentValidation and `ViewLocator` use reflection.

## 14. Decisions, Conflicts and Risks

### 14.1 Decisions

All are settled except D13, which is deferred to Epic 2. D1–D3 came from the owner's instructions or scaffold; the owner confirmed the rest on 2026-12-09.

| #   | Decision                                | Choice                                                                                 | Why                                                                                                                                                                                       |
|-----|-----------------------------------------|----------------------------------------------------------------------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| D1  | Target framework                        | **.NET 11**                                                                            | The owner's instruction. Supported to 14 Nov 2028, the same as .NET 10.                                                                                                                   |
| D2  | Avalonia version                        | **12.2.1**                                                                             | The latest stable, and the first line with the Fluent 2 theme the scaffold uses.                                                                                                          |
| D3  | MVVM library                            | **CommunityToolkit.Mvvm**                                                              | In the scaffold, and used by the owner's other projects.                                                                                                                                  |
| D4  | Undo and redo                           | Not in the MVP                                                                         | Immutable graphs and edit commands already leave room for it.                                                                                                                             |
| D5  | Save As                                 | Add it (`Ctrl+Shift+S`)                                                                | Save with no file needs the dialogue anyway.                                                                                                                                              |
| D6  | Discard prompt                          | Save / Discard changes / Cancel                                                        | The Windows convention.                                                                                                                                                                   |
| D7  | New graph contents                      | Empty                                                                                  | Matches the prototype; a library will bring its own built-ins.                                                                                                                            |
| D8  | Panning                                 | Also left-drag on empty canvas                                                         | Easy to discover, and harmless because tags cannot be dragged.                                                                                                                            |
| D9  | Window chrome                           | Standard title bar                                                                     | Snap layouts and accessibility come free.                                                                                                                                                 |
| D10 | Distribution                            | Self-contained single-file `.exe`, not AOT                                             | No installer or runtime needed; §13.3 says why not AOT.                                                                                                                                   |
| D11 | Large-graph threshold                   | None: one exact algorithm at every size                                                | §8.8. Every filter only rejects pairs that cannot matter, so the scans are exact and no approximation is needed. If performance proves a problem, an approximate algorithm above a threshold is a possible future solution.  |
| D12 | SQLite access (Epic 2)                  | `Microsoft.Data.Sqlite` with hand-written SQL                                          | The schema belongs to TagStudio: EF Core's migrations are no use, and its model would drift.                                                                                              |
| D13 | Library also open in TagStudio (Epic 2) | **Deferred to Epic 2.** Suggested: read-only with a warning                            | TagStudio's `main` keeps a tag cache (`tag_cache.py`; 9.6.4 has none), so it may not notice, or may overwrite, another program's writes. To be verified in Epic 2.                        |
| D14 | Version pin (Epic 2)                    | One build per TagStudio release                                                        | One set of fixtures and one schema to trust per release.                                                                                                                                  |
| D15 | Circular layout breaks the minimum gaps | Grow the radius until they hold                                                        | The spec's rule was not met by the prototype; see §14.2.                                                                                                                                  |
| D16 | Lines through tags on random graphs     | Strict on the demo graph; on the 50 random graphs, no worse than the prototype's count | The spec's rule was not met by the prototype; see §14.2.                                                                                                                                  |

### 14.2 Conflicts Found

Between the design spec and the prototype, within the spec, and with TagStudio itself (C10–C12). The spec wins unless noted.

| #   | Conflict                                                                                                                                                                                                                           | Resolution                                                                        |
|-----|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-----------------------------------------------------------------------------------|
| C1  | The spec says every layout meets the gaps and that the prototype passed. On the demo graph the prototype's Circular layout leaves tags 15 px apart (needs 24) and linked tags 19 px apart (needs 60).                              | D15                                                                               |
| C2  | The spec says no Force-Directed link crosses a tag on 50 random graphs. With the §12.2 generator, the prototype left 14 such lines, on 12 of 50 graphs (Hierarchical on none): the 40-round settle can run out, and dense graphs may have no solution. | D16                                                                               |
| C3  | The spec requires 500 tags in 2 s from a faithful port; the prototype takes seconds at 100.                                                                                                                                        | §8.8                                                                              |
| C4  | The prototype draws a *resting* disambiguating link solid (it dashes only above 8% opacity); the spec says dashed.                                                                                                                 | Always dashed                                                                     |
| C5  | The prototype skips the discard prompt when the graph has no tags; the spec always asks.                                                                                                                                           | Always ask (§7.2)                                                                 |
| C6  | The prototype hit-tests a box 2 px larger than the tag; the spec uses the rounded rectangle.                                                                                                                                       | Rounded rectangle                                                                 |
| C7  | The prototype's delete prompt adds "Files keep existing but lose this tag."                                                                                                                                                        | Left out: the MVP has no files. Epic 2 restores it.                               |
| C8  | The prototype subtracts 44 px from the canvas height.                                                                                                                                                                              | Not ported: a prototype quirk                                                     |
| C9  | The scaffold pins `Avalonia.Themes.Fluent2` 12.0.3, which was never published, and bundles the Inter font; the spec wants Segoe UI.                                                                                                | 12.2.1; Inter removed                                                             |
| C10 | The design spec and SDD cite `tile_list.py` and `tag_cache.py` for 9.6.4; they exist only on `main`.                                                                                                                               | The 9.6.4 equivalents are cited.                                                  |
| C11 | R-6 clears a deleted tag from other tags' exclusions. TagStudio's `main` does so; 9.6.4's `Library.remove_tag` does not.                                                                                                           | R-6 stands: this app can reuse the highest ID, so a stale one could bind wrongly. |
| C12 | 9.6.4 ignores a disambiguating parent whose ID is 0 (`if tag.disambiguation_id:`).                                                                                                                                                 | R-3 stands: tag 0 is a parent like any other.                                     |
| C13 | The prototype reads a flag like JavaScript: `"isCategory": "yes"` or `1` is true.                                                                                                                                                  | Only `true` is true. The prototype itself only ever writes `true` or `false`.     |
| C14 | The spec's warm run lets unaffected tags feel every force but centring, yet §12.3 allows them ≤ 15 px on average and ≤ 40 px at most. On 101 edits to the demo, the prototype's forces fail that 95 times (17.5 px with no edit).  | Unaffected tags feel only the pull home (§8.6): 95 of 101 pass.                   |

The measurements behind C1–C3 and C14 ran the prototype's own layout code in Node, with label widths estimated at 6.2 px a character, so treat the figures as close, not exact.

### 14.3 Risks

| Risk                                                  | Likelihood        | Mitigation                                                                                    |
|-------------------------------------------------------|-------------------|-----------------------------------------------------------------------------------------------|
| Layouts miss NFR-1                                    | Low, now measured | §8.8's data structures; 1.57 s at worst on 500 tags and 1,000 links, against the 2 s budget   |
| The port's layouts differ subtly from the prototype's | Medium            | Test invariants, not coordinates (except Hierarchical's baselines); §8.1's determinism rules  |
| TagStudio changes its tag rules                       | Medium            | Pinned to 9.6.4; parity fixtures regenerate from source                                       |
| Custom-drawn canvas is poor for screen readers        | Medium            | The automation peer (§9.6), tested headless                                                   |
| Rendering misses NFR-4 on another machine             | Low               | §10.5's mesh, label batches and swap chain; 5 ms median on 1,000 tags, measured once, by hand |
| The composition mode misbehaves on another machine    | Low               | Falls back to WinUI composition, then a redirection surface (§10.5); untried remotely         |
| Avalonia.Headless lags behind xUnit                   | Low               | `HeadlessSession` isolates it in one file                                                     |
| Editing a live library loses data (Epic 2)            | Medium            | Version pin, backup, one transaction, change detection (§6.5)                                 |

## Appendix A: Rulings

Decisions taken while writing and building the design, and what each costs if wrong.

| Ruling                                                                                                            | Cost if wrong                                     |
|-------------------------------------------------------------------------------------------------------------------|---------------------------------------------------|
| The product is *TagStudio Tag Editor*, from the repository name.                                                  | A rename before release.                          |
| The owner's four-layer scaffold replaces the spec's four-project split; layouts live in Domain.                   | Moving one folder into its own project.           |
| `Domain.Tests.Unit` is created with the first domain type, since an empty xUnit v3 project fails the test run.    | None.                                             |
| Search, lens and categories are Domain functions, not Mediator slices.                                            | Wrapping a few functions.                         |
| The window is 1280 × 800, and at least 960 × 600.                                                                 | Two numbers.                                      |
| A resize waits 150 ms before re-running the layout.                                                               | One number.                                       |
| Tag names never appear in the log.                                                                                | Harder diagnosis of a user's problem.             |
| `HeadlessSession` over `Avalonia.Headless`, rather than downgrading xUnit.                                        | Rewriting one file.                               |
| The design spec, the prototype and the demo file are kept in `Docs/UserInterfaceDesign/` as read-only references. | Deleting them.                                    |
| A file holding text that cannot be decoded is refused.                                                            | One decoding step.                                |
| A tag whose ID is above `int.MaxValue` is skipped, with the usual repair.                                         | Wider IDs throughout. TagStudio never gets there. |
| The log may hold a file's path, inside an error's reason, but never its contents.                                 | Dropping one log parameter.                       |
| Saving an empty graph is allowed in the store; the UI disables Save (§6.2).                                       | One validator.                                    |
| In a warm run, unaffected tags feel only the pull home (§8.6, C14); the owner saw this before milestone 4 began.  | One condition in the force loop.                  |
| Depths skip each link that closes a loop, then take the longest chain (§8.4).                                     | Other rows for graphs with loops.                 |
| D16 compares totals over the 50 graphs.                                                                           | One assertion.                                    |
| "No line through a tag on the demo" is tested at 1280 × 700 only (§12.3).                                         | One number.                                       |
| A canvas side below 1 counts as 1 (§8.1).                                                                         | One line.                                         |
| The speed budget is asserted only by the opt-in test (§8.8).                                                      | One condition.                                    |
| The circle's first tag is at the top (§8.5); the prototype starts half that tag's share further round.            | One line.                                         |
| The baseline script hands the prototype its category IDs in ID order (§12.2).                                     | A stricter test.                                  |
| Hierarchical is also pinned to the prototype's positions on six graphs, although §14.3 prefers invariants.        | One fixture.                                      |
| Fit keeps the 20 legend steps of §8.7, so a small graph can, rarely, keep a tag under the legend above 50%.       | One constant.                                     |
| Repulsion, the overlap passes and line clearing scan packed arrays, not grids (§8.8).                             | Speed, far past 500 tags.                         |
| Load Demo is in the File menu from milestone 5, so a graph can be seen before the shell exists.                   | One menu item.                                    |
| Opening a graph blanks the canvas until its first layout (NFR-3, §4.8).                                           | One assignment.                                   |
| A touchpad's fractional wheel step zooms by that fraction (§7.3).                                                 | One line.                                         |
| Search and lens drawing wait for milestone 8, though §10.2 and §10.3 describe them.                               | Doing it in milestone 8.                          |
| Dimmed tags are drawn as one group before the others (§10.4).                                                     | One loop.                                         |
| `SpatialGrid` is public, so hit testing shares the layout's grid (§10.5).                                         | One keyword.                                      |
| No `IUiDispatcher` until something needs it (§4.5).                                                               | One interface.                                    |
| 60 fps is measured by hand and recorded in §10.5, not asserted by a test.                                         | A slowdown could go unseen.                       |
| Links are one Skia mesh, so their antialiasing differs slightly (§10.4).                                          | One commit; 15 fps on 1,000 tags.                 |
| The app uses DirectComposition, which rules out acrylic; it uses none (§10.5).                                    | Six lines in `Program.cs`.                        |
| The window will not close while a file is being opened or saved (§6.4).                                           | One condition.                                    |
| Toasts for New, Close, Load Demo, Open and Save use the prototype's wording; cancelling shows none (§7.8).        | A few strings.                                    |
| A toast is cut after six lines (§7.8).                                                                            | One number.                                       |
| "1 tags · 0 relationships" stays as this document words it (NFR-9).                                               | One string.                                       |
| `DocumentService` holds the File commands itself (§4.5, §6.4).                                                    | Moving six methods.                               |
| The main window will not close while the editor or the delete prompt is open, even by signing out (§6.4).         | One condition.                                    |
| The context menu stays on the screen but may reach past the window's edge, as Windows menus do (§7.4).            | A custom popup.                                   |
| The search and lens parts of the menu and sidebar wait for milestone 8 (§7.4, §7.5).                              | None.                                             |
| Edits run one at a time with the File commands, in place of guards against an edit during a load or save (§4.8).  | Restoring one commit's code.                      |
| `Enter` in the parent search adds the first match, and never saves (§7.6).                                        | One key handler.                                  |
| A toolbar button keeps the focus after a click; a sidebar chip hands it to the canvas (§9.5).                     | One line.                                         |
| Aliases are left as they were unless their text is touched, since one may hold a comma (§7.6).                    | One condition.                                    |
| A new tag is not selected, and the view does not move to it (§7.6).                                               | One line.                                         |
| The sidebar is not animated, and its buttons have no emoji (§7.5).                                                | A few lines of XAML.                              |

## Appendix B: Constants

| Constant                                            | Value                                                                |
|-----------------------------------------------------|----------------------------------------------------------------------|
| Built-in tag IDs / first user ID                    | 0–998 / 1000                                                         |
| Node height / minimum width / label padding         | 30 / 50 / 32 px                                                      |
| Category corner radius                              | 5 px                                                                 |
| Minimum gap: unrelated / linked                     | 24 / 60 px                                                           |
| Link bend                                           | min(0.15 × length, 60) px                                            |
| Arrowhead                                           | 11 px long, 0.42 rad half-angle, 1 px gap                            |
| Force spring length factor / repulsion cut-off      | 0.6 / 2.5 × spring length                                            |
| Link / category pull factors                        | 0.4 / 0.25                                                           |
| Centring pull                                       | 0.02 (vertical × max(1, W/H))                                        |
| Fresh run                                           | 300 iterations, temperature 0.08 W, decay 0.985                      |
| Warm run                                            | 40 iterations, temperature 0.01 W, anchor pull 1.0                   |
| Line-clearing margin                                | 12 px                                                                |
| Hierarchical row gap / placeholder width / band cap | 130 / 14 / 60 px                                                     |
| Hierarchical sweeps / swap rounds / clearing rounds | 12 / 30 / 40                                                         |
| Circular                                            | radius ≥ 0.38 × min(W, H); spacing per tag = width + 14; factor 1.15 |
| Zoom: manual / fitted                               | 10%–300% / 50%–300%                                                  |
| Zoom steps: wheel / buttons                         | ×1.08 or ×0.92 / ×1.15 or ×0.85                                      |
| Fit padding / legend margin / legend step           | 32 / 8 px / ×0.95 (20 tries)                                         |
| Sidebar width / selection clearance                 | 270 / 24 px                                                          |
| Resize pause / progress delay                       | 150 / 300 ms                                                         |
| Drag threshold for a pan                            | 4 px                                                                 |
| Hit-test cell / label batch cell / mesh margin      | 128 units / 512 units / 500 px                                       |
| Toast duration                                      | 3 s                                                                  |
