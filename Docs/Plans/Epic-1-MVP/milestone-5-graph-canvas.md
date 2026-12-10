# Milestone 5 — Graph Canvas Implementation Plan

**Date:** 2026-12-09

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task.
> Steps use checkbox (`- [ ]`) syntax for tracking. Tick each box in this file as the step is completed.

**Goal:** The app shows the demo graph as an interactive picture: laid out in the background, drawn as the SDD describes, and answering hover, click, zoom and pan.

**Architecture:** `LayoutCoordinator` decides when to lay a graph out, sends `ArrangeGraphQuery`, and publishes an immutable `GraphScene`. `GraphCanvas`, a custom-drawn control,
draws a scene through a `GraphViewport` and turns pointer input into changes of viewport, selection and hover. `GraphViewModel` joins the two. Geometry and styling decisions are
pure types, tested without pixels.

**Tech Stack:** .NET 11, C# 15, Avalonia 12.2, CommunityToolkit.Mvvm, Mediator, xUnit v3 + Shouldly + NSubstitute, Avalonia.Headless. No new packages.

**Spec:** [`Docs/Specs/1-tagstudio-tag-editor-master-design.md`](../../Specs/1-tagstudio-tag-editor-master-design.md): §4.8, §7.3, §8.6, §8.7, §9.1, §9.2 and §10. Read those a task
names before starting it. Drawing and input are ports of [`TagGraphApp.jsx`](../../UserInterfaceDesign/Prototype/TagGraphApp.jsx), lines 51–112 and 2154–2501: read the function
you port. The SDD wins over the prototype.

## Global Constraints

- One type per file, named after the type; file-scoped namespaces mirroring folders; nothing at a project root but the `.csproj`; `Common/GlobalUsings.cs` per assembly.
- XML docs on every public member in `Source/` (a missing one fails the build); British English; `[ Attribute ]` spacing; no inside whitespace in `<c>…</c>`; no
  `[ UsedImplicitly ]`. End every file with a newline.
