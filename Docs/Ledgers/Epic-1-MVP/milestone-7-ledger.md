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

The owner was shown R1 to R3 before saying to continue. R10 onwards were taken while building.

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
| R10 | In a loop of tags, the categories of a parent just removed can stay listed in the editor, as in the prototype. | One filter. |
| R11 | In the editor, `Enter` on a check box, radio, eye or a × that was only clicked saves; `Space` toggles. On a button reached by `Tab`, `Enter` presses it. | One key handler. |
| R12 | The sidebar scrolls to its top when another tag is selected, and keeps its place after an edit. | One line. |
| R13 | The editor window moves by itself only when growing would take its bottom off the screen. | One method. |
| R14 | One press of `Enter` does one thing: its repeats are ignored in every window. | One type, `HeldEnter`. |
| R15 | From the keyboard, the context menu opens at the bottom left of the selected tag. | One method. |
| R16 | Saving the editor without a change still marks the graph modified, as in the prototype. | One comparison. |

## Defects Found in the Plan

- **The double-click.** The first click opens the sidebar and slides the view, so the second press may land on the sidebar. The canvas now listens for it on the whole window.
- **The chip.** The plan said that a chip keeps the focus. Its row is rebuilt when it is used, so the focus went nowhere; it now goes to the canvas (R6).
- **A held `Enter`.** The plan tested only the release after saving. Holding the key opened, saved and reopened the editor.
- **The menu key.** The plan left its place to Avalonia, which centres the menu under the whole canvas.

## Progress

- **Task 1** (`b393876`): edits go through the gate. Its review's four small tidy-ups are in Task 3's commit.
- **Task 2** (`c811783`, fixed in `095e36a`, `f447f4a` and `8f2ac0a`): the tag editor. The reviews found that `Enter` undid a choice just made, names lost underscores, and the
  window jumped.
- **Task 3** (`9a473c1`, fixed in `f447f4a` and `8f2ac0a`): creating, editing and deleting.
- **Task 4** (`46c301e`, fixed in `04fef09`): the sidebar.
- **Task 5** (`aa8059d`, fixed in `7e44fa9`): double-clicks, keys and the context menu.
- **Task 6** (`777c4cd` tests, `383a110` SDD, fixed in `7107815`): AS-1, 3, 4, 5 and 7 run end to end.
- **Whole-branch review:** nothing Critical or Important. Its minor points, and code from `7e44fa9` that proved unneeded, went into one last fix round (`b39da6e`).

Tried in the running app on Windows, with the demo graph and simulated mouse and keyboard messages: double-click and right-click near the right edge, moving an open menu, the menu
key, a held `Enter`, adding a child from the menu, `Delete`, the delete prompt, and the editor over a maximised window with ten parents. That found one defect: the parent search's
suggestions opened out of sight.

## Outstanding

**To try by hand, when convenient**

- `Shift+F10`, touch-and-hold, and the editor moving between screens with different scaling. No test can reach these.
- Signing out of Windows with the editor open, and with unsaved changes (the latter carried over from milestone 6).

**Known limits, not fixed**

- After an edit, the layout can move the selected tag under the sidebar: the SDD pans only when a tag is selected.
- If `Enter` accepts a file picker and is kept down, the editor may open once, since the hold ends when the app loses the activation. Nothing is saved.

**For the owner**

- `CLAUDE.md` still says that `Domain.Tests.Unit` is yet to come; it has been there since milestone 2.

## Incidents

- Commits on this branch are unsigned: the owner's instruction of milestone 5 to skip signing until told otherwise still stands.
- A reviewer ran `dotnet build-server shutdown`, which stops build servers for the whole machine. They restart by themselves, and no build failed.
