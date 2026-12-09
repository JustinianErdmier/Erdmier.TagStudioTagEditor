# Milestone 4 — Layout Engine Implementation Plan

**Date:** 2026-12-09

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task.
> Steps use checkbox (`- [ ]`) syntax for tracking. Tick each box in this file as the step is completed.

**Goal:** Any tag graph can be arranged by each of the three layouts, correctly, repeatably and within the speed budget, before any user interface depends on it.

**Architecture:** The layouts are pure code in `Domain/Layout/`: one class per layout behind `LayoutEngine`, sharing the gap rules, the link geometry and one spatial grid. The
grid replaces the prototype's all-pairs loops without changing their results. Application adds the `ArrangeGraph` slice and `BackgroundBehaviour`. There is no UI.

**Tech Stack:** .NET 11, C# 15, Mediator, ErrorOr, xUnit v3 + Shouldly + NSubstitute. Node (already installed) runs one fixture script by hand. No new packages.

**Spec:** [`Docs/Specs/1-tagstudio-tag-editor-master-design.md`](../../Specs/1-tagstudio-tag-editor-master-design.md): §4.4, §4.8, §8, §12.3 and Appendix B. Read §8 before each
task. The algorithms are ports of `forceLayout`, `avoidLinesPass`, `computeDepths`, `hierLayout` and `circLayout` in
[`TagGraphApp.jsx`](../../UserInterfaceDesign/Prototype/TagGraphApp.jsx), lines 785–1321: read the function you port. The SDD wins over the prototype, except where *Rulings in This
Plan* says otherwise; Task 7 then amends the SDD.

## Global Constraints

- One type per file, named after the type; file-scoped namespaces mirroring folders; nothing at a project root but the `.csproj`; `Common/GlobalUsings.cs` per assembly.
- XML docs on every public member in `Source/` (a missing one fails the build); British English; `[ Attribute ]` spacing; no inside whitespace in `<c>…</c>`; no
  `[ UsedImplicitly ]`. End every file with a newline.
- No new package. Every message returns an `ErrorOr<T>`.
- **Deterministic:** stable sorts only (`OrderBy`, never `List<T>.Sort` or `Array.Sort`), no dependence on `Dictionary` or `HashSet` order, no parallel floating-point sums, no
  randomness, no clock.
- **Exact:** a grid only narrows which pairs are looked at. Pairs are handled in the prototype's order, against positions as they are at that moment, so the result equals the
  all-pairs version's bit for bit.
- **Cancellable:** check the token on every iteration, settle round, overlap pass, sweep and clearing round. Cancellation throws `OperationCanceledException`.
- Types are `public` only where this plan's Interfaces say so; the rest are `internal`.
- Shell commands via PowerShell; no background commands; no filesystem-wide searches. Build only what changed, to avoid the Presentation file lock.
- Commit each task automatically on `feat/milestone-4-layout-engine` as `type(emoji): subject` with the *why* in the body, ending with
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Stage only the task's files.

**Commands used below**

- *Domain tests:* `dotnet test --project Tests/Domain.Tests.Unit/Domain.Tests.Unit.csproj`
- *Application tests:* `dotnet test --project Tests/Application.Tests.Unit/Application.Tests.Unit.csproj`
- *Infrastructure tests:* `dotnet test --project Tests/Infrastructure.Tests.Integration/Infrastructure.Tests.Integration.csproj`
- *Architecture tests:* `dotnet test --project Tests/Tests.Architecture/Tests.Architecture.csproj`

## What the Prototype Was Measured to Do

Run in Node while writing this plan, on a 1280 × 700 canvas unless noted, with labels estimated at 6.2 px a character. These figures are why the rulings at the end exist.

