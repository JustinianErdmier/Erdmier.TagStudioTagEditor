# Milestone 7 — Editing Ledger

**Date:** 2026-12-22

Plan: [`Docs/Plans/Epic-1-MVP/milestone-7-editing.md`](../../Plans/Epic-1-MVP/milestone-7-editing.md) · Branch: `feat/milestone-7-editing`

## Pre-Flight Scan

| Tasks | What one gives the other | Found |
|-------|--------------------------|-------|
| 1 → 3 | `DocumentService.EditAsync(Func<TagGraph, Task<TagGraph?>>)` | Agrees. |
| 2 → 3 | `TagEditorViewModel`, its `Draft` and `CloseRequested` | Agrees. |
| 3 → 4, 5 | `TagCommands` | Agrees. Task 5 adds its listening to `GraphViewModel`. |
| 4 → 5 | `MainWindowViewModel`'s constructor and `ShellProbe` | Both add a parameter; they run in order. |
| 1–5 → 6 | The whole app | Agrees. |

Each task's tests match its rules, and no plan text asks for what a review would call a defect. The SDD differs only where the rulings say.

## Rulings

The owner was shown R1 to R3 before saying to continue.

| # | Ruling | Cost if wrong |
|---|--------|---------------|
| R1 | While the editor or the delete prompt is open, the main window will not close, not even from the taskbar or by signing out. | One condition. |
| R2 | The context menu stays on the screen but may reach past the window's edge. | A custom popup. |
| R3 | The search and lens parts of the menu and sidebar wait for milestone 8. | None. |
| R4 | Edits run one at a time with the File commands, and milestone 6's guards against an edit during a load or save go. | Restoring one commit's code. |
| R5 | `Enter` in the parent search adds the first match, and never saves. | One key handler. |
| R6 | A toolbar button keeps the focus after a click, so `Delete` and `Enter` then need a click on the canvas first; a sidebar chip hands the focus to the canvas. | One line. |
| R7 | Aliases are left as they were unless their text is touched, since one may hold a comma. | One condition. |
| R8 | A new tag is not selected, and the view does not move to it. | One line. |
| R9 | The sidebar is not animated, and its buttons have no emoji. | A few lines of XAML. |

## Defects Found in the Plan

## Progress

- **Task 1** (`b393876`): edits go through the gate. Approved; four small test and comment tidy-ups go into Task 3's commit.
- **Task 3** (`9a473c1`): creating, editing and deleting, with Task 1's tidy-ups. In review.
- **Task 2** (`c811783`, fixed in `095e36a`): the tag editor. Review: `Enter` undid a choice just made, and names lost underscores; the fix made `Enter` remove a second parent.
- **Task 4** (`46c301e`): the sidebar. In review.
- **Task 5** (`aa8059d`): double-clicks, keys and the context menu. In review.
- **Task 6** (`777c4cd` tests, `383a110` SDD): AS-1, 3, 4, 5 and 7 run end to end; the real app was tried. In review.

## Outstanding

## Incidents

- Commits on this branch are unsigned: the owner's instruction of milestone 5 to skip signing until told otherwise still stands.