- No new package. Every XAML file declares `x:DataType`. Every public `*ViewModel` has a `*View.axaml` at the parallel path, and vice versa. `MainWindow.axaml` stays ≤ 100 lines.
- `[ObservableProperty]` on `partial` properties; no hand-rolled INPC. Colours come from `Styles/Colours.axaml`, never literals. Never log a tag's name.
- Pure types (everything in `Models/`, and Task 2's) reference no Avalonia control and hold no mutable state.
- UI tests run through `HeadlessSession`. Never add `Avalonia.Headless.XUnit`, and never dispose the session.
- Shell commands via PowerShell; no background commands; no filesystem-wide searches. Close the app after running it.
- Commit each task automatically on `feat/milestone-5-graph-canvas` as `type(emoji): subject` with the *why* in the body, ending with
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Stage only the task's files.

**Commands used below**

- *Presentation tests:* `dotnet test --project Tests/Presentation.Tests.Unit/Presentation.Tests.Unit.csproj`
- *Domain tests:* `dotnet test --project Tests/Domain.Tests.Unit/Domain.Tests.Unit.csproj`
- *Architecture tests:* `dotnet test --project Tests/Tests.Architecture/Tests.Architecture.csproj`

## What Waits for a Later Milestone

| Part of the sections above                                                                                                           | Milestone |
|--------------------------------------------------------------------------------------------------------------------------------------|-----------|
| The toolbar (layout, zoom and Fit buttons), start messages, window title, counts, shortcuts, `Strings.resx`                           | 6         |
| The sidebar and panning clear of it; the context menu; double-click, `Enter` and `Delete`; `IDialogService`                           | 7         |
| Search and lens state and drawing (their rows in §10.2 and §10.3); the legend, so Fit's `Legend` is null; `Esc`                       | 8         |
| The automation peer                                                                                                                  | 9         |

Leave no hooks, parameters or comments for these.

## Review Focus

1. **A touchpad** sends many small wheel steps; each must not zoom a whole notch. Task 5, `AFractionOfANotchZoomsAFraction`.
2. **Edits faster than the layout** must forget no change and apply no stale result. Task 3, `AnEditDuringAWarmRunKeepsItsAffectedTags` and `AStaleResultIsDropped`.
3. **Losing the mouse mid-pan** (`Alt+Tab`) must not leave the view stuck to the pointer. Task 5, `LosingTheCaptureEndsThePan`.
4. **The selected or hovered tag vanishes** (deleted, or another graph opened) without the canvas dimming every tag. Task 4, `AMissingTagHighlightsNothing`; Task 6,
   `DeletingTheSelectedTagDeselects`.
5. **A minimised window** must not re-run the layout on a canvas of no size. Task 3, `ACanvasOfNoSizeIsIgnored`.

## Files

```text
Source/Presentation/
├── Styles/            Colours.axaml
├── Models/            GraphScene
├── Common/            ILabelMeasurer, LabelMeasurer, LayoutCoordinator
├── Controls/          GraphCanvas, GraphPalette, GraphViewport, GraphHighlight, LinkState, TagOutline, LinkPath, TagHitTester   (and any helper they need)
├── ViewModels/Graph/  GraphViewModel
└── Views/Graph/       GraphView
Tests/Presentation.Tests.Unit/
├── Common/            RenderedFrame, ManualTimeProvider, and any other helper
└── mirrors the folders above
```

Only these are `public`: `ILabelMeasurer`, `LayoutCoordinator`, `GraphScene`, `GraphViewport`, `GraphCanvas`, `GraphViewModel`, `GraphView`. The rest are `internal`, seen by the
tests through `InternalsVisibleTo`.

## Before Task 1 (controller)

- [x] Create `feat/milestone-5-graph-canvas` from `main`. If there is uncommitted work other than this plan and its `.slnx` entry, ask the owner first.
- [x] Commit this plan if it is not yet committed. Create `Docs/Ledgers/Epic-1-MVP/milestone-5-ledger.md` (rulings, plan defects, figures, outstanding items, incidents), register
  it in the `.slnx` under `/Docs/Ledgers/Epic-1-MVP/`, and commit. Copy the rulings at the end of this plan into it.

---

### Task 1: Colours, label widths and real pixels in tests

**Files:**
- Create: `Source/Presentation/Styles/Colours.axaml`, `Common/ILabelMeasurer.cs`, `Common/LabelMeasurer.cs`
- Modify: `Core/Views/App.axaml` (merge `Colours.axaml`), `Composition/ServiceCollectionExtensions.cs` (the measurer, a singleton), `Presentation.csproj`
  (`<InternalsVisibleTo Include="Erdmier.TagStudioTagEditor.Presentation.Tests.Unit" />`)
- Modify: `Tests/Presentation.Tests.Unit/Common/HeadlessAppBuilder.cs`, `HeadlessSession.cs`
- Create: `Tests/Presentation.Tests.Unit/Common/RenderedFrame.cs`
- Test: `Tests/Presentation.Tests.Unit/Styles/ColoursTests.cs`, `Common/LabelMeasurerTests.cs`, `Common/HeadlessSessionTests.cs`

**Interfaces:**
- Produces:

```csharp
public interface ILabelMeasurer { double WidthOf(string label); }   // 11 px semibold, in pixels
public sealed class RenderedFrame { public static RenderedFrame Of(Window window); public Color this[int x, int y] { get; } }   // test project
public static Task RunAsync(Func<Task> test);   // a second HeadlessSession overload, for async test bodies
```

**Rules:**
- Headless tests draw with real Skia, tried while writing this plan: `.UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })`.
  `window.CaptureRenderedFrame()` gives an `Rgba8888` bitmap. `Avalonia.Skia` already comes with `Avalonia.Desktop`.
- `HeadlessUnitTestSession` has no `Dispatch(Func<Task>)`; its async overload is `Dispatch<TResult>(Func<Task<TResult>>, CancellationToken)`.
- `Colours.axaml` holds **every** colour in §10.1 and the link colours and lens accent of §10.3, as `SolidColorBrush`es named `{Element}{Part}Brush`, such as `CanvasBrush`,
  `TagFillBrush`, `TagHoverBorderBrush`, `LinkSelectedBrush`, `ToastWarningTextBrush`. Link brushes carry their opacity; the "Any other link" lens row and arrowheads need none.
- The label font is the platform's default family.

- [x] **Step 1: Write the failing tests.**
  - `ColoursTests.EveryColourIsDefined`: a theory, one row per colour in §10.1, over the brush's key and colour, found from `Application.Current`.
  - `LabelMeasurerTests`: `ALongerLabelIsWider`; `AnEmptyLabelHasNoWidth`; `MeasuresSemiboldAtElevenPixels` (equals an Avalonia `FormattedText` of "Character" so styled).
  - `HeadlessSessionTests`: `DrawsRealPixels` (a window filled red gives a red pixel); `RunsAsyncTests` (after `await Task.Yield()` it is still on the UI thread).
- [x] **Step 2: Run the Presentation tests.** Expect a compile failure.
- [x] **Step 3: Implement.**
- [x] **Step 4: Run the Presentation tests, then the architecture tests.** Expect both to pass.
- [x] **Step 5: Commit.** `feat(✨): add the colours and label measuring`

### Task 2: The viewport, the link path and hit testing

**Files:**
- Create: in `Source/Presentation/Controls/`: `GraphViewport.cs`, `TagOutline.cs`, `LinkPath.cs`, `TagHitTester.cs`; `Source/Presentation/Models/GraphScene.cs`
- Modify: `Source/Domain/Layout/SpatialGrid.cs` (make it `public`, and tidy its XML docs for callers)
- Test: `Tests/Presentation.Tests.Unit/Controls/GraphViewportTests.cs`, `TagOutlineTests.cs`, `LinkPathTests.cs`, `TagHitTesterTests.cs`

**Interfaces:**
- Consumes: `Point2`, `NodeSize`, `LinkGeometry`, `FittedView`, `TagGraph`, `SpatialGrid`.
- Produces:

```csharp
public readonly record struct GraphViewport(double Zoom, double PanX, double PanY)   // screen = graph × Zoom + Pan
{
    public const double MinimumZoom = 0.1, MaximumZoom = 3, WheelIn = 1.08, WheelOut = 0.92;
    public static GraphViewport Default { get; }   // zoom 1, no pan
    public static GraphViewport From(FittedView view);
    public Point2 ToScreen(Point2 graph);
    public Point2 ToGraph(Point2 screen);
    public GraphViewport ZoomedBy(double factor, Point2 screenAnchor);   // clamped; the graph point under the anchor stays put
    public GraphViewport PannedBy(double dx, double dy);
}
public sealed record GraphScene(TagGraph Graph, IReadOnlyDictionary<int, string> Names, IReadOnlyDictionary<int, NodeSize> Sizes,
    IReadOnlyDictionary<int, Point2> Positions, IReadOnlyDictionary<TagLink, IReadOnlyList<Point2>> Routes);   // Positions may lack a tag, or hold one that has gone

internal static class TagOutline   // ports insideNode; `margin` grows the outline on every side and, up to the half-sizes, its corners
{
    public const double CategoryCorner = 5;
    public static double CornerOf(Tag tag, NodeSize size);   // 5 for a category, otherwise half the height
    public static bool Contains(Point2 point, Point2 centre, NodeSize size, double corner, double margin);
}
internal sealed class LinkPath   // a link's drawn curve, worked out once for a layout
{
    public static LinkPath? Create(GraphScene scene, TagLink link);   // null when there is nothing to draw
    public double Start { get; }   // where the curve leaves the child's outline, as a u of LinkGeometry.PointAt
    public double End { get; }     // where it meets the parent's outline: the arrow's tip
    public Point2 PointAt(double u);
    public double ArrowBase(double length);   // the u, walking back from End, first `length` away from the tip; Start when none is
}
internal sealed class TagHitTester(GraphScene scene) { public int? TagAt(Point2 graphPoint); }
```

**Rules:**
- `LinkPath` uses a margin of 1 px (so the tip stops 1 px outside); hit testing uses 0. Port `crossing` for `Start` and `End`.
- Nothing to draw: an end with no position or size, ends under 1 px apart, or `End <= Start`.
- `TagHitTester` gives the last tag in `Tags` order that holds the point, found through a `SpatialGrid`.

- [x] **Step 1: Write the failing tests.**
  - `GraphViewportTests`: `ConvertsThereAndBack`; `ZoomingKeepsTheAnchorStill` (zoom 1, pan (30, −20), ×1.08 about (200, 100): that screen point's graph position is unchanged
    within 1e-9); `ZoomStopsAtTheLimits` (10 and 0.001 give 3 and 0.1, and the anchor still holds); `ZoomingAtTheLimitMovesNothing`; `PanningMovesTheScreen`.
  - `TagOutlineTests`, all on a 100 × 30 tag at (0, 0): the corner point (49, 14) is outside a pill and inside a category; (49.9, 0) is inside; (50.5, 0) is outside at margin 0 and
    inside at margin 1.
  - `LinkPathTests`: `RunsEdgeToEdge` (child (0, 0), parent (300, 0), both 100 × 30: `PointAt(Start)` and `PointAt(End)` are each on the 1 px outline within 0.01, and `Start` <
    `End`); `OverlappingTagsHaveNoPath`; `AMissingPositionHasNoPath`; `TheArrowBaseIsItsLengthFromTheTip` (11 px within 0.05); `ARouteIsFollowed` (a routed link passes through
    its waypoint); `ACategoryEndUsesItsSquarerCorner` (a diagonal link's `End` differs when its parent is a category).
  - `TagHitTesterTests`: `FindsTheTagUnderThePoint`; `MissesARoundedCorner`; `TheTopmostTagWins` (two tags overlap: the later one); `EmptySpaceHasNoTag`;
    `ATagWithNoPositionIsNeverHit`.
- [x] **Step 2: Run the Presentation tests.** Expect a compile failure.
- [x] **Step 3: Implement.**
- [x] **Step 4: Run the Presentation, Domain and architecture tests.** Expect all to pass.
- [x] **Step 5: Commit.** `feat(✨): add the canvas geometry`

### Task 3: The layout coordinator

**Files:**
- Create: `Source/Presentation/Common/LayoutCoordinator.cs`, and any helper
- Modify: `Source/Presentation/Composition/ServiceCollectionExtensions.cs` (a singleton)
- Create: `Tests/Presentation.Tests.Unit/Common/ManualTimeProvider.cs` (a `TimeProvider` whose timers fire on `Advance`)
- Test: `Tests/Presentation.Tests.Unit/Common/LayoutCoordinatorTests.cs`

**Interfaces:**
- Consumes: `ISender`, `ArrangeGraphQuery`, `LayoutSignature`, `LayoutChanges`, `TagGraph.DisplayName`; Task 1's `ILabelMeasurer`; Task 2's `GraphScene`.
- Produces:

```csharp
public sealed partial class LayoutCoordinator : ObservableObject   // (ISender sender, ILabelMeasurer measurer, TimeProvider timeProvider, ILogger<LayoutCoordinator> logger)
{
    public GraphScene? Scene { get; }     // observable; null when nothing is open
    public LayoutKind Kind { get; }       // observable; Force-Directed at first
    public bool IsArranging { get; }      // observable; true once a layout has been awaited for 300 ms
    public event EventHandler? FitRequested;   // raised just after the Scene it applies to is set
    public Task OpenAsync(TagGraph graph, LayoutKind? kind);   // a null kind keeps the current one
    public void Close();
    public Task EditAsync(TagGraph graph);
    public Task SwitchToAsync(LayoutKind kind);   // also re-runs the current kind
    public Task ResizeAsync(double width, double height);
}
```

**Rules, beyond §4.8 and §8.6:**
- It is called on the UI thread only, and uses no `ConfigureAwait(false)`: every `await` resumes there. Each task ends when its layout is applied, dropped or not needed. A
  cancelled layout ends it quietly; any other exception faults it. An `ErrorOr` error is logged at Warning and leaves the scene as it is.
- A size is `(max(50, WidthOf(name) + 32), 30)`. Measure a name once: keep widths until `Close` or `OpenAsync`.
- `OpenAsync` and `EditAsync` set `Scene` at once, with the new graph, names and sizes. An edit keeps the positions and routes; an open starts with none, so the canvas is blank
  until the first layout.
- **Signatures** compare with that of the last layout *asked for*, finished or not.
- **A run is warm** only after an edit, in Force-Directed, when the positions on show are Force-Directed ones of this document, and no fresh run is pending. Its `Affected` is
  worked out against the graph before this edit, plus the affected tags of a warm run it cancels. It passes the positions on show as `Previous`.
- **Fit**: a fresh run raises `FitRequested` unless it follows an edit; but an edit that cancels a run that would have fitted fits too, and so does the first tag in an empty graph.
- **Nothing to lay out:** an empty graph runs no layout, cancels any pending one, and clears the positions. With no canvas size yet, a run waits for the first `ResizeAsync`.
- **Sizes:** a side below 1 is ignored, and so is a size equal to the last. The first size takes effect at once; later ones after 150 ms with no other. With no graph open a
  size is only remembered.
- `IsArranging`'s 300 ms counts from the first unfinished run, and a newer run does not restart it.

- [x] **Step 1: Write the failing tests**, with `ISender` substituted so each run finishes when the test says so.
  - Opening: `OpeningRunsAFreshLayoutAndFits`; `OpeningKeepsTheKindWhenTheFileNamesNone`; `OpeningWaitsForACanvasSize`; `AnEmptyGraphRunsNoLayout`; `ClosingClearsTheScene`;
    `OpeningAnotherGraphShowsNoOldPositions`.
  - Edits: `AnAliasRunsNoLayoutButUpdatesTheScene`; `ARenameRunsAWarmLayoutWithoutFit` (`Previous` and `Affected` are as `LayoutChanges` gives);
    `AnEditToHierarchicalRunsFreshWithoutFit`; `TheFirstTagFits`; `DeletingTheLastTagClearsThePositions`; `AnEditKeepsPositionsUntilTheNewLayout`.
  - Superseding: `AStaleResultIsDropped` (the first run is cancelled, and its late result changes nothing); `AnEditDuringAWarmRunKeepsItsAffectedTags`;
    `AnEditDuringAFreshRunIsFreshAndFits`; `AnEditAfterSwitchingIsNotWarmFromAnotherLayout`; `ClosingDuringARunDropsIt`.
  - Switching and resizing: `SwitchingRunsFreshAndFits`; `SwitchingToTheSameKindRunsAgain`; `AResizeWaitsForAPause` (149 ms: none; 150 ms: one, fresh, fitted);
    `ResizingTwiceRunsOnce`; `ACanvasOfNoSizeIsIgnored`; `TheSameSizeIsIgnored`.
  - Progress: `ProgressAppearsAfterThreeHundredMilliseconds`; `AQuickLayoutShowsNoProgress`; `ANewerRunDoesNotRestartTheWait`.
  - `AnUnexpectedExceptionReachesTheCaller`.
- [x] **Step 2: Run the Presentation tests.** Expect a compile failure.
- [x] **Step 3: Implement.**
- [x] **Step 4: Run the Presentation tests, then the architecture tests.** Expect both to pass.
- [x] **Step 5: Commit.** `feat(✨): decide when to lay a graph out`

### Task 4: Drawing the graph

**Files:**
- Create: in `Source/Presentation/Controls/`: `GraphCanvas.cs`, `GraphPalette.cs`, `GraphHighlight.cs`, `LinkState.cs`, and any helper
- Test: `Tests/Presentation.Tests.Unit/Controls/GraphHighlightTests.cs`, `GraphCanvasDrawingTests.cs`

**Interfaces:**
- Consumes: Task 1's brushes and `RenderedFrame`; Task 2's types.
- Produces:

```csharp
public sealed class GraphCanvas : Control   // styled properties; the last three bind two-way by default
{
    public GraphScene? Scene { get; set; }
    public GraphViewport Viewport { get; set; }   // GraphViewport.Default at first
    public int? SelectedTagId { get; set; }
    public int? HoveredTagId { get; set; }
}
internal enum LinkState { Resting, Faded, Hovered, Selected }
internal sealed class GraphHighlight(TagGraph graph, int? selectedId, int? hoveredId) { public LinkState StateOf(TagLink link); public bool IsDimmed(int tagId); }
internal sealed class GraphPalette;   // the brushes GraphCanvas draws with, from Colours.axaml; a missing one throws, naming its key
```

**Rules, beyond §10:**
- A selected or hovered ID that is not in the graph counts as none.
- Dimming needs a selection; hover alone dims only links. The selected and the hovered tag glow, unless dimmed: radius `1.3 × max(width, height)`, starting 30% of `max` out. A
  selected tag's border wins over a hovered one's.
- Dimmed tags are drawn first, as one group at 15%, then the rest: one opacity layer, not one per tag.
- Grid lines are 0.5 px on screen, at multiples of 40 in graph coordinates, over the visible area only.
- An arrowhead's opacity is its line's × 1.2, at most 1.
- A label longer than its tag cannot happen, so nothing is trimmed. Labels centre on the tag, 0.5 px down.
- **Caching:** `LinkPath`s and labels live until the scene changes; drawn link shapes and pens until the zoom or the link's state changes. Panning rebuilds nothing. Nothing is
  measured or searched inside `Render` that a cache could hold.

- [x] **Step 1: Write the failing tests.**
  - `GraphHighlightTests`: each `LinkState` in §10.3's order (the selected tag's link wins over the hovered one's); a hovered tag dims nothing; a selection dims every tag linked
    neither to it nor to the hovered tag; `AMissingTagHighlightsNothing`.
  - `GraphCanvasDrawingTests`, on a canvas in a shown window, colours within 3 of 255 in each channel:
    - `AnEmptyCanvasIsItsBackground`; `ATagIsFilled`; `ATagIsDrawnThroughTheViewport` (zoom 2, pan (100, 50)).
    - `APillIsRoundAndACategoryIsSquarer` (3 px in from a corner: background for one, fill for the other); `ACategoryHasItsMarker`.
    - `AHiddenTagIsDashed` (along the top edge some pixels are border and some not; on a visible tag all are).
    - `TheSelectedTagHasAWhiteBorder`; `AHoveredTagHasTheHoverBorder`; `UnrelatedTagsDim`.
    - `ASelectedLinkIsBlueAndAnotherFades` (at `LinkPath`'s middle); `ADisambiguatingLinkIsDashed`; `AFadedLinkHasNoArrowhead`; `TheArrowheadKeepsItsSize` (its length on screen is
      the same at zoom 0.5 and 2, within 2 px).
    - `ATagWithNoPositionIsNotDrawn`; `AnUnknownPositionIsIgnored`; `ASceneOfNothingDraws` (null, and an empty graph).
    - `ChangingAPropertyRedraws`: setting each of the four properties changes the frame.
- [x] **Step 2: Run the Presentation tests.** Expect a compile failure.
- [x] **Step 3: Implement.**
- [x] **Step 4: Run the Presentation tests, then the architecture tests.** Expect both to pass.
- [x] **Step 5: Commit.** `feat(✨): draw the graph`

### Task 5: Hover, selection, zoom and pan

**Files:**
- Modify: `Source/Presentation/Controls/GraphCanvas.cs`; split input into its own helper if the file passes 300 lines
- Test: `Tests/Presentation.Tests.Unit/Controls/GraphCanvasInputTests.cs`

**Interfaces:**
- Consumes: Task 2's `TagHitTester` and `GraphViewport`; Task 4's `GraphCanvas`.
- Produces: no new members. Input changes `Viewport`, `SelectedTagId` and `HoveredTagId` with `SetCurrentValue`, so bindings survive.

**Rules, beyond §7.3:**
- A left press on a tag selects it at once; dragging from a tag does nothing. A press on empty canvas deselects only when released within 4 px of where it began. `Alt`+left and
  middle press pan from the first move and never change the selection, even over a tag.
- The wheel zooms by `WheelIn^d` for a vertical delta `d` above 0 and `WheelOut^(-d)` below, about the pointer, so a notch is ×1.08 or ×0.92. A purely horizontal delta does
  nothing.
- While panning, the hover does not change. It is worked out again when the pan ends and after a wheel zoom, and cleared when the pointer leaves.
- A pan holds the pointer captured, and ends with the button that began it or with the capture. Other buttons pressed meanwhile do nothing. A right press does nothing yet.
- The hand cursor shows over a tag. The canvas is focusable, and any press focuses it.

- [ ] **Step 1: Write the failing tests**, with Avalonia.Headless's `MouseMove`, `MouseDown`, `MouseUp` and `MouseWheel` on a shown window.
  - Hover: `HoveringATagSetsItAndTheCursor`; `LeavingTheTagClearsIt`; `LeavingTheCanvasClearsIt`; `HoveringTheSameTagDoesNotRedraw`.
  - Selection: `ClickingATagSelectsIt`; `ClickingEmptyCanvasDeselects`; `DraggingEmptyCanvasKeepsTheSelection`; `DraggingATagMovesNothing`; `ARightPressChangesNothing`;
    `PressingFocusesTheCanvas`.
  - Zoom: `TheWheelZoomsAboutThePointer`; `AFractionOfANotchZoomsAFraction` (0.25 → ×1.08^0.25); `AHorizontalWheelDoesNothing`; `TheWheelStopsAtTheLimits`.
  - Pan: `AltDragPans`; `MiddleDragPans`; `LeftDragOnEmptyCanvasPansAfterFourPixels` (3 px: none; then the view follows the whole distance); `AltDragOverATagSelectsNothing`;
    `HoverWaitsWhilePanning`; `LosingTheCaptureEndsThePan`; `AnotherButtonDoesNotEndThePan`.
- [ ] **Step 2: Run the Presentation tests.** Expect failures.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run the Presentation tests, then the architecture tests.** Expect both to pass.
- [ ] **Step 5: Commit.** `feat(✨): hover, select, zoom and pan the graph`

### Task 6: The graph view, and the demo in the window

**Files:**
- Create: `Source/Presentation/ViewModels/Graph/GraphViewModel.cs`, `Views/Graph/GraphView.axaml` and its code-behind
- Modify: `ViewModels/Shell/MainWindowViewModel.cs`, `Views/Shell/MainWindow.axaml`, `Composition/ServiceCollectionExtensions.cs` (`GraphViewModel`, a singleton)
- Test: `Tests/Presentation.Tests.Unit/ViewModels/Graph/GraphViewModelTests.cs`, `Views/Graph/GraphViewTests.cs`, `Views/Shell/MainWindowTests.cs`

**Interfaces:**
- Consumes: Tasks 3 to 5; `FitCalculator`; `LoadDemoGraphQuery`.
- Produces:

```csharp
public sealed partial class GraphViewModel : ViewModelBase   // (LayoutCoordinator coordinator), plus the designer's constructor
{
    public GraphScene? Scene { get; }  public bool IsArranging { get; }  public LayoutKind Kind { get; }   // the coordinator's
    public GraphViewport Viewport { get; set; }  public int? SelectedTagId { get; set; }  public int? HoveredTagId { get; set; }   // observable
    public Task OpenAsync(GraphDocument document);
    public void Close();
    public Task EditAsync(TagGraph graph);
    public Task SwitchToAsync(LayoutKind kind);
    public void Fit();
    public IAsyncRelayCommand<Size> ResizeCommand { get; }   // concurrent executions allowed: the coordinator drops the stale ones
}
// MainWindowViewModel gains: GraphViewModel Graph { get; }  and  LoadDemoCommand
```

**Rules:**
- Opening and closing clear the selection and hover (FR-6) and, when closing, reset the viewport. An edit clears whichever of them has gone from the graph.
- `FitRequested` fits. `Fit` fits every placed tag of the graph to the canvas (no legend yet).
- `GraphView` is the `GraphCanvas`, clipped to its bounds, with a thin indeterminate `ProgressBar` along the top edge while `IsArranging`. Its code-behind runs `ResizeCommand` when
  the canvas's size changes, and nothing else.
- `MainWindow` shows `Graph` through a `ContentControl` and the `ViewLocator`. Its File menu gains **Load Demo** above Exit, so that the canvas can be seen and tried; a load that
  fails is logged at Error. The menu bar and start screen of milestone 6 replace both.

- [ ] **Step 1: Write the failing tests.**
  - `GraphViewModelTests`: `OpeningClearsTheSelectionAndHover`; `OpeningFits` (the viewport equals `FitCalculator`'s answer); `AnEditKeepsTheViewport`;
    `DeletingTheSelectedTagDeselects` (and the hovered one); `ClosingResetsTheView`; `PropertyChangesFollowTheCoordinator`.
  - `GraphViewTests`: `TheCanvasAndTheViewModelShareTheirState` (both ways, for the three properties); `AResizeReachesTheCoordinator`; `ProgressShowsWhileArranging`.
  - `MainWindowTests.LoadDemoShowsTheGraph`: with the real services, 28 tags have positions, all inside the canvas (AS-2's "fitted"); the existing test still passes.
- [ ] **Step 2: Run the Presentation tests.** Expect a compile failure.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run the Presentation, Infrastructure and architecture tests.** Expect all to pass.
- [ ] **Step 5: Try it in the running app.** Load the demo; compare a screenshot with §10 and the prototype; hover, click, zoom, pan all three ways, and resize, maximise and
  minimise the window. Close the app. Fix what is wrong and say in the report what was tried.
- [ ] **Step 6: Commit.** `feat(✨): show the demo graph`

### Task 7: Sixty frames a second on 1,000 tags

**Files:**
- Modify: whatever the measurement points at in `Source/Presentation/Controls/`

NFR-4 is about the real app on the real GPU, so this is a measurement, not a test. Write a **throwaway** project in the session's scratchpad, never in the repository: it references
`Presentation.csproj`, opens a maximised window holding a `GraphCanvas`, and shows 1,000 tags and 2,000 links made as milestone 4's large graph is (`LayoutSamples`), laid out by
Force-Directed (allow 10 s). Then, for 10 s each, driven by `TopLevel.RequestAnimationFrame`, it (a) pans, at fitted zoom; (b) zooms in and out by ×1.08 steps; (c) pans with a tag
selected. It prints the median and 95th-percentile frame interval and the time spent in `Render`.

- [ ] **Step 1: Measure in Release.** Record the first figures. The goal, in all three: a median of at most 16.7 ms and a 95th percentile of at most 20 ms.
- [ ] **Step 2: If missed, profile and speed it up** without changing what is drawn: Task 4's tests must keep passing. §10.5 lists where to look. If it is still missed, report the
  figures and what dominates; that is the owner's decision.
- [ ] **Step 3: Run the Presentation tests, then the architecture tests.** Expect both to pass.
- [ ] **Step 4: Commit** if product code changed: `perf(⚡): draw large graphs at sixty frames a second`, with the figures in the body. Report the figures either way.

### Task 8: Bring the SDD up to date

**Files:**
- Modify: `Docs/Specs/1-tagstudio-tag-editor-master-design.md`

- [ ] **Step 1: Amend.**
  - *Revision History:* a row for milestone 5.
  - *§4.5:* `IUiDispatcher` is not needed: the coordinator's awaits resume on the UI thread. *§4.8:* what `LayoutCoordinator` publishes, and that opening a graph blanks the canvas
    until its first layout.
  - *§7.3:* fractional wheel steps. *§8.6:* the first canvas size takes effect at once; a size of nothing is ignored. *§9.2:* `LayoutCoordinator` owns the scene.
  - *§10.2 to §10.5:* the types as built, the glow, how dimmed tags are drawn, what is cached, and Task 7's figures.
  - *§12.1:* headless tests draw real pixels. *Appendix A:* the rulings below that survive review. *Appendix B:* 150 and 300 ms; a 4 px drag.
- [ ] **Step 2: Check the wrap** (180 characters, PowerShell `[string].Length`; tables exempt).
- [ ] **Step 3: Commit.** `docs(📝): align the SDD with the graph canvas`

## After Task 8 (controller)

- [ ] `dotnet clean Erdmier.TagStudioTagEditor.slnx; dotnet build Erdmier.TagStudioTagEditor.slnx`: no warnings or errors. Then `dotnet test --solution
  Erdmier.TagStudioTagEditor.slnx`: all pass.
- [ ] Final whole-branch review and its fix waves, as `CLAUDE.md` sets out, with the demo tried in the running app; record the figures and clean up the ledger.
- [ ] Push the branch and open a pull request.

## Rulings in This Plan

Taken without the owner. **The first is the one to look at**; the rest cost little to reverse.

| Ruling                                                                                                                       | Why                                                                                                      | Cost if wrong                  |
|------------------------------------------------------------------------------------------------------------------------------|----------------------------------------------------------------------------------------------------------|--------------------------------|
| **Load Demo** joins the File menu now, a milestone early.                                                                    | Nothing else can put a graph on the canvas before milestone 6, so nobody could see or try it.            | One menu item.                 |
| Search and lens drawing wait for milestone 8, though §10.2 and §10.3 describe them.                                          | Nothing could switch them on, and §13.1 lists them there.                                                | Doing it in milestone 8.       |
| Opening a graph blanks the canvas until its first layout, rather than leaving the old graph on show (NFR-3).                 | The old picture belongs to another document; clicks on it would select nothing.                          | One assignment.                |
| A touchpad's fractional wheel step zooms by that fraction; §7.3 gives only the whole notch.                                  | Otherwise one swipe runs from 10% to 300%.                                                               | One line.                      |
| A dimmed group is drawn before the other tags, not in tag order.                                                             | One opacity layer instead of hundreds; layouts keep tags apart, so no overlap changes.                   | One loop.                      |
| `SpatialGrid` becomes public.                                                                                                | §10.5 wants a grid for hit testing, and the layout's already exists.                                     | One keyword.                   |
| No `IUiDispatcher` yet, although §4.5 lists it.                                                                              | `await` already returns to the UI thread; nothing needs it.                                              | One interface.                 |
| 60 fps is measured once by hand and recorded, not asserted by a test.                                                        | Headless drawing uses the CPU, so it would measure the wrong thing.                                      | A regression could go unseen.  |