| Measurement                                                                         | Result                                                                    |
|-------------------------------------------------------------------------------------|---------------------------------------------------------------------------|
| Warm run after 101 different edits to the demo: §12.3's limit (≤ 15 px average, ≤ 40 px most) | **6 of 101 pass.** Even with no edit at all, tags move 17.5 px on average. |
| The same, when unaffected tags feel only the pull home                               | 95 of 101 pass; 0.8 px on average; no movement with no edit.              |
| Force-Directed on the demo: lines through tags                                      | 0; but 1 at 1280 × 756 and 1000 × 700, and 3 at 800 × 600.                  |
| Force-Directed on the 50 random graphs: lines through tags                          | 14 in all, on 12 graphs. Hierarchical: none.                              |
| Hierarchical on the demo                                                            | 9 crossings, no line through a tag, 5 routed links.                       |
| Force-Directed, 500 tags and 1,000 links                                            | 193 s; all 40 settle rounds; 7,922 overlap passes; 22 pairs still too close. |

So NFR-1 leaves about 0.2 ms for each overlap pass.

## Review Focus

1. **A graph with many loops** must not hang: the prototype's depth search can take exponential time on one. Task 4, `ManyLoopsAreQuick`.
2. **A minimised window** (a canvas of 0 × 0) must not give `NaN` positions, which would poison every later warm run. Task 2, `AnEmptyCanvasGivesFinitePositions`.
3. **Two tags at exactly the same point** must separate. Task 3, `TagsAtTheSamePointSeparate`.
4. **A long chain of parents** (10,000) must not overflow the stack. Task 4, `ALongChainDoesNotOverflow`.
5. **Cancelling** must stop a large layout promptly, not after its current phase. Task 5, `CancellingStopsALargeLayout`.

## Files

```text
Source/Domain/Layout/
├── public       Point2, NodeSize, LayoutRequest, LayoutResult, ILayoutEngine, LayoutEngine, LinkGeometry, LayoutSignature, LayoutChanges,
│                FitCalculator, FitRequest, FittedView, CanvasBox
└── internal     LayoutRules, SpatialGrid, CircularLayout, ForceDirectedLayout, HierarchicalLayout, TagDepths   (and any helper they need)
Source/Application/
├── Common/Behaviours/BackgroundBehaviour
└── Features/Layout/ArrangeGraph/   ArrangeGraphQuery, ArrangeGraphHandler
Tests/Domain.Tests.Unit/
├── Common/      LayoutSamples (sizes and graphs), LayoutChecks (gap, line and crossing counts)
├── Fixtures/    generate_layout_baseline.mjs, layout-baseline.json
└── Layout/      one test class per type above, LayoutInvariantTests, LayoutPerformanceTests
```

## Before Task 1 (controller)

- [x] Create `feat/milestone-4-layout-engine` from `main`. If there is uncommitted work other than this plan and its `.slnx` entry, ask the owner first.
- [x] Commit this plan if it is not yet committed. Create `Docs/Ledgers/Epic-1-MVP/milestone-4-ledger.md` (rulings, plan defects, figures, outstanding items, incidents), register
  it in the `.slnx` under `/Docs/Ledgers/Epic-1-MVP/`, and commit. Copy the rulings at the end of this plan into it.

---

### Task 1: The contract, the shared rules and the Circular layout

**Files:**
- Create: in `Source/Domain/Layout/`: `Point2.cs`, `NodeSize.cs`, `LayoutRequest.cs`, `LayoutResult.cs`, `LinkGeometry.cs`, `LayoutRules.cs`, `CircularLayout.cs`
- Create: `Tests/Domain.Tests.Unit/Common/LayoutSamples.cs`, `LayoutChecks.cs`; `Fixtures/generate_layout_baseline.mjs`, `Fixtures/layout-baseline.json`
- Modify: `Source/Domain/Domain.csproj` (`<InternalsVisibleTo Include="Erdmier.TagStudioTagEditor.Domain.Tests.Unit" />`), `Domain.Tests.Unit.csproj` (copy the fixture)
- Modify: `Source/Domain/Layout/LayoutKind.cs`: Circular's comment says "one or more rings"; it is one circle
- Test: `Tests/Domain.Tests.Unit/Layout/LinkGeometryTests.cs`, `CircularLayoutTests.cs`, `LayoutInvariantTests.cs`

**Interfaces:**
- Consumes: `TagGraph`, `TagLink`, `LayoutKind`.
- Produces:

