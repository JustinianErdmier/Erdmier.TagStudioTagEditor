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
- **R8.** The fixture script hands the prototype its category IDs in ID order, as the port uses them. Their order changes the last digit of a sum, which these layouts
  amplify: the prototype's total of lines through tags is 10 one way and 14 the other. Cost if wrong: A stricter test.
- **R9.** `SpatialGrid` collects every index in a box, rather than finding the next one: asking again and again was slow in crowded places. Cost if wrong: None.
- **R10.** Hierarchical is also pinned to the prototype's own positions on six graphs, although §14.3 prefers invariants: the invariants alone let three of its steps be
  deleted unnoticed. Cost if wrong: One fixture.
- **R11.** Fit keeps §8.7's limit of 20 steps, so a small graph can, rarely, keep a tag under the legend above 50% zoom. §12.3 says otherwise and is amended. Cost if wrong:
  One constant.
- **R12.** Force-Directed scans packed arrays, with a remembered "may be near" bit for each pair, instead of using §8.8's grids. At 500 tags the grids took 10.4 s and this
  takes 1.6 s, with the same results bit for bit. §8.8 is amended. Cost if wrong: Speed on graphs far past 500 tags.

## Plan Defects

- Task 1's test put a lone tag at the top of the circle, where the prototype's formula puts it at the bottom (R7).
- Task 4's tests did not exercise neighbour swaps, band compression or line clearing (R10).

## Figures

None yet.

## Progress

- **Task 1:** complete (`3c75467..64de22b`, review clean after fix round 1 of 5: the test counter for lines through tags was missing).
  - Minor, deferred: the circle's cancellation test stops at the first check, so nothing pins the check inside its growth loop.
- **Task 2:** complete (`dbf6aa0..ee368b8`, review clean; the reviewer also matched grid against all-pairs in 240 runs of their own). 500 tags take 12–13 s before Task 6.
  - Minors: tidied at the start of Task 3.
- **Task 3:** complete (`18bd8ff..518284d`, review clean). Unaffected tags move 0.5–1.1 px on average and 13.9 px at most in the four tested edits.
  - Minor, deferred: the signature tests' renames change only widths, so a signature holding names would pass.
  - Minor, deferred: `StartFromPrevious` has an unused parameter, and two lines run past 180 characters.
  - Minor, deferred: warm rules without a test: an unlinked new tag's start, a null `Affected`, and deletions or category changes against the referee.
  - Minor, deferred: a previous position that is not finite is accepted.
- **Task 4:** complete (`f017c62..325e001`, review clean after fix round 1 of 5: three steps could be deleted without a test failing). The reviewer found it bit-for-bit equal to the
  prototype on 900 graphs.
  - Minor, deferred: a missing space at `LayoutInvariantTests.cs:84`.
- **Task 5:** complete (`55b6d5c..b9aa35d`, review clean; its one Important was a contradiction in the SDD, settled by R11).
  - Minor, deferred: Fit's unclamped zoom and legend steps are loosely tested.
  - Minor, deferred: no test shows that `BackgroundBehaviour` passes the token on, or that it is outermost.
  - Minor, deferred: the large-layout cancellation test could, in theory, fail at random; a failure inside a test's own thread would crash the test run.
- **Task 6:** complete (`07f7212..dd2c6ea`, review clean after fix round 1 of 5: it missed the 2 s budget). Two reviewers found the results bit-for-bit equal to all-pairs runs.
  - Minors, deferred: two stale comments, spaced indexers in `OverlapPassTests`, and some lines past 180 characters.
- **Task 7:** complete (the SDD). Reviewed with the whole branch.

## Outstanding

- **Owner:** `CLAUDE.md` still says `Domain.Tests.Unit` is yet to come, and its `Tests/` tree leaves it out (from milestone 2).

## Incidents

- Commit signing timed out once, so the plan and this ledger share one commit (`3c75467`).
