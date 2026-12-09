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

- **Task 1:** complete (`c93ca60..8521e9c`, review clean after fix round 1 of 5: two required repair cases were untested).
  - Minor, deferred: an ID such as `1e-30` rounds to 0 in `decimal` and opens as tag 0.
  - Minor, deferred: uneven column alignment at `GraphFileReader.cs:67-70`.
- **Task 2:** complete (`f6d0b69..99a75b3`, review clean).
  - Minor, deferred: the temporary file is not flushed to disk before the move, so a power cut could leave the saved file empty.
  - Minor, deferred: `FixedTimeProvider` converts to UTC itself, so no test proves the writer does.
  - Minor, deferred: no test pins the relaxed escaping (`é` and `'` written as they are).
- **Task 3:** complete (`ce5c998..196935b`, review clean after fix round 1 of 5: a recovery copy's name followed the user's regional calendar).
  - Minor, deferred: a constant between two static fields in `SaveGraphHandlerTests.cs`.
- **Task 4:** complete (`0ea38e6..6d9063b`, review clean).
  - Minor, deferred, all in `MediatorTests.cs`: exclusions are only compared when empty; the log test does not assert the sensitive paths logged, and its file name would
    trip it falsely; the recovery test compares little; `UpdateTagCommand` is never sent; a needless encoding and `using`.
  - Minor, deferred: `Editing` usings out of order in the Application tests' `GlobalUsings.cs`.
- **Task 5:** built (`ba71e49..bc976fc`); reviewed with the whole branch.
- **Final review** (`d055bee..83aa3b2`): ready with fixes. One Important: a save was not flushed to disk before the move, so a power cut could lose it. One fix wave.

## Outstanding

- **Owner:** `CLAUDE.md` still says `Domain.Tests.Unit` is yet to come, and its `Tests/` tree leaves it out (from milestone 2).

## Incidents

None yet.