```csharp
public readonly record struct Point2(double X, double Y);
public readonly record struct NodeSize(double Width, double Height);
public sealed record LayoutRequest(TagGraph Graph, IReadOnlyDictionary<int, NodeSize> Sizes, double CanvasWidth, double CanvasHeight, LayoutKind Kind,
    IReadOnlyDictionary<int, Point2>? Previous = null, IReadOnlySet<int>? Affected = null);
public sealed record LayoutResult(IReadOnlyDictionary<int, Point2> Positions, IReadOnlyDictionary<TagLink, IReadOnlyList<Point2>> Routes);

public static class LinkGeometry   // ports curveControl and edgePathAt, always curved
{
    public static Point2 ControlPoint(Point2 child, Point2 parent);
    public static Point2 PointAt(Point2 child, Point2 parent, IReadOnlyList<Point2>? route, double u);   // null or empty route: the single curve
}

internal static class LayoutRules   // TagGap 24, LinkedGap 60, LineMargin 12; GapBetween(linked); the linked-pair lookup
internal static class CircularLayout { public static LayoutResult Run(LayoutRequest request, CancellationToken cancellationToken); }
```

**Rules:**
- A tag's position is its centre. `Routes` holds only routed links: their waypoints from the child's end to the parent's, without the two ends. Every tag must have a size.
- Two tags are too close when `(wA + wB) / 2 + gap − |dx|` and `(hA + hB) / 2 + gap − |dy|` are both above 0. Either link direction makes a pair linked.
- A canvas side below 1 counts as 1.
- Circular, beyond §8.5: grow only while some pair is too close; check the token on each growth.

**Fixture.** `generate_layout_baseline.mjs` (no dependencies) reads the prototype by relative path and takes these sections by their comment markers, never copying their code into
the repository: *Tag logic* (up to *Graph file*) and *Layouts* (up to *Toasts*). It supplies `TAG_GAP`, `LINKED_GAP` and a `getNodeDims` of `max(50, length × 6.2 + 32)` × 30. With
`mulberry32` seeded 1 to 50, it makes graphs by §12.2's recipe: 3–14 tags `1000 + i` named `Tag {i}`. It writes each graph's tags, links and, on 1280 × 700, the prototype's count
of lines through tags in Force-Directed (grouped, line-clearing, curved) and Hierarchical. Two runs give identical bytes.

A **line through a tag** is a link and a tag that is not one of its ends, where any point at u = 1/100 … 99/100 of the drawn curve is strictly inside the tag's rectangle. The
script and `LayoutChecks` count it the same way.

