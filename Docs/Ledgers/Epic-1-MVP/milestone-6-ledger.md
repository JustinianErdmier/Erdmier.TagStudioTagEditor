# Milestone 6 — Shell and Documents Ledger

**Date:** 2026-12-09

Plan: [`Docs/Plans/Epic-1-MVP/milestone-6-shell-and-documents.md`](../../Plans/Epic-1-MVP/milestone-6-shell-and-documents.md) · Branch: `feat/milestone-6-shell-and-documents`

## Pre-Flight Scan

Every task's inputs are produced by an earlier one. Nothing in the plan contradicts the SDD but what its rulings say.

## Rulings

The owner saw R1 and R2 before saying go.

| # | Ruling | Cost if wrong |
|---|--------|---------------|
| R1 | **+ New Tag** waits for milestone 7, in the toolbar and on the start screen, though its message already says "Create a tag". | Two buttons. |
| R2 | **Nothing can be edited yet**, so the discard prompt is built and tested but cannot be seen by using the app. | None. |
| R3 | The window will not close while a file is being opened or saved. | One condition. |
| R4 | Toasts for New, Close, Load Demo, Open and Save use the prototype's wording; cancelling a picker shows none. | A few strings. |
| R5 | A toast is cut after six lines. | One number. |
| R6 | "1 tags · 0 relationships" stays as the SDD words it. | One string. |
| R7 | `DocumentService` holds the File commands itself. | Moving six methods. |
| R8 | `DocumentService` may run a little over the 300-line guide: splitting the one place that guards the document would make it harder to follow. | Splitting a file. |

## Progress

- **Task 1** (`ab01d64`): string resources, and the check for text left in a view. Approved. The check does not see words inside a binding's `StringFormat`.
- **Task 2** (`3acd102`): toasts. Approved; two small tidy-ups go into a later task's commit.
- **Task 3** (`5185d53`): the prompt and the pickers. Review: the prompt could be minimised, leaving the app looking frozen; fixed with Task 5.
- **Task 4** (`033a112`, fixed in `5066bba`): the document lifecycle. Review: an edit made while a file loads, or while the prompt saves, would have been thrown away once
  milestone 7 can edit, and some notifications were untested.
- **Task 5** (`1644dc5`, tests fixed in `a10def5`): the menu bar, the title and closing, with the fixes from Tasks 1 to 3. Review: no defect in the app, but nothing tested that the
  title follows the file's name and unsaved mark.
- **Task 6** (`42155ed`, fixed in `c673b1d`): the toolbar and the start screen. Review: reopening the file already open could lose an edit made while it loads, and nothing tested
  that the window holds the toolbar and the message.
- **Task 7** (`8343ee4`, `f506e68`): the acceptance tests, the app tried by UI Automation, and the SDD. No defect found in the app.
- **Final review:** ready, with no Critical or Important finding. Its minor ones, tests and documents but for the Cancel button's colours, are fixed in the commit that follows.

### Untried in the Real App

- The discard prompt, and closing with unsaved changes or while busy: nothing can edit before milestone 7.
- The taskbar's close button, the mouse wheel and dragging, scaled and multiple screens, and large graphs.

## Outstanding

- **Milestone 7, with the canvas's keys:** a toolbar button keeps the focus after a click, so `Delete` and `Enter` will not reach the canvas until it is clicked. Decide
  whether to send the focus back.
- **Owner, by hand:** signing out of Windows with unsaved changes should ask first; possible from milestone 7.
- **Milestone 7, its first task:** `DocumentService.EditAsync(graph)` cannot tell a stale edit. The editing handlers run off the UI thread, so an edit could arrive after another
  document has opened and put the old graph under the new file's name. Give it the graph the edit was made from, and do nothing when that is no longer the open one.
- **Owner:** `CLAUDE.md` still says `Domain.Tests.Unit` is yet to come, and its `Tests/` tree leaves it out (from milestone 2).

## Incidents

- **Defect in the plan:** Task 4 did not say what becomes of an edit made while a file loads. The review found it.
- A toast test failed now and then: headless hit tests read the last rendered frame. `HeadlessFrames.Settle` renders one first.
- The owner asked, during milestone 5, for commits without signing until they say to resume. This milestone's commits are unsigned.
