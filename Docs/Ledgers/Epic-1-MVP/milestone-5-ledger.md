# Milestone 5 — Graph Canvas Ledger

**Date:** 2026-12-09

Plan: [`Docs/Plans/Epic-1-MVP/milestone-5-graph-canvas.md`](../../Plans/Epic-1-MVP/milestone-5-graph-canvas.md) · Branch: `feat/milestone-5-graph-canvas`

## Pre-Flight Scan

| Tasks       | Produces → consumes                                                   | Finding                                                                  |
|-------------|-----------------------------------------------------------------------|--------------------------------------------------------------------------|
| 1 → 3, 4    | Label widths; brushes and `RenderedFrame` → coordinator and drawing    | Consistent.                                                              |
| 2 → 3, 4, 5 | `GraphScene`, viewport, link paths, hit testing → the rest            | Consistent.                                                              |
| 4 → 5       | `GraphCanvas`, drawn → the same control, answering input              | Both edit one file, in order.                                            |
| 3, 4, 5 → 6 | Coordinator and canvas → the view model and view                       | Task 6's test with real services would log to the owner's folder: see R9. |
| 4, 5, 6 → 7 | The canvas → the measurement                                          | Consistent.                                                              |
| 1–7 → 8     | The built code and figures → SDD amendments                           | Consistent.                                                              |

## Rulings

- **R1.** Load Demo joins the File menu now. **The owner saw R1 to R4 before saying go.** Cost if wrong: one menu item.
- **R2.** Opening a graph blanks the canvas until its first layout. Cost if wrong: one assignment.
- **R3.** A touchpad's fractional wheel step zooms by that fraction. Cost if wrong: one line.
- **R4.** Search and lens drawing wait for milestone 8. Cost if wrong: doing it then.
- **R5.** Dimmed tags are drawn as one group before the others. Cost if wrong: one loop.
- **R6.** `SpatialGrid` becomes public. Cost if wrong: one keyword.
- **R7.** No `IUiDispatcher` yet. Cost if wrong: one interface.
- **R8.** 60 fps is measured once and recorded, not tested. Cost if wrong: a slowdown could go unseen.
- **R9.** Task 6's test with real services composes them over a temporary folder, so tests never write to the owner's log. Cost if wrong: one helper.
- **R10.** Links are drawn as one mesh of triangles through Skia, so their antialiasing differs slightly from before: 92–98% of pixels are within 2 of 255, and over 99% within 4.
  Without it, 60 fps is out of reach. Cost if wrong: reverting one commit, and 15 fps on 1,000 tags.
- **R11.** The app uses DirectComposition with a flip swap chain instead of Avalonia's default. It rules out acrylic, which the app does not use, and falls back to the default.
  Without it 1,000 tags miss the goal: 17–25 ms a frame. Cost if wrong: six lines in `Program.cs`.
- **R12.** Dashed links are drawn over plain ones rather than in graph order, so that one shader serves them all. Cost if wrong: one sort.

## Progress

- **Task 1** (`b18a47a`, `4b5b43f`): colours, label widths, real pixels in tests. Review: two small misses, fixed.
- **Task 2** (`fb45552`): viewport, tag outline, link path, hit testing. Plan defect: the corner point (49, 14) is outside a 5 px corner, so it is tested at margin 1. Approved.
- **Task 3** (`06f63c1`, `6d5d764`): the layout coordinator. Review: a re-entrant call from a scene handler was lost; fixed, re-reviewed, approved.
- **Task 4** (`865ce71`, `4fa733a`): drawing. Review: links routed by Hierarchical vanished at the view's edge, and some drawing tests could not fail; fixed.
- **Task 5** (`0f1849d`, `4dbfafc`): mouse input. Review: a pan outlived its button when another was held, and Alt-drag would open the File menu. The first is fixed here, the
  second in Task 6; re-reviewed, approved.
- **Task 6** (`bd6f7fb`, `6914292`): the demo in the window. Tried in the real app through UI Automation: it loads, fits, and survives maximise, minimise and restore. Nobody has
  yet dragged, hovered or zoomed by hand. Review: three edge cases, fixed; re-reviewed, approved.
- **Task 7** (`e8a8416`, `2a513b6`): 60 fps on 1,000 tags and 2,000 links, which a first attempt put at 15 fps and gave up on; a second, on Opus, met it. Median / p95 frame: pan
  67/114 → 6/11 ms, zoom 59/83 → 4/9, pan with a tag selected 51/82 → 5/12 (Release, 1920 × 1009, 120 Hz, Iris Xe). Review: dashed and routed links took up to 1.3 s to rebuild,
  and no test covered the caches; fixed.
- **Task 8**: the SDD brought up to date.
- **Final review:** ready to merge, with nothing Critical or Important; its small findings are fixed.

## Outstanding

- **When a big library is first opened:** Hierarchical on 1,000 tags at 10% zoom can take 18–31 ms a zoom step (a coarser curve tolerance would cut its points by a fifth), and 1–2%
  of Force-Directed pan frames take about 30 ms, unexplained. At 10,000 tags, far past NFR-4, opening
  a graph would hold the window for 1–2 s, and each edit for 0.3–0.7 s, to measure and prepare the names.
- **When a scaled screen or remote desktop is to hand:** the drawing and the composition mode are untried there.
- **Owner:** `CLAUDE.md` still says `Domain.Tests.Unit` is yet to come, and its `Tests/` tree leaves it out (from milestone 2).

## Incidents

- The owner asked for commits without signing until they say to resume. Those after `06f63c1` are unsigned until noted here.
