# Milestone 2 — Domain Model Ledger

**Date:** 2026-12-09

Plan: [`Docs/Plans/Epic-1-MVP/milestone-2-domain-model.md`](../../Plans/Epic-1-MVP/milestone-2-domain-model.md) · Branch: `feat/milestone-2-domain-model`

## Pre-Flight Scan

| Tasks      | Produces → consumes                                                     | Finding                                                                                             |
|------------|-------------------------------------------------------------------------|-----------------------------------------------------------------------------------------------------|
| 1 → 2      | `Tag`, `TagGraph.From`, `Tag.Normalised` → edits built through `From`   | Consistent.                                                                                         |
| 1 → 3      | `ParentsOf`, `ChildrenOf`, `ById` → hierarchy, categoriser              | Consistent.                                                                                         |
| 2 → 3      | `Update` → `CategoriesAreCachedPerGraph`                                | Consistent; Task 3 does not list Task 2 under Consumes, but Task 2 comes first.                     |
| 1, 3 → 4   | `DisplayName`, `CategoriesOf`, `TagHierarchy` → search and lens         | Consistent.                                                                                         |
| 1–4 → 5    | The built interfaces → SDD amendments                                   | Consistent.                                                                                         |
| 1, 3 → 6   | `From`, `CategoriesOf` → parity test                                    | Consistent. Needs the owner's approval to run downloaded code.                                      |
| 1, 4, 6    | All edit `Domain.Tests.Unit.csproj`                                     | Consistent: separate items.                                                                         |
| Each alone | Its tests against its interfaces                                        | Consistent.                                                                                         |

## Rulings

- **R1.** Ruling: `TagGraph.From` throws on an invalid graph — milestone 3's reader repairs files before calling it — cost if wrong: changing one signature to `ErrorOr`.
- **R2.** Ruling: a draft naming a missing parent is refused, not repaired — the editor can never produce one — cost if wrong: one condition.
- **R3.** Ruling: R-6 and R-3 stand where they differ from TagStudio 9.6.4 (SDD §14.2, C11 and C12) — the SDD is the contract — cost if wrong: one condition each.
- **R4.** Ruling: `GetTagCategories` keeps TagStudio's full 1,023 steps inside a loop — strict parity — cost if wrong: more than first thought. The final review measured
  the first `CategoriesOf` after an edit, on one loop of N tags with about 2N links (Debug build): 20 tags 69 ms, 50 tags 386 ms, 100 tags 1.3 s, 200 tags 6.2 s, 500 tags
  30.6 s. A breadth-first walk that skips tags already visited, under the same cut-off, gives the same answer in linear time: only *which* tags can be reached in 1 to 1,023
  steps matters. **For the owner to decide.**
- **R5.** Ruling: the run uses a branch in the main checkout, and this file is its only ledger — `CLAUDE.md` asks for both — cost if wrong: none.
- **R6.** Ruling: edits re-check the graph through a private `Build` instead of `From`, which copies every tag — the plan also wants untouched tags to stay the same instances
  — cost if wrong: one private method.

## Plan Defects

- Task 2 said edits build through `From` *and* leave other tags as the same instances; both cannot hold (R6).
- Task 2's R-6 example deletes tag 2, which is built-in and cannot be deleted. The test uses IDs from 1001.

## Progress

- **Task 1:** complete (`b0b3821..d0146ed`, review clean after fix round 1 of 5: link and exclusion order no longer rests on `HashSet` enumeration).
  - Minor, deferred: `InvalidGraphsThrow` asserts only the exception type, so the duplicate-ID case would pass without its own check.
  - Minor, deferred: the graph's read-only members are raw arrays and a `Dictionary`, so a downcast could change them.
  - Minor, deferred: uneven column alignment at `TagGraph.cs:43-45`.
- **Task 2:** complete (`e729bb8..79ec886`, review clean).
  - Minor, deferred: deleting a negative ID gives `Tag.BuiltIn`, not `Tag.NotFound`.
  - Minor, deferred: `TagGraph.Apply`'s `tags` parameter is always `Tags`.
  - Minor, deferred: `UpdateReplacesFieldsInPlace` leaves out `DisambiguationId`.
  - Minor, deferred: nothing tests that a blank name is reported before a missing parent.
- **Task 3:** complete (`2af521c..d76bb32`, review clean).
  - Minor, deferred: the cached category sets are `HashSet`s behind `IReadOnlySet`, so a downcast could change them.
  - Minor, deferred: the `_categories` field is declared after the constructor that assigns it.
  - Minor, deferred: no test that a stale exclusion stays out of `OptedOut`, or of one shown and one excluded category together.
  - Minor, deferred: a 5,000-tag chain may be too short to catch a recursive version.
- **Task 4:** complete (`c75b93b..6434251`, review clean).
  - Minor, deferred: `ChildTagsAreListedApart` would pass if only direct children were found.
  - Minor, deferred: no lens test for a category that excludes itself.
  - Minor, deferred: `FindsByEachField` checks five cases in one fact, so the first failure hides the rest.
  - Minor, deferred: uneven column alignment in `CategoryLens.cs`.
- **Task 5:** complete (`a180603..6fef75d`, review clean).
  - Minor, deferred: SDD §5's opening still says every rule mirrors 9.6.4; C11 and C12 are exceptions.
  - Minor, deferred: SDD §5.5 omits the graph argument from the `TagHierarchy` signatures.
  - Minor, deferred: SDD §5.2's table omits `Tag.NameRequired`, and `Tag.NotFound` for `Update`.
  - Minor, deferred: SDD §14.2's introduction does not cover conflicts with TagStudio itself.
- **Task 6:** complete (`b55d11e..9a5f0f7`, review clean). The C# port matches TagStudio 9.6.4 on all 300 graphs and 2,411 tags. Ignoring exclusions makes the test fail.
- **Final review** (`1a02a22..9a5f0f7`): ready with fixes; no defect in the code. One fix wave for the deferred Minors and documentation drift. Left as they are, on the
  reviewer's advice: read-only members that a deliberate downcast could change (Tasks 1 and 3), and `UpdateReplacesFieldsInPlace` without `DisambiguationId` (Task 2),
  which another test covers.

## Outstanding

- **Owner, before milestone 4:** allow the visited set in R4, or keep the literal port. Milestone 4's random 500-tag graph will contain a giant loop.
- **Owner:** `CLAUDE.md` still says `Domain.Tests.Unit` is yet to come, and its `Tests/` tree leaves it out.
- **Owner, before the first release:** `TagCategoriser` is a C# port of a GPL-3.0 function, which may bear on this project's licence.

## Incidents

- While the plan was being written, Claude's permission checks blocked a trial run of the parity generator, because it would run Python downloaded from TagStudio.
- 2026-12-09: asked again before Task 6, the owner allowed the generator to download and run TagStudio's `get_tag_categories`.
