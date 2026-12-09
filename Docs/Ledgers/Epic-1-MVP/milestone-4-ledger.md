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
- **R7.** The circle starts with its first tag's centre at the top, as §8.5 says; the prototype starts half that tag's share further round. Cost if wrong: One line.

## Plan Defects

- Task 1's test put a lone tag at the top of the circle, where the prototype's formula puts it at the bottom (R7).

## Figures

None yet.

## Progress

- **Task 1:** complete (`3c75467..64de22b`, review clean after fix round 1 of 5: the test counter for lines through tags was missing).
  - Minor, deferred: the circle's cancellation test stops at the first check, so nothing pins the check inside its growth loop.

## Outstanding

- **Owner:** `CLAUDE.md` still says `Domain.Tests.Unit` is yet to come, and its `Tests/` tree leaves it out (from milestone 2).

## Incidents

- Commit signing timed out once, so the plan and this ledger share one commit (`3c75467`).
