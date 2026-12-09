# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

**TagStudio Tag Editor** — a native Windows desktop app for building, exploring and editing a [TagStudio](https://github.com/TagStudioDev/TagStudio) tag hierarchy as an interactive
graph: tags are nodes, child-to-parent links are arrows, and the app places everything automatically. It turns a browser prototype made with Claude into a real application.
Windows-only; .NET 11, C# 15, Avalonia 12 + Fluent 2 theme.

The MVP (Epic 1) reads and writes a JSON graph file only. The first published version (Epic 2) will edit a TagStudio library's database, pinned to one TagStudio release. Design for
that (SDD §6.5), but **do not build it in the MVP**.

The solution is greenfield and being built milestone by milestone from the SDD. There is no legacy code in this repository.

- **Do not add any package** without asking the user.
- **Do not invent scope.** Anything the SDD does not list is out of scope; propose it as a future option at most.
- **Decisions marked "Recommended, awaiting confirmation"** (SDD §14.1) are not settled. Ask the user before building something that depends on one, and record the answer there.

## Authoritative Documents

Work is organised into **epics** (e.g. `Epic-1-MVP`, `Epic-2-Follow-Ups`) made of numbered **milestones**. A milestone has a plan, sometimes a design spec, and a ledger, all
sharing the same `milestone-<N>-<feature-name>` stem. Number milestones in creation order within the epic; a follow-up to milestone `<N>` that needs its own document is
`<N>.1`, `<N>.2`, … Milestone 1 (Foundation) was delivered with the SDD and has no plan or ledger; the SDD's §13 lists the rest of Epic 1.

- **SDD (authoritative spec):** [`Docs/Specs/1-tagstudio-tag-editor-master-design.md`](./Docs/Specs/1-tagstudio-tag-editor-master-design.md). Read the sections you touch before
  writing code: §4 (architecture), §11 (errors and logging) and §12 (testing) apply to every change. When the SDD and any other document disagree, the SDD wins. **Keep it
  current:** when a milestone changes behaviour, the architecture, the slice list, the view pairs, a file format, the settings, or the folder layout, amend the
  SDD in the same milestone — never let the code and the spec drift apart. Record new design decisions there.
- **Milestone specs:** under `Docs/Specs/<Epic>/`, named `milestone-<N>-<feature-name>-design.md`, matching the plan it designs, with **no date prefix**; the date lives
  inside the file as a `**Date:** YYYY-MM-DD` line. The master SDD is the one spec that sits directly under `Docs/Specs/` rather than in an epic folder. Not every milestone
  needs a spec.
- **Milestone plans:** under `Docs/Plans/<Epic>/`, named `milestone-<N>-<feature-name>.md` with **no date prefix**; the date lives inside the file as a
  `**Date:** YYYY-MM-DD` line under the title. Each plan is an executable task list. **Tick each task's checkbox (`- [ ]` → `- [x]`) in the plan file as it is completed**,
  as part of working the plan — not in a clean-up pass afterwards.
- **Plan ledgers:** under `Docs/Ledgers/<Epic>/`, named `milestone-<N>-ledger.md`, one per plan. Write the ledger *while* executing — it is the recovery map if context is
  lost — and clean it into a readable document when the plan finishes. It must record, at minimum: every **ruling** taken without the user and what it costs if wrong; **defects
  found in the plan itself**; **outstanding items** grouped by when they should be revisited; and any **incidents**.
- **Keep the solution view in sync:** [`Erdmier.TagStudioTagEditor.slnx`](./Erdmier.TagStudioTagEditor.slnx) lists every file under `Docs/` (in the top-level `/Docs/…` solution
  folders, which mirror the on-disk path — never under `/SolutionItems/`) and the root-level files under `/SolutionItems/`. **Whenever such a file is created, renamed,
  moved or deleted, update the `.slnx` to match** in the same commit, keeping milestone documents in milestone order. The user reads these documents through Rider's
  solution view, where an unregistered file is invisible; Rider's auto-sync is a convenience, not a guarantee.
- **Design reference:** the prototype in *Design* below. It is a reference only; the SDD is the contract.

## Design

[`Docs/UserInterfaceDesign/`](./Docs/UserInterfaceDesign/) holds three **read-only references**. Never edit them, and don't translate the JSX line by line:

- [`Prototype/TagGraphApp.jsx`](./Docs/UserInterfaceDesign/Prototype/TagGraphApp.jsx) — the prototype, also live at https://claude.ai/artifact/7LaP3iyYqJX9LFYnP4mJj2. It settles
  layout, copy and behaviour where the SDD and the design spec are silent.
- [`tag-graph-design-spec.md`](./Docs/UserInterfaceDesign/tag-graph-design-spec.md) — the design spec the SDD was written from.
- [`Prototype/demo-tag-graph.json`](./Docs/UserInterfaceDesign/Prototype/demo-tag-graph.json) — a sample graph file: 28 tags and 28 links.

SDD §14.2 lists where the spec and the prototype conflict, and which wins. Add to it when you find another.

## Executing a Plan

Drive every plan with `superpowers:subagent-driven-development`. **Default to it without asking about the approach**; ask only for a "go" / "stop" to start.

- **Start on a feature branch.** When a plan starts and it doesn't already have a feature branch, create one named `feat/<milestone plan name>` — the plan's file stem, e.g.
  `feat/milestone-2-domain-model` for `milestone-2-domain-model.md`. If the current branch has uncommitted work, stop and ask the user whether to carry it over onto the
  new branch, or to commit and push it first.
- **Models:** dispatch implementers (including fix-round re-dispatches) on the latest version of **Sonnet** and every advisory or review seat — task reviewers, scoped
  re-reviews, the final whole-branch review, any advisor or escalation — on the latest version of **Opus**. Always name the model explicitly on dispatch; an omitted model
  silently inherits the session's.
- **Commit each task automatically** as it completes. Do not ask for per-task approval, and do not wait for a review of the work before committing — the task review happens
  against the committed diff. Say so in every implementer dispatch, or implementers following *Git Commits* below will leave their work uncommitted.
- **Run semi-silently.** Do not narrate each task. Surface only: a real problem, a decision that needs the user's judgement, and anything the user must act on themselves. **Report
  once, at the end**, with what was built, the commits, the build and test position, and the rulings taken on their behalf.
- **Test the running app like a user.** Implementer and reviewer subagents may launch the app (`dotnet run --project Source/Presentation/Presentation.csproj`, or the `run`
  skill) and drive it as a user would — clicking through states, tabs and dialogues with computer use (desktop control, the `mcp__computer-use__*` tools) and taking
  screenshots — without asking first. Open only the demo graph or graph files made for the test — never the user's own graphs or TagStudio libraries.
  Close the app when done: a running app holds the Presentation build output (see *Build File-Lock Errors*) and counts as background work left running.
- **Fix review follow-ups before the PR.** After the final whole-branch review, run further reviewed fix waves for defects, polish, stale docs, mock-up mismatches and spec
  text that contradicts the implementation, rather than shipping them as a "known gaps" list. Stop once a wave's re-review has no Critical or Important findings. Only
  genuinely new features stay as follow-ups — they need their own milestone.
- **Finish with push + PR.** When the run is done on a feature branch, push the branch and open a pull request without asking — don't present the branch-completion menu.
- **Stop and ask** for anything else irreversible or outward-facing (a merge, a push to `main` or another shared branch, a publish), a security-sensitive action, or a plan
  defect with no sane path forward. Everything else is a ruling: decide it, record it in the ledger, keep going.
- **Never let a subagent leave background work running.** Prohibit background commands and filesystem-wide searches (`Get-ChildItem C:\ -Recurse`, `find /`) in every
  dispatch; a task notification saying an agent "stopped with background work of its own still running" is a signal to investigate, not boilerplate.

## Common Commands

> **Always run shell commands via PowerShell — never Bash.**

- **Build:** prefer the Rider MCP build tool (`mcp__rider__build_solution_start`) when it is connected. Fallback: `dotnet build Erdmier.TagStudioTagEditor.slnx`.
- **Build a single project** (narrow build to sidestep file locks — see *Build File-Lock Errors*): `dotnet build Source/<Project>/<Project>.csproj`.
- **Validate task completion:** clean, then build. `dotnet clean Erdmier.TagStudioTagEditor.slnx; dotnet build Erdmier.TagStudioTagEditor.slnx`. The build must finish with no
  errors
  and no new warnings.
- **Run all tests:** `dotnet test --solution Erdmier.TagStudioTagEditor.slnx` (Microsoft.Testing.Platform mode — note the `--solution` flag; a bare path is rejected). **Run one
  test project:** `dotnet test --project Tests/<Project>/<Project>.csproj`.
- **Run the app:** `dotnet run --project Source/Presentation/Presentation.csproj`.
- **Add a NuGet package:** add the `<PackageVersion>` to `Directory.Packages.props` (central package management) and a version-less `<PackageReference>` to the consuming
  `.csproj`. Never put a `Version` attribute on a `PackageReference`.

## Build File-Lock Errors

Builds may fail with a **file lock error** (an output assembly or DLL that cannot be written because it is "in use"). Almost 10 times out of 10 this is **not** because the
user has the app running — it is an artefact of the **Avalonia Preview plugin in Rider** holding a handle on the built output. Do the following, in order:

1. **Check for your own process first.** If you launched the app earlier in the task, make sure you closed it. Do not kill processes you did not start.
2. **Build only what is relevant.** If a change touched a single project, build just that project and run only its corresponding test project — e.g. a Domain-only change
   needs only the Domain project built and its unit tests run. A narrow build usually sidesteps the locked Presentation output entirely.
3. **Only escalate to a full build when genuinely needed.** If a true build of the whole solution (or the Presentation project specifically) really is required, first confirm
   the lock is a genuine problem and not just the preview-plugin artefact.
4. **When unsure, stop and ask the user.** If you cannot safely determine whether the lock can be ignored, ask — the user can resolve or clarify it quickly.

**Never** get sidetracked troubleshooting the lock, running excessive diagnostic commands, or looping on retries. This is a known, benign artefact; a single question to the
user is always cheaper than an investigation.

## Git Commits

Use the **conventional commit** format with a **gitmoji** in the type scope: `type(emoji): subject`.

Type→gitmoji map: `feat`→✨, `fix`→🐛, `refactor`→♻️, `style`→🎨, `docs`→📝, `chore`→🔧, `perf`→⚡, `test`→✅, `build`→📦, `ci`→👷.

Commit per logical task, not per file. The commit message carries the *why*, not a restatement of the diff: what was wrong or missing, and what the change buys.

**During a plan run, commit each task automatically** (see *Executing a Plan*). **Outside a plan run, after each completed task, automatically ask the user whether to
commit** (via `AskUserQuestion` or an inline yes/no): propose the conventional-commit message you would use, list the files that would be staged, and wait for explicit
approval before running `git commit`. Either way, stage only the files the task touched; never `git add -A` over a tree you have not inspected.

Never skip hooks (`--no-verify`) or bypass signing (`--no-gpg-sign`). If signing times out, retry — do not work around it.

**Merging a pull request** (only once the user says to merge) uses a **merge commit**, never a squash by default:
`gh pr merge <N> --repo JustinianErdmier/Erdmier.TagStudioTagEditor --merge --subject "feat(🔀): merge pull request #<N>"`. A merge commit keeps the branch's commits — the ones the
milestone ledger cites — reachable from `main`, and keeps pure-rename commits separate so Git's rename detection and `git log --follow` stay reliable. Then check out `main`,
bring it up to date, and delete the feature branch locally and on the remote. **Squash is reserved for special cases when needed** (for example, a branch whose commit
subjects need tidying) and only when the user asks for it.

## Architecture (Summary)

Clean Architecture + Vertical Slice Architecture + CQRS via source-generated `Mediator` (martinothamar). Handlers return `ErrorOr<T>`; expected failures are values, not exceptions.
FluentValidation validators run as a Mediator pipeline behaviour. Immutable domain types; `Ardalis.SmartEnum` for richer enumerations. No database in the MVP: graphs are JSON files
behind `IGraphStore`. Serilog file sinks under `%LOCALAPPDATA%\TagStudioTagEditor\Logs\`.

```text
Source/
├── Domain/            # Erdmier.TagStudioTagEditor.Domain — tags, links, categories, search, lens, layouts
├── Application/       # Erdmier.TagStudioTagEditor.Application — Features/<Area>/<UseCase>/ slices, abstractions, pipeline behaviours, DI
├── Infrastructure/    # Erdmier.TagStudioTagEditor.Infrastructure — JSON graph store, storage locations, Serilog, DI
└── Presentation/      # Erdmier.TagStudioTagEditor.Presentation — Core/ (Program, App), views, view models, Composition/ (DI root)
Tests/
├── Application.Tests.Unit/  ├── Infrastructure.Tests.Integration/  ├── Presentation.Tests.Unit/  └── Tests.Architecture/
```

`Domain.Tests.Unit` joins with the first domain type (milestone 2): an empty xUnit v3 project fails the test run.

Dependency direction: `Presentation → Application → Domain`; `Infrastructure → Application/Domain`; `Presentation` references `Infrastructure` only from the
`Erdmier.TagStudioTagEditor.Presentation.Composition` namespace (`PresentationCompositionRoot`). An architecture test in `Tests.Architecture` enforces this.

Presentation: Avalonia 12 + Fluent 2, dark only + `CommunityToolkit.Mvvm`. Views are decomposed into small `UserControl` + `ViewModel` pairs the way Blazor / React / Angular use
components: per screen region. `MainWindow.axaml` (under `Views/Shell/`) is chrome only and capped at ≤ 100 lines by an architecture test. The graph itself is one custom-drawn
control.

**Threading (SDD §4.8):** layouts and file access run off the UI thread, every request carries a `CancellationToken`, and a newer layout cancels an older one.

## Conventions (Strict; Architecture Tests Enforce Many of These)

- **One type per file. No exceptions.** Class, record, struct, interface, enum, delegate each in its own file, named after the type, in a folder mirroring the namespace.
- **No file at any project root but the `.csproj`.** Every other file lives under a sub-folder mirroring its namespace (e.g. DI registration under
  `Common/Extensions/`). In Presentation, Avalonia's `Program.cs` and `app.manifest` live under `Core/`, and `App.axaml` with its code-behind under `Core/Views/`.
- **`Common/GlobalUsings.cs`** per assembly consolidates `using` directives. Keep a local `using` only when truly necessary (namespace conflict, alias, or a namespace that
  must not be visible assembly-wide — e.g. Infrastructure inside `Presentation.Composition`).
- **File-scoped namespaces** everywhere.
- **British English everywhere** — code comments, XML doc text, identifier wording where there's a choice (`Minimise`, `Initialise`, `Behaviour`, `Colour`), commit messages,
  Markdown docs. Don't switch a US spelling already established by an external API surface (`System.IO`, `Color`, etc.).
- **XML doc comments on every public member and type** (`///`-prefixed `<summary>`, `<param>`, `<returns>`, `<remarks>`, `<exception>` as appropriate).
  `GenerateDocumentationFile` + `TreatWarningsAsErrors` are on, so a missing doc fails the build. Plain `//` comments are for inline implementation notes.
- **`<c>…</c>` tags carry no inside whitespace.** Write `<c>config.json</c>`, never `<c> config.json </c>`. Same applies to `<code>…</code>`.
- **Spaced bracket style:** `[ STAThread ]`. Match the established style.
- **Vertical spacing:** separate consecutive statements of different kinds with a blank line (e.g. an object instantiation followed by a method call, or a local declaration
  followed by a member/static invocation). Keep like statements grouped, with blank lines between groups.
- **UTC for every timestamp.** Properties, JSON fields and columns carry the `Utc` suffix. Localisation only at the UI boundary.
- **File system access** goes through `System.IO.Abstractions.IFileSystem`, graph storage through `IGraphStore`, and time through `TimeProvider` (SDD §4.5). Keep it that way for
  testability.
- **File writes that touch user data** (graph and recovery files) use the temp-file + `File.Move(overwrite: true)` pattern. Don't write in place.
- **TagStudio parity.** The rules in SDD §5 mirror TagStudio's own code. Never simplify or "improve" one, loops and stale exclusions included.
- **The graph is immutable.** Only `TagGraph`'s operations change a graph, and each returns a new one.
- **Layouts are deterministic and UI-free** (SDD §8.1): stable sorts only (`OrderBy`, never `List<T>.Sort`), no dependence on `Dictionary` or `HashSet` order, no parallel
  floating-point sums, and no O(N²) pass where SDD §8.8 names a grid.
- **Strings:** user-facing text lives in resource files, in the SDD's exact wording (SDD §9.7). Never log tag names, aliases or file contents.
- **Source-generated MVVM:** `[ObservableProperty]` on `partial` properties, `[RelayCommand]` on private async methods. Don't hand-roll INPC.
- **Compiled bindings:** every XAML file declares `x:DataType`.
- **Designer constructors:** view models expose a parameterless constructor for the XAML designer only, delegating to the real `[ ActivatorUtilitiesConstructor ]` one.
  Where the real constructor takes dependencies, pass **null-object implementations declared as `internal sealed` types under `Common/`, one per file** (e.g.
  `DesignMediator`). They cannot be `file`-scoped: the one-type-per-file rule counts every top-level type regardless of accessibility, and a `file`-scoped type in its own file
  is invisible to the view model that needs it. Passing `null!` is acceptable when the designer path never touches the dependency. A view model whose only constructor is
  already parameterless needs no second one.
- **View composition pair rule:** every public `*ViewModel` class in Presentation has a sibling `*View.axaml` file under the parallel `Views/…` folder, and vice versa.
  `MainWindow` is the documented exception (chrome only), and the Avalonia `App` under `Core/Views/` is not a view. Rows and chips are plain models under
  `Models/`, not view models.
- **Test project naming:** `<Layer>.Tests.<Category>` under `Tests/` (Unit, Integration, Architecture) with assembly name `Erdmier.TagStudioTagEditor.<Layer>.Tests.<Category>`.
  Solution-spanning architecture tests use `Tests.Architecture`. xUnit v3 + Shouldly + NSubstitute; test projects are `Exe` (xUnit v3 requirement) and get `Shouldly`,
  `NSubstitute` and `Xunit` as implicit usings from `Tests/Directory.Build.props`.
- **Headless UI tests** run through `HeadlessSession` in `Presentation.Tests.Unit`. Never add `Avalonia.Headless.XUnit` (incompatible with xUnit v3 4.x) and never dispose the
  session (it deadlocks).

## Writing Rules for Claude

- **Markdown hard-wrap at 180 characters.** When writing *or* editing any Markdown file, manually wrap prose at a maximum of 180 characters per line. The user's IDE
  hard-wraps at 180 but does not auto-repair the stray paragraph breaks that unwrapped edits leave behind, so emitting pre-wrapped Markdown saves a manual clean-up every time.
  Wrap prose and bullet text; leave fenced code blocks, tables, headings, and bare URLs intact on their own lines (never break a URL). To *verify* the wrap, measure line
  length with PowerShell (`[string].Length`) — not `awk length` or `wc -c`, which count bytes, so `—`, `×`, `…` (multi-byte UTF-8) inflate the count and raise false
  over-limit hits.
- **Don't add `[ UsedImplicitly ]` proactively.** JetBrains.Annotations is referenced, but the user adds the attribute themselves when ReSharper/Rider actually complains.
  Don't speculatively mark designer-only types, DI-resolved types, or anything else that "looks dead but isn't" — and when a plan or spec shows `[UsedImplicitly]`, omit just
  that attribute and copy the rest of the type verbatim. If an analyser warning explicitly demands it on a specific member, propose it inline and let the user decide.
