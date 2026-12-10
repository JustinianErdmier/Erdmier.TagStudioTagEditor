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

## Progress

- **Task 1** (`b18a47a`, `4b5b43f`): colours, label widths, real pixels in tests. Review: two small misses, fixed.
- **Task 2** (`fb45552`): viewport, tag outline, link path, hit testing. Plan defect: the corner point (49, 14) is outside a 5 px corner, so it is tested at margin 1. Approved.
- **Task 3** (`06f63c1`, `6d5d764`): the layout coordinator. Review: a re-entrant call from a scene handler was lost; fixed, re-reviewed, approved.
- **Task 4** (`865ce71`, `4fa733a`): drawing. Review: links routed by Hierarchical vanished at the view's edge, and some drawing tests could not fail; fixed.
- **Task 5** (`0f1849d`, and the commit before this line): mouse input. Review: a pan outlived its button when another was held, and Alt+drag would open the File menu. The first is fixed; Task 6 fixes the second.
- **Task 6** (`bd6f7fb`, and the fix before this line): the demo in the window. Tried in the real app through UI Automation: it loads, fits, and survives maximise, minimise and restore. Review: three edge cases, fixed. The controller's re-review follows.
<!-- progress -->

## Outstanding

- **Owner:** `CLAUDE.md` still says `Domain.Tests.Unit` is yet to come, and its `Tests/` tree leaves it out (from milestone 2).

## Incidents

- The owner asked for commits without signing until they say to resume. Those after `06f63c1` are unsigned until noted here.
