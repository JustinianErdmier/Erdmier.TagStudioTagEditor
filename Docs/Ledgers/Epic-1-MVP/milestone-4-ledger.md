# Milestone 4 — Layout Engine Ledger

**Date:** 2026-12-09

Plan: [`Docs/Plans/Epic-1-MVP/milestone-4-layout-engine.md`](../../Plans/Epic-1-MVP/milestone-4-layout-engine.md) · Branch: `feat/milestone-4-layout-engine`

## Pre-Flight Scan

| Tasks       | Produces → consumes                                          | Finding     |
|-------------|--------------------------------------------------------------|-------------|
| 1 → 2, 3, 4 | The contract, gap rules, link geometry, fixture → the layouts | Consistent. |
| 2 → 3       | `ForceDirectedLayout` → warm runs                            | Consistent. |
| 2 → 4       | `SpatialGrid` → Hierarchical's line clearing                 | Consistent. |
| 1–4 → 5     | The three layouts → `LayoutEngine`                           | Consistent. |
| 5 → 6       | The large graph → the performance tests                      | Consistent. |
| 1–6 → 7     | The built code and figures → SDD amendments                  | Consistent. |

## Rulings

- **R1.** In a warm run, unaffected tags feel only the pull home. **The owner saw this before saying go.** Cost if wrong: One condition in the force loop.
- **R2.** Depths skip each link that closes a loop, then take the longest chain. Cost if wrong: Other rows for graphs with loops.
- **R3.** D16 compares totals over the 50 graphs. Cost if wrong: One assertion.
- **R4.** "No line through a tag on the demo" is tested at 1280 × 700 only. Cost if wrong: One number.
- **R5.** A canvas side below 1 counts as 1. Cost if wrong: One line.
- **R6.** The speed budget is asserted only by the opt-in test. Cost if wrong: One condition.

## Plan Defects

None yet.

## Figures

None yet.

## Progress

## Outstanding

- **Owner:** `CLAUDE.md` still says `Domain.Tests.Unit` is yet to come, and its `Tests/` tree leaves it out (from milestone 2).

## Incidents

None yet.
