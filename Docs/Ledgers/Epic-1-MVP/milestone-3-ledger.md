# Milestone 3 — Graph File Ledger

**Date:** 2026-12-09

Plan: [`Docs/Plans/Epic-1-MVP/milestone-3-graph-file.md`](../../Plans/Epic-1-MVP/milestone-3-graph-file.md) · Branch: `feat/milestone-3-graph-file`

## Pre-Flight Scan

| Tasks      | Produces → consumes                                                       | Finding     |
|------------|---------------------------------------------------------------------------|-------------|
| 1 → 2      | `GraphFileReader`, `GraphFileFormat`, `IGraphStore` → the store and the demo | Consistent. |
| 1, 2 → 3   | `IGraphStore`, `IDemoGraphSource` → document slices                       | Consistent. |
| 2, 3 → 4   | Registrations and document slices → `MediatorTests`                       | Consistent. |
| 1–4 → 5    | The built interfaces → SDD amendments                                     | Consistent. |
| Each alone | Its tests against its interfaces                                          | Consistent. |

## Rulings

- **R1.** `GraphDocument.Layout` can be null, because §6.2 says a missing layout leaves the current one alone. Cost if wrong: One property's type.
- **R2.** A file holding text that cannot be decoded is refused, not opened with replacement characters that a save would keep. Cost if wrong: One decoding step.
- **R3.** A tag whose ID is above `int.MaxValue` is skipped, with the usual repair message. Cost if wrong: Wider IDs throughout the app. TagStudio never gets there.
- **R4.** Repairs and errors carry data, not wording: §9.7 puts all text in Presentation (milestone 6). Cost if wrong: None.
- **R5.** The log may hold a file's path, inside an error's reason, but never its contents. Cost if wrong: Dropping one log parameter.
- **R6.** Saving an empty graph is allowed here; the UI disables Save (§6.2). Cost if wrong: One validator.

## Plan Defects

- Task 1 told the reader to test for whole numbers with `TryGetDecimal`, which rounds `1e-30` to 0, so such a tag opened as built-in tag 0. `TryGetDouble` matches the prototype.

## Progress

Complete: five tasks, each reviewed, then a whole-branch review and one fix wave whose re-review was clean. The clean build has no warnings, and all 196 tests pass.

- **Task 1**, reading and repairing (`c93ca60..8521e9c`): one fix round, for two required repair cases without a test.
- **Task 2**, saving and the demo graph (`f6d0b69..99a75b3`): approved first time.
- **Task 3**, document slices (`ce5c998..196935b`): one fix round. A recovery copy's name followed the user's regional calendar, so its year was wrong on a Thai system.
- **Task 4**, editing slices (`0ea38e6..6d9063b`): approved first time.
- **Task 5**, SDD amendments (`ba71e49..bc976fc`): reviewed with the whole branch.
- **Final review** (`d055bee..83aa3b2`): nothing Critical and one Important. A save was not flushed to disk before the move, so a power cut could lose both copies.
- **Fix wave** (`233ff2f..92485da`): fixed that, every deferred Minor, and the review's small findings on the save error's wording, logged repair counts, test gaps and the SDD.

## Outstanding

- **Owner:** `CLAUDE.md` still says `Domain.Tests.Unit` is yet to come, and its `Tests/` tree leaves it out (from milestone 2).
- **Left as they are:**
  - A file name over about 218 characters opens but cannot be saved, because the temporary name is longer. Nothing is lost, and the save reports the failure.
  - A file over about 2 GB is expected to throw rather than be refused (not tested).
  - Undecodable text in a value the app never reads, such as `savedAt`, does not refuse the file. Such values are never written back.
  - A number beyond double precision, such as `1e-400`, still reads as a whole number, as it does in the prototype.

## Incidents

None.