- [x] **Step 1: Write the fixture script and run it** with `node`. Expect Hierarchical's total to be 0 and Force-Directed's to be above 0.
- [x] **Step 2: Write the failing tests.** `LayoutSamples` gives the demo, the 50 graphs, a size map (the fixture's width rule), and the 1280 × 700 canvas. In `LayoutChecks`, a
  pair is too close only beyond 0.05 px.
  - `LinkGeometryTests`:
    - `TheCurveBendsLeftOfTheWayItGoes`: (0, 0) → (100, 0) has its control point at (50, 15); the other way round, at (50, −15).
    - `TheBendStopsAtSixtyPixels`: (0, 0) → (1000, 0) → (500, 60).
    - `ALinkOfNoLengthDoesNotBend`: both ends at (5, 5) → every point is (5, 5).
    - `ARoutePassesThroughItsWaypoints`: with two waypoints, u = 0, 1/3, 2/3 and 1 give the child, each waypoint and the parent, within 0.001.
  - `CircularLayoutTests`: `NoTagsGiveNoPositions`; `OneTagSitsAtTheTop` (the centre's x, a radius above the centre); `TagsGoRoundInTagOrder` (clockwise);
    `TheRadiusDoesNotGrowNeedlessly` (three unlinked tags keep 0.38 × 700 = 266, within 0.001).
  - `LayoutInvariantTests`: `CircularKeepsTheGaps`, a theory over the demo and the 50 graphs.
- [x] **Step 3: Run the Domain tests.** Expect a compile failure.
- [x] **Step 4: Implement.**
- [x] **Step 5: Run the Domain tests, then the architecture tests.** Expect both to pass.
- [x] **Step 6: Commit.** `feat(✨): add the layout contract and the circular layout`

### Task 2: The spatial grid and a fresh Force-Directed layout

**Files:**
- Create: `Source/Domain/Layout/SpatialGrid.cs`, `ForceDirectedLayout.cs`, and any internal helper
- Test: `Tests/Domain.Tests.Unit/Layout/SpatialGridTests.cs`, `ForceDirectedLayoutTests.cs`, `LayoutInvariantTests.cs`

**Interfaces:**
- Consumes: Task 1's types; `TagGraph.CategoriesOf`.
- Produces:

```csharp
internal sealed class SpatialGrid(double cellSize)   // axis-aligned boxes, each with an index of 0 or more
{
    public void Set(int index, double left, double top, double right, double bottom);   // adds or moves
    public int NextIntersecting(double left, double top, double right, double bottom, int after);   // the lowest index above `after` whose box touches this one; -1 for none
}
internal static class ForceDirectedLayout { public static LayoutResult Run(LayoutRequest request, CancellationToken cancellationToken); }   // Routes is empty
```

**How the grid stays exact.** The prototype's loops move things as they go, so a list of neighbours taken at the start of a pass goes stale. Instead, ask for the *next* index,
handle it, `Set` whatever moved, and ask again from there:

- *Overlap pass:* for each tag i in order, j = the next tag above i near i's *current* box; check the pair exactly as the prototype does.
- *Line clearing:* for each tag in tag order, the next link segment near the tag's current box, in link then segment order; at most one push for each link. A push moves the tag and
  both ends, so `Set` every segment of all three tags' links.
- *Repulsion:* positions are fixed while it runs, so one grid for each iteration is enough. Sum in index order.

**For speed:** keep positions, sizes and forces in arrays indexed by tag order, not dictionaries. In an overlap pass, a pair neither of whose tags has moved since it was last found
clear needs no second look. `SpatialGrid` may gain members if profiling calls for it. The grid's cell size follows the largest node plus its gap (§8.8).

**Rules, beyond §8.3:**
- Distances in the forces are at least 1. Link forces are summed in `Links` order, and a tag's categories in ID order; a category that is the tag itself or its parent is skipped.
- Pairs that overlap equally on both axes separate vertically. At a difference of exactly 0, the first tag moves in the positive direction.
- Line clearing runs when the iteration number (from 0) is above 30% of the total. The final settle counts an overlap only above 0.01 px, and moves each tag half of it plus 0.01.

- [x] **Step 1: Write the failing tests.**
  - `SpatialGridTests`: `FindsTheNextTouchingBoxInOrder`; `AMovedBoxIsFoundOnlyInItsNewPlace`; `ABoxSpanningSeveralCellsIsFoundOnce`; `NegativeCoordinatesWork`;
    `MatchesAFullScan` (500 boxes from `new Random(1)`, moved and queried 2,000 times, against a plain loop).
  - `ForceDirectedLayoutTests`:
    - `TheGridMatchesEveryPair`: a plain all-pairs copy of the algorithm, kept in the test project, gives **exactly** the same positions on the demo, on the 50 graphs, and on a
      graph of 60 tags and 120 links.
    - `NoTagsGiveNoPositions`, `OneTagIsFinite`.
    - `AnEmptyCanvasGivesFinitePositions`: the demo at 0 × 0.
    - `TheSameRequestGivesTheSameResult`, also for an equal graph built a second time.
    - `CategoriesPullTheirTags`: in a chain of three, the bottom tag sits nearer the top one when the top one is a category than when it is not.
    - `CancellingThrows`.
  - `LayoutInvariantTests`:
    - `ForceDirectedKeepsTheGaps`: the demo and the 50 graphs.
    - `ForceDirectedClearsLinesOnTheDemo`: 0 lines through tags at 1280 × 700.
    - `ForceDirectedClearsLinesAsWellAsThePrototype`: the total over the 50 graphs is at most the fixture's total.
- [x] **Step 2: Run the Domain tests.** Expect a compile failure.
- [x] **Step 3: Implement.** If the demo test fails although the port is right, report it; do not loosen the test.
- [x] **Step 4: Run the Domain tests, then the architecture tests.** Expect both to pass.
- [x] **Step 5: Commit.** `feat(✨): add the force-directed layout`

### Task 3: Warm runs and what an edit affects

**Files:**
- Create: `Source/Domain/Layout/LayoutSignature.cs`, `LayoutChanges.cs`
- Modify: `Source/Domain/Layout/ForceDirectedLayout.cs`
- Test: `Tests/Domain.Tests.Unit/Layout/LayoutSignatureTests.cs`, `LayoutChangesTests.cs`, `WarmLayoutTests.cs`, `LayoutInvariantTests.cs`

**Interfaces:**
- Consumes: Task 2's `ForceDirectedLayout`.
- Produces:

```csharp
public readonly record struct LayoutSignature   // two are equal when no new layout is needed (§8.6)
{
    public static LayoutSignature Of(TagGraph graph, IReadOnlyDictionary<int, NodeSize> sizes, LayoutKind kind);
}
public static class LayoutChanges
{
    public static IReadOnlySet<int> Affected(TagGraph before, IReadOnlyDictionary<int, NodeSize> sizesBefore, TagGraph after, IReadOnlyDictionary<int, NodeSize> sizesAfter);
}
```

**Rules:**
- **An unaffected tag feels only the pull home**, at strength 1.0: no repulsion, attraction or grouping. It still takes part in overlap passes and line clearing. *This departs from
  §8.6; see the rulings.* Affected tags, and tags with no previous position, feel every force.
- A run is warm when `Previous` holds at least one of the graph's tags; otherwise it is fresh. A null `Affected` is empty. Positions of unknown tags are ignored.
- The tag at index i with no previous position starts at (x + 40 × cos i, y + 70) from the first linked tag, in `Links` order, that has one; or else at the canvas centre plus
  (30 × cos i, 30 × sin i).
- Line clearing starts after 30% of the 40 iterations.
- `Affected` holds IDs in the *after* graph only: the changed tags and their neighbours after the edit. Widths compare rounded, categories as sets.

- [x] **Step 1: Write the failing tests.**
  - `LayoutSignatureTests`: renaming to another width, a new tag, a deleted tag, a new link and a removed link each change it, for every kind; an Is Category change and an added
    exclusion change it for Force-Directed only; an alias, Is Hidden, the order of tags and links, and a rename that keeps the rounded width never change it.
  - `LayoutChangesTests`: no edit → empty; a rename → the tag and its direct neighbours, but not theirs; a new child → it, its parent, and the parent's neighbours; a deletion → the
    former neighbours and theirs, without the deleted ID; an Is Category change → every tag whose categories changed, and their neighbours.
  - `WarmLayoutTests`:
    - `NothingMovesWhenNothingIsAffected`: the demo re-run from its own fresh result moves no tag by more than 1 px.
    - `ANewTagStartsBelowItsParent`: it ends within 400 px of its parent.
    - `PositionsOfOtherGraphsAreIgnored`: a `Previous` with none of the graph's tags gives exactly the fresh result.
    - `TagsAtTheSamePointSeparate`: the demo with every previous position equal and all tags affected: every gap holds, every position is finite.
    - `CancellingThrows`.
  - `LayoutInvariantTests.AWarmRunLeavesTheRestAlone`, a theory on the demo: rename tag 1010 to "{name} Renamed"; switch 1004's Is Category; delete 1004; add "New tag" under 1010.
    Unaffected tags move ≤ 15 px on average and ≤ 40 px at most, and every gap holds.
- [x] **Step 2: Run the Domain tests.** Expect a compile failure.
- [x] **Step 3: Implement.**
- [x] **Step 4: Run the Domain tests, then the architecture tests.** Expect both to pass.
- [x] **Step 5: Commit.** `feat(✨): re-run layouts gently after an edit`

### Task 4: The Hierarchical layout

**Files:**
- Create: `Source/Domain/Layout/TagDepths.cs`, `HierarchicalLayout.cs`, and any internal helper
- Test: `Tests/Domain.Tests.Unit/Layout/TagDepthsTests.cs`, `HierarchicalLayoutTests.cs`, `LayoutInvariantTests.cs`

**Interfaces:**
- Consumes: Task 1's types, `SpatialGrid`.
- Produces:

```csharp
internal static class TagDepths { public static IReadOnlyDictionary<int, int> Of(TagGraph graph); }
internal static class HierarchicalLayout { public static LayoutResult Run(LayoutRequest request, CancellationToken cancellationToken); }
```

**Rules, beyond §8.4:**
- **Depths** take linear time, unlike the prototype's. Walk down child links depth-first with an explicit stack: first from each parent-free tag, then from each tag not yet
  visited, both in tag order, children in `Links` order. A link that reaches a tag on the current path closes a loop: skip it. A tag's depth is its longest chain of parents over
  the links left.
- All sorts are stable. A row starts in tag order, its placeholders after its tags in `Links` order. In a swap, count only the two items' links to the rows directly above and
  below, and swap only if that strictly lowers the crossings.
- Compression moves an item left by the excess of every band before it, then centres the tags (not the placeholders) on 0.
- **Line clearing** samples each link at u = 1/48 … 47/48. A sample within the tag's rectangle plus 12 px sets the tag's x to the sample's x ± (half its width + 14), away from the
  sample (right on a tie). At most one push for each link, tags in tag order, links in `Links` order, against positions as they are at that moment: use the grid as in Task 2.
- `Routes` holds only links with placeholders.

- [x] **Step 1: Write the failing tests.**
  - `TagDepthsTests`:
    - `DepthIsTheLongestChain`: 3 → 2 → 1 and 3 → 1 (child → parent) give 1: 0, 2: 1, 3: 2.
    - `ALinkThatClosesALoopIsSkipped`: 2 → 1, 3 → 2 and 2 → 3 give 1: 0, 2: 1, 3: 2.
    - `TagsOnlyInALoopStartAtTheTop`: 1 ⇄ 2 gives 1: 0, 2: 1.
    - `ManyLoopsAreQuick`: 60 tags, every ordered pair linked, finishes within 2 s.
    - `ALongChainDoesNotOverflow`: 10,000 tags.
  - `HierarchicalLayoutTests`: `NoTagsGiveNoPositions`; `ParentsSitAboveChildren` (the demo: each parent is above its child by a whole multiple of 130); `RowsAreCentredOnTheCanvas`
    (the first and last rows are equally far from the middle); `LongLinksAreRouted` (2 → 1, 3 → 2 and 3 → 1: only 3 → 1 is routed, through one point in the middle row);
    `SeparateGroupsStayClose` (two unlinked families: the empty band between them is at most 60 px); `TheSameRequestGivesTheSameResult`; `CancellingThrows`.
  - `LayoutInvariantTests`: `HierarchicalKeepsTheGaps` and `HierarchicalClearsLines` (0 on the demo; the total over the 50 graphs at most the fixture's);
    `HierarchicalHasFewCrossings` (the demo: at most 9, counting crossings between the straight pieces of each link's path through its waypoints).
- [x] **Step 2: Run the Domain tests.** Expect a compile failure.
- [x] **Step 3: Implement.**
- [x] **Step 4: Run the Domain tests, then the architecture tests.** Expect both to pass.
- [x] **Step 5: Commit.** `feat(✨): add the hierarchical layout`

### Task 5: The engine, Fit, the Layout slice and background running

**Files:**
- Create: `Source/Domain/Layout/`: `ILayoutEngine.cs`, `LayoutEngine.cs`, `FitCalculator.cs`, `FitRequest.cs`, `FittedView.cs`, `CanvasBox.cs`
- Create: `Source/Application/Features/Layout/ArrangeGraph/ArrangeGraphQuery.cs`, `ArrangeGraphHandler.cs`; `Source/Application/Common/Behaviours/BackgroundBehaviour.cs`
- Modify: `Source/Application/Common/Extensions/ServiceCollectionExtensions.cs`: `ILayoutEngine` → `LayoutEngine` as a singleton; `PipelineBehaviors` is
  `[typeof(BackgroundBehaviour<,>), typeof(ValidationBehaviour<,>)]`, outermost first
- Test: `Tests/Domain.Tests.Unit/Layout/LayoutEngineTests.cs`, `FitCalculatorTests.cs`; `Tests/Application.Tests.Unit/Common/Behaviours/BackgroundBehaviourTests.cs`,
  `Features/Layout/ArrangeGraphHandlerTests.cs`; `Tests/Infrastructure.Tests.Integration/Composition/MediatorTests.cs`

**Interfaces:**
- Consumes: the three layouts.
- Produces:

```csharp
public interface ILayoutEngine { LayoutResult Run(LayoutRequest request, CancellationToken cancellationToken); }
public sealed class LayoutEngine : ILayoutEngine;

public readonly record struct CanvasBox(double Left, double Top, double Right, double Bottom);   // in screen pixels from the canvas's top left
public sealed record FitRequest(IReadOnlyDictionary<int, Point2> Positions, IReadOnlyDictionary<int, NodeSize> Sizes, double VisibleWidth, double VisibleHeight,
    CanvasBox? Legend = null);   // the caller leaves out the sidebar's width, and any tags not to fit
public readonly record struct FittedView(double Zoom, double PanX, double PanY);   // screen = graph × Zoom + Pan
public static class FitCalculator { public static FittedView Fit(FitRequest request); }

public sealed record ArrangeGraphQuery(LayoutRequest Request) : IQuery<ErrorOr<LayoutResult>>;
public sealed class BackgroundBehaviour<TMessage, TResponse> : IPipelineBehavior<TMessage, TResponse> where TMessage : IMessage;
```

**Rules:**
- **Fit**, beyond §8.7: nothing to fit gives zoom 1 and no pan. A position with no size is ignored. The 12 px above counts when fitting, but not when testing against the legend.
- `BackgroundBehaviour` passes the message on inside `Task.Run`, with the token. Exceptions, cancellation included, reach the caller unwrapped.
- `ArrangeGraphHandler` only calls the engine. `OperationCanceledException` propagates (SDD §4.8).

**The large graph** (add it to `LayoutSamples`; Task 6 uses it too): 500 tags of IDs 1000 up. From `new Random(7)`: each width 50 + 15 × `Next(7)`; every 25th tag is a category;
1,000 distinct links, each from tag `a = 1 + Next(499)` to tag `Next(a)`, both counted from 0.

- [x] **Step 1: Write the failing tests.**
  - `LayoutEngineTests`: each kind gives its own layout's result; `CancellingStopsALargeLayout`: the large graph (above), cancelled after
    100 ms, throws within a further 500 ms, for Force-Directed and for Hierarchical.
  - `FitCalculatorTests`: one 100 × 30 tag at (0, 0) in 800 × 600 → zoom 3, its box and marker room centred; two tags 10,000 px apart → zoom 0.5, centred; nothing → (1, 0, 0); a
    position with no size is ignored; the demo fits inside the 32 px padding; a legend over a tag lowers the zoom until none overlaps; the demo under a legend covering everything
    stops at 0.5.
  - `BackgroundBehaviourTests`: called from a dedicated `Thread`, the next step runs on a thread-pool thread and its response comes back; an exception arrives unwrapped; an already
    cancelled token throws `OperationCanceledException` without calling the next step.
  - `ArrangeGraphHandlerTests`: passes the request and token to the engine, and its result back; cancellation propagates.
  - `MediatorTests`: `ArrangesTheDemo` (28 positions) and `HandlersRunInTheBackground` (an `ILayoutEngine` registered after `AddApplication`, sent from a dedicated `Thread`,
    records a thread-pool thread).
- [x] **Step 2: Run the Domain, Application and Infrastructure tests.** Expect compile failures.
- [x] **Step 3: Implement.**
- [x] **Step 4: Run all four test projects** (architecture included). Expect all to pass.
- [x] **Step 5: Commit.** `feat(✨): run layouts through Mediator in the background`

### Task 6: Meet and record the performance budget

**Files:**
- Create: `Tests/Domain.Tests.Unit/Layout/LayoutPerformanceTests.cs`
- Modify: whatever profiling points at in `Source/Domain/Layout/`

The graph is Task 5's large graph, in `LayoutSamples`, on a 1280 × 700 canvas.

| Case                                                | Budget |
|-----------------------------------------------------|--------|
| Fresh Force-Directed, Hierarchical and Circular     | 2 s    |
| Warm Force-Directed, after renaming the middle tag  | 0.5 s  |

- [x] **Step 1: Write the tests.** They run only when the environment variable `TAGSTUDIO_PERFORMANCE` is `1` (`Assert.SkipUnless`). Each warms up on the demo, takes the median of
  three runs, writes it to the test output, and asserts the budget.
- [x] **Step 2: Run them in Release**, with the variable set. Record the first figures in the report.
- [x] **Step 3: If a budget is missed, profile and speed it up** without changing any result: `TheGridMatchesEveryPair` must keep passing. Do not approximate (D11) or lower an
  iteration count. If it is still missed after the hot spots are dealt with, report the figures and what dominates; that is the owner's decision.
- [x] **Step 4: Run the Domain tests, then the architecture tests.** Expect both to pass.
- [x] **Step 5: Commit.** `perf(⚡): meet the layout budget`, with the figures before and after in the body (`test(✅): measure the layout budget` if no product code changed).

### Task 7: Bring the SDD up to date

**Files:**
- Modify: `Docs/Specs/1-tagstudio-tag-editor-master-design.md`

- [ ] **Step 1: Amend.**
  - *Revision History:* a row for milestone 4.
  - *§4.5:* `ILayoutEngine`'s implementation is `LayoutEngine`, registered by Application. *§4.8:* drop "(milestone 4)".
  - *§8.1:* the contract as built; what `Routes` holds; a position is a centre.
  - *§8.4:* how depths treat loops. *§8.6:* what unaffected tags feel; `LayoutSignature` and `LayoutChanges`. *§8.7:* `FitRequest` and the nothing-to-fit case.
  - *§8.8:* the C# figures, and how the grid stays exact; that a crowded graph can use up the settle rounds with some gaps unmet, as the prototype does.
  - *§12.2 or a new subsection:* the layout baseline fixture. *§12.3:* the demo's canvas is 1280 × 700, and D16 compares totals.
  - *§14.2:* **C14**, the warm run: the spec's forces against the spec's limits. *§14.3:* the NFR-1 risk, now measured.
  - *Appendix A:* the rulings below that survive review.
- [ ] **Step 2: Check the wrap** (180 characters, PowerShell `[string].Length`; tables exempt).
- [ ] **Step 3: Commit.** `docs(📝): align the SDD with the layout engine`

## After Task 7 (controller)

- [ ] `dotnet clean Erdmier.TagStudioTagEditor.slnx; dotnet build Erdmier.TagStudioTagEditor.slnx`: no warnings or errors. Then `dotnet test --solution
  Erdmier.TagStudioTagEditor.slnx`: all pass. Then Task 6's tests in Release.
- [ ] Run the app once: it still starts, with every service resolving. Close it.
- [ ] Final whole-branch review and its fix waves, as `CLAUDE.md` sets out; record the figures and clean up the ledger.
- [ ] Push the branch and open a pull request.

## Rulings in This Plan

Taken without the owner. **The first is the one to look at**; the rest cost little to reverse.

| Ruling                                                                                                                   | Why                                                                                                          | Cost if wrong                       |
|--------------------------------------------------------------------------------------------------------------------------|--------------------------------------------------------------------------------------------------------------|-------------------------------------|
| In a warm run, unaffected tags feel only the pull home, not the other forces as §8.6 says.                               | As specified, the whole graph shifts 18 px after any edit, so §12.3's own limits fail 95 times in 101.       | One condition in the force loop.    |
| Loops: skip each link that closes one, then take the longest chain. Loop-free graphs are unchanged.                      | The prototype's search is exponential on loops, so one bad graph would hang the layout.                      | Other rows for graphs with loops.   |
| D16's "no worse than the prototype" compares totals over the 50 graphs.                                                  | One graph's count can flip on the last digit of a cosine.                                                    | One assertion.                      |
| "No line through a tag on the demo" is tested at 1280 × 700 only.                                                        | At some other sizes the prototype itself leaves one.                                                         | One number.                         |
| A canvas side below 1 counts as 1.                                                                                       | A minimised window would otherwise give `NaN` positions.                                                     | One line.                           |
| The speed budget is asserted only by the opt-in test.                                                                    | §12.1 says so; timing tests fail at random on a busy machine.                                                | One condition.                      |
