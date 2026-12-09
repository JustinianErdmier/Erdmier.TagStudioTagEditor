# Milestone 3 — Graph File Implementation Plan

**Date:** 2026-12-09

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task.
> Steps use checkbox (`- [ ]`) syntax for tracking. Tick each box in this file as the step is completed.

**Goal:** Graphs can be opened from, and saved to, the prototype's JSON file safely, and every document and editing action is ready for the UI to call.

**Architecture:** Application declares `IGraphStore` and the types that cross it; Infrastructure implements it as `JsonGraphStore`, with a tolerant reader that repairs what it can.
The Documents and Editing slices are thin Mediator handlers over the store and `TagGraph`. There is no UI in this milestone.

**Tech Stack:** .NET 11, C# 15, Mediator, ErrorOr, System.Text.Json (source-generated for writing), System.IO.Abstractions, xUnit v3 + Shouldly + NSubstitute. No new packages.

**Spec:** [`Docs/Specs/1-tagstudio-tag-editor-master-design.md`](../../Specs/1-tagstudio-tag-editor-master-design.md): §4.4–§4.7, §5.6, §6.1–§6.3, §9.7, §11, §12.3. Read them
before each task. The SDD wins over this plan; a disagreement is a plan defect for the ledger. Task 5 amends the SDD where this plan departs from it.

## Global Constraints

- One type per file, named after the type; file-scoped namespaces mirroring folders; nothing at a project root but the `.csproj`; `Common/GlobalUsings.cs` per assembly.
- XML docs on every public member in `Source/` (a missing one fails the build); British English; `[ Attribute ]` spacing; no inside whitespace in `<c>…</c>`; no
  `[ UsedImplicitly ]`.
- No new package. Every message returns an `ErrorOr<T>`. Expected failures are `ErrorOr` values, never exceptions.
- File access goes through `IFileSystem`, and time through `TimeProvider`. Graph files are written to a temporary file in the same folder, then moved with
  `File.Move(overwrite: true)`.
- Application and Infrastructure return codes and parameters, never user-facing text (SDD §9.7). Error descriptions are for the log.
- Never log tag names, aliases or file contents. `GraphRepair.Subject` can be a tag's name, so never log it.
- Nothing here touches Presentation, beyond what its composition picks up by itself.
- Shell commands via PowerShell; no background commands; no filesystem-wide searches. Build only what changed, to avoid the Presentation file lock.
- Commit each task automatically on `feat/milestone-3-graph-file` as `type(emoji): subject` with the *why* in the body, ending with
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Stage only the task's files.

**Commands used below**

- *Infrastructure tests:* `dotnet test --project Tests/Infrastructure.Tests.Integration/Infrastructure.Tests.Integration.csproj`
- *Application tests:* `dotnet test --project Tests/Application.Tests.Unit/Application.Tests.Unit.csproj`
- *Architecture tests:* `dotnet test --project Tests/Tests.Architecture/Tests.Architecture.csproj`

## Review Focus

1. **A failed save** (the file is read-only, or locked by another program) leaves the old file intact and no temporary file behind. Task 2, `AFailedSaveKeepsTheOldFile`.
2. **A hand-edited file with fields of the wrong type** opens, with those fields at their defaults, instead of crashing. Task 1, `WronglyTypedFieldsDoNotRefuseTheFile`.
3. **IDs written as `1006.0` or `1e3`** are integers to the prototype, so they must not lose their tags; .NET's `TryGetInt32` rejects both. Task 1, `IntegersInAnyNotationAreRead`.
4. **A file saved by an editor that adds a byte-order mark** opens. Task 1, `AByteOrderMarkIsAccepted`.
5. **Text that cannot be decoded** (invalid UTF-8, or a lone `\ud800`) is refused as `GraphFile.NotJson`; .NET throws `InvalidOperationException` only when the string is read.
   Task 1, `UndecodableTextIsRefused`.

## Files

```text
Source/Application/
├── Common/Abstractions/  IGraphStore, IDemoGraphSource
├── Common/Graphs/        GraphLocation, GraphDocument, IPreservedData, OpenedGraph, GraphRepair, GraphRepairKind, GraphStoreDescription, GraphFileErrors
└── Features/
    ├── Documents/        OpenGraph/, SaveGraph/, LoadDemoGraph/, SaveRecoveryCopy/   (a message and a handler each)
    └── Editing/          CreateTag/, UpdateTag/, DeleteTag/                          (a message and a handler each)
Source/Infrastructure/
└── GraphFiles/           GraphFileReader, GraphFileWriter, GraphFileFormat, JsonGraphStore, EmbeddedDemoGraphSource,
                          GraphFileContent, GraphFileTag, GraphFileLink, GraphFileJsonContext
Tests/Infrastructure.Tests.Integration/
├── Common/               TemporaryFolder, FixedTimeProvider
├── GraphFiles/           GraphFileReaderTests, GraphFileRepairTests, JsonGraphStoreTests, EmbeddedDemoGraphSourceTests
└── Composition/          MediatorTests
Tests/Application.Tests.Unit/
├── Common/               RecordingLogger, FixedTimeProvider
└── Features/             Documents/… and Editing/…, mirroring Source
```

## Before Task 1 (controller)

- [x] Create `feat/milestone-3-graph-file` from `main`. If there is uncommitted work other than this plan and its `.slnx` entry, ask the owner first.
- [x] Commit this plan if it is not yet committed. Create `Docs/Ledgers/Epic-1-MVP/milestone-3-ledger.md` (rulings, plan defects, outstanding items, incidents), register it in
  the `.slnx` under `/Docs/Ledgers/Epic-1-MVP/`, and commit. Copy the rulings at the end of this plan into it.

---

### Task 1: The store's types and the file reader

**Files:**
- Create: everything under `Source/Application/Common/Graphs/`; `Source/Application/Common/Abstractions/IGraphStore.cs`
- Create: `Source/Infrastructure/GraphFiles/GraphFileReader.cs`, `GraphFileFormat.cs`
- Modify: `Common/GlobalUsings.cs` in Application, Infrastructure and Infrastructure.Tests.Integration
- Test: `Tests/Infrastructure.Tests.Integration/GraphFiles/GraphFileReaderTests.cs`, `GraphFileRepairTests.cs`

**Interfaces:**
- Consumes: Domain's `Tag`, `TagLink`, `TagGraph.From`, `LayoutKind`.
- Produces:

```csharp
// Application.Common.Graphs
public sealed record GraphLocation(string Path);
public interface IPreservedData;                                                   // empty: opaque to all but the store that made it
public sealed record GraphDocument(TagGraph Graph, LayoutKind? Layout, IPreservedData? Preserved = null); // a null Layout leaves the current one alone
public enum GraphRepairKind { TagWithoutId, TagWithoutName, LinkToMissingTag, SelfLink, DisambiguationCleared }
public sealed record GraphRepair(GraphRepairKind Kind, string? Subject = null);     // Subject: TagWithoutName → the ID; DisambiguationCleared → the tag's name
public sealed record OpenedGraph(GraphDocument Document, IReadOnlyList<GraphRepair> Repairs);
public sealed record GraphStoreDescription(string Kind, string FilePattern, string DefaultFileName);

public static class GraphFileErrors   // codes "GraphFile.{member name}"; parameters in Error.Metadata under the keys below
{
    public const string VersionKey = "version"; public const string IdKey = "id"; public const string ReasonKey = "reason";
    public static Error NotJson { get; }                     // Error.Validation, as are the next four
    public static Error WrongFormat { get; }
    public static Error NewerVersion(string version);
    public static Error NoTags { get; }
    public static Error DuplicateId(int id);
    public static Error ReadFailed(string reason);           // Error.Failure
    public static Error WriteFailed(string reason);          // Error.Failure
}

// Application.Common.Abstractions
public interface IGraphStore
{
    GraphStoreDescription Describe();
    Task<ErrorOr<OpenedGraph>> LoadAsync(GraphLocation location, CancellationToken cancellationToken);
    Task<ErrorOr<Success>> SaveAsync(GraphDocument document, GraphLocation location, CancellationToken cancellationToken);
}

// Infrastructure.GraphFiles
public static class GraphFileFormat { public const string Name = "tagstudio-tag-graph"; public const int Version = 1; }
public static class GraphFileReader { public static Task<ErrorOr<OpenedGraph>> ReadAsync(Stream stream, CancellationToken cancellationToken); } // I/O exceptions propagate
```

**Rules the tests pin**, beyond SDD §6.3. Where the SDD is silent, the prototype's `parseGraph` (`TagGraphApp.jsx`, line 615) decides:

- `JsonDocument.ParseAsync` on the stream (it skips a byte-order mark; parsing bytes does not). A `JsonException` or `InvalidOperationException` anywhere in reading is `NotJson`.
- Checks run in this order: JSON, format, version, tag list, then each tag in turn. A root that is not an object is `WrongFormat`.
- Any numeric version up to 1 is accepted. `NewerVersion` carries the number as written in the file, or `unknown` when it is missing or not a number.
- An integer is any JSON number with a whole value in `int`'s range, whatever its notation: use `TryGetDecimal`, not `TryGetInt32` alone. An ID outside that range is not valid.
- A tag's checks run in this order: ID, duplicate, name. A tag skipped for having no name does not claim its ID.
- Strings of the wrong type are empty, flags other than `true` are false, and lists of the wrong type are empty. A `disambiguationId` that is not an integer is null, silently.
- A link's checks run in this order: missing tag (or an end that is not an integer), self-link, duplicate. Disambiguation is checked last, against the links that were kept.
- Equal repairs are listed once, in the order first found.

- [x] **Step 1: Write the failing tests.** Each builds its JSON as text and reads it from a `MemoryStream`.
  - `GraphFileReaderTests`:
    - `ReadsEveryField`: SDD §6.2's example plus tag 1007 gives every field, the link 1006→1007, `LayoutKind.ForceDirected` and no repairs.
    - `OrderIsKept`: tags 5, 3, 9 and two links come back in file order.
    - `RefusalsHaveTheirCodes`: a theory: an empty file, `{`, and a trailing comma → `NotJson`; `[]`, `null`, `{}` and `"format": "other"` → `WrongFormat`; version `2`, `"1"`
      and missing → `NewerVersion`; tags missing and `{}` → `NoTags`; two tags with ID 7 → `DuplicateId`.
    - `RefusalsCarryTheirParameters`: version `2` → `"2"`; version `"1"` → `"unknown"`; duplicate 7 → `7`.
    - `OlderVersionsOpen`: `0` and `1.0`.
    - `AnUnknownLayoutIsNull`: `"Spiral"`, `3` and missing.
    - `UnknownPropertiesAreIgnored`: `positions` on the file and `entryCount` on a tag.
    - `AByteOrderMarkIsAccepted`.
    - `UndecodableTextIsRefused`: a name holding the byte `0xFF`, and a name of `"\ud800"` → `NotJson`.
    - `IntegersInAnyNotationAreRead`: IDs `1006.0` and `1e3` → 1006 and 1000, as a tag, a link end, an exclusion and a disambiguation.
    - `AFileWithNoTagsOpens`: `"tags": []` with no `edges`.
  - `GraphFileRepairTests`:
    - `TagsWithoutAValidIdAreSkipped`: no ID, `-1`, `1.5`, `"7"`, `2147483648`, and a tag that is `null` → one `TagWithoutId` in all.
    - `TagsWithoutANameAreSkipped`: `""`, `"  "`, `5` and missing → one `TagWithoutName` each, with the ID as subject.
    - `ANamelessTagDoesNotClaimItsId`: nameless 7 then named 7 opens; named 7 then nameless 7 → `DuplicateId`.
    - `LinksToMissingTagsAreSkipped`: an end that is missing, skipped, a string, or a link that is `null` → one `LinkToMissingTag`.
    - `SelfLinksAreSkipped`; a self-link on a missing tag is `LinkToMissingTag`.
    - `DuplicateLinksAreDroppedSilently`.
    - `DisambiguationThatIsNotAParentIsCleared`, with the name as subject; also when its link was skipped. `"x"` is cleared silently.
    - `BadExclusionsAndAliasesAreDroppedSilently`: exclusions `[3, "4", 1.5]` → `[3]`; aliases `["a", 5, " "]` → `["a"]`. Stale exclusions stay.
    - `WronglyTypedFieldsDoNotRefuseTheFile`: shorthand `5`, aliases `"a"`, `isCategory` `"yes"`, `isHidden` `1`, `exclusionIds` `{}`, and `edges` `7` → one tag, all defaults,
      no repairs.
    - `RepairsComeInOrderAndOnce`: one file with every kind, some twice.
- [x] **Step 2: Run the Infrastructure tests.** Expect a compile failure.
- [x] **Step 3: Implement.**
- [x] **Step 4: Run the Infrastructure tests, then the architecture tests.** Expect both to pass.
- [x] **Step 5: Commit.** `feat(✨): read and repair tag graph files`

### Task 2: The JSON store and the demo graph

**Files:**
- Create: `Source/Application/Common/Abstractions/IDemoGraphSource.cs`
- Create: `Source/Infrastructure/GraphFiles/JsonGraphStore.cs`, `GraphFileWriter.cs`, `GraphFileContent.cs`, `GraphFileTag.cs`, `GraphFileLink.cs`, `GraphFileJsonContext.cs`,
  `EmbeddedDemoGraphSource.cs`
- Create: `Tests/Infrastructure.Tests.Integration/Common/TemporaryFolder.cs` (disposable, under the system's temporary folder), `FixedTimeProvider.cs`
- Modify: `Source/Infrastructure/Infrastructure.csproj`: embed `..\..\Docs\UserInterfaceDesign\Prototype\demo-tag-graph.json` with `LogicalName` `demo-tag-graph.json`
- Modify: `Source/Infrastructure/Common/Extensions/ServiceCollectionExtensions.cs`: both as singletons
- Test: `Tests/Infrastructure.Tests.Integration/GraphFiles/JsonGraphStoreTests.cs`, `EmbeddedDemoGraphSourceTests.cs`, `Composition/InfrastructureCompositionTests.cs`

**Interfaces:**
- Consumes: Task 1's types and `GraphFileReader`.
- Produces:

```csharp
// Application.Common.Abstractions
public interface IDemoGraphSource { Task<ErrorOr<GraphDocument>> LoadAsync(CancellationToken cancellationToken); }

// Infrastructure.GraphFiles
public static class GraphFileWriter { public static byte[] Write(GraphDocument document, DateTimeOffset savedAt); }
public sealed class JsonGraphStore(IFileSystem fileSystem, TimeProvider timeProvider) : IGraphStore; // Describe(): ("json", "*.json", "tag-graph.json")
public sealed class EmbeddedDemoGraphSource : IDemoGraphSource;
```

- The file is UTF-8 without a byte-order mark, indented by two spaces, with `\n` line ends, in SDD §6.2's property order. `savedAt` is `yyyy-MM-ddTHH:mm:ss.fffZ` in UTC and the
  invariant culture. A null `Layout` is left out; a null `disambiguationId` is written as `null`.
- Use `JavaScriptEncoder.UnsafeRelaxedJsonEscaping`, so `é` and `'` stay readable as the prototype writes them.
- The temporary file is `{path}.{guid}.tmp`. Whatever goes wrong, cancellation included, it is deleted and the target is untouched.
- `IOException` and `UnauthorizedAccessException` become `ReadFailed` or `WriteFailed`, with the exception's message as the reason. `OperationCanceledException` propagates.

- [ ] **Step 1: Write the failing tests.**
  - `JsonGraphStoreTests`:
    - `WritesTheDocumentedFormat`: two tags, one link, savedAt 2026-12-09 13:20:02.5 at +02:00: the exact expected text, with `"savedAt": "2026-12-09T11:20:02.500Z"`.
    - `ARoundTripKeepsEveryField`: every `Tag` field set, with `é`, `"`, `😀` and a newline in an alias.
    - `TheDemoFileSurvivesARoundTrip`: load the demo, save, and compare `tags`, `edges` and `layout` with `JsonElement.DeepEquals`.
    - `OldPropertiesAreNotWrittenBack`: a file with `positions` and `entryCount`.
    - `ANullLayoutRoundTrips`.
    - `SavingReplacesTheFile`: longer old content is gone, and the folder holds only the target.
    - `AFailedSaveKeepsTheOldFile`: a theory: the target read-only, and the target held open with `FileShare.None` → `WriteFailed` with a reason, old content intact, no `.tmp`.
    - `SavingToAMissingFolderFails`: `WriteFailed`.
    - `ACancelledSaveKeepsTheOldFile`: an already cancelled token throws `OperationCanceledException`; old content intact, no `.tmp`.
    - `UnreadableFilesFail`: a missing file, a folder, and a file held open with `FileShare.None` → `ReadFailed`.
    - `DescribesItself`.
    - `SavingIgnoresTheCulture`: under `ar-SA` (restored afterwards) `savedAt` is unchanged.
  - `EmbeddedDemoGraphSourceTests`: `TheDemoHas28TagsAnd28Links` (with `LayoutKind.ForceDirected`).
  - `InfrastructureCompositionTests`: `IGraphStore` and `IDemoGraphSource` resolve.
- [ ] **Step 2: Run the Infrastructure tests.** Expect a compile failure.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run the Infrastructure tests, then the architecture tests.** Expect both to pass.
- [ ] **Step 5: Commit.** `feat(✨): save tag graphs safely and ship the demo graph`

### Task 3: The document slices

**Files:**
- Create: a message and a handler in each of `OpenGraph/`, `SaveGraph/`, `LoadDemoGraph/` and `SaveRecoveryCopy/` under `Source/Application/Features/Documents/`
- Create: `Tests/Application.Tests.Unit/Common/RecordingLogger.cs` (an `ILogger<T>` that keeps each entry's level and text), `FixedTimeProvider.cs`
- Modify: `Common/GlobalUsings.cs` in Application and Application.Tests.Unit
- Test: `Tests/Application.Tests.Unit/Features/Documents/`: `OpenGraphHandlerTests.cs`, `SaveGraphHandlerTests.cs`, `LoadDemoGraphHandlerTests.cs`,
  `SaveRecoveryCopyHandlerTests.cs`

**Interfaces:**
- Consumes: `IGraphStore`, `IDemoGraphSource`, `IAppDataPaths`, `IFileSystem`, `TimeProvider`, `ILogger<T>`.
- Produces:

```csharp
public sealed record OpenGraphCommand(GraphLocation Location) : ICommand<ErrorOr<OpenedGraph>>;
public sealed record SaveGraphCommand(GraphDocument Document, GraphLocation Location) : ICommand<ErrorOr<Success>>;
public sealed record LoadDemoGraphQuery : IQuery<ErrorOr<GraphDocument>>;
public sealed record SaveRecoveryCopyCommand(GraphDocument Document) : ICommand<ErrorOr<string>>;   // the path
```

| Handler          | Does                                                                                                     | Logs                                                                                                      |
|------------------|----------------------------------------------------------------------------------------------------------|-----------------------------------------------------------------------------------------------------------|
| OpenGraph        | `LoadAsync`                                                                                              | Information: tag and link counts. Warning: the number of repairs of each kind; or the code and any reason |
| SaveGraph        | `SaveAsync`                                                                                              | Information: tag and link counts. Warning: the code and any reason                                        |
| LoadDemoGraph    | `IDemoGraphSource.LoadAsync`                                                                             | Warning: the code                                                                                         |
| SaveRecoveryCopy | Creates `RecoveryDirectory`, saves `recovery-yyyyMMddTHHmmssZ.json` (UTC) in it through `IGraphStore`, and returns the path. Failing to create the folder is `WriteFailed`. | Information: counts. Warning: the code and any reason |

No validators: nothing here can be wrong in a way the store does not already report.

- [ ] **Step 1: Write the failing tests.** Substitute the store and the demo source; use `MockFileSystem` for the recovery folder.
  - Each handler: success passes the store's value through; an error passes through unchanged and is logged at Warning; the cancellation token is passed on.
  - `OpenGraphHandlerTests.RepairsAreLoggedWithoutNames`: repairs `DisambiguationCleared "Secret"` twice over and `SelfLink` → Warning entries with kinds and counts; no entry
    contains `Secret`.
  - `SaveRecoveryCopyHandlerTests.SavesToTheRecoveryFolder`: at 2026-12-09 13:20:02 +02:00 → `…\Recovery\recovery-20261209T112002Z.json`; the folder exists; the path is returned.
  - `SaveRecoveryCopyHandlerTests.AFolderThatCannotBeMadeFails`: a substituted `IFileSystem` throws `IOException` → `WriteFailed`, and the store is not called.
- [ ] **Step 2: Run the Application tests.** Expect a compile failure.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run the Application tests, then the architecture tests.** Expect both to pass.
- [ ] **Step 5: Commit.** `feat(✨): add the document slices`

### Task 4: The editing slices, and everything through Mediator

**Files:**
- Create: a message and a handler in each of `CreateTag/`, `UpdateTag/` and `DeleteTag/` under `Source/Application/Features/Editing/`
- Test: `Tests/Application.Tests.Unit/Features/Editing/`: `CreateTagHandlerTests.cs`, `UpdateTagHandlerTests.cs`, `DeleteTagHandlerTests.cs`
- Test: `Tests/Infrastructure.Tests.Integration/Composition/MediatorTests.cs`

**Interfaces:**
- Consumes: `TagGraph.Create`, `Update` and `Delete`; Tasks 1–3.
- Produces:

```csharp
public sealed record CreateTagCommand(TagGraph Graph, TagDraft Draft) : ICommand<ErrorOr<TagEdit>>;
public sealed record UpdateTagCommand(TagGraph Graph, int TagId, TagDraft Draft) : ICommand<ErrorOr<TagEdit>>;
public sealed record DeleteTagCommand(TagGraph Graph, int TagId) : ICommand<ErrorOr<TagEdit>>;
```

Each handler calls the matching `TagGraph` operation, logs any error's code at Warning (SDD §11.1) and returns the result. The rules stay in Domain: no validators.

- [ ] **Step 1: Write the failing tests.**
  - Each handler: one success, and one error returned unchanged and logged at Warning without the tag's name. Deleting tag 2 gives `Tag.BuiltIn` (R-5).
  - `MediatorTests`, with `AddInfrastructure` + `AddApplication` on a temporary root, sending real messages through `IMediator`:
    - `SaveThenOpenRestoresTheGraph` (AS-8): load the demo, delete tag 1027, create a tag, save, open: same tags and links, by field.
    - `ARefusedFileIsAnErrorValue` (AS-9): opening `{}` gives `GraphFile.WrongFormat`.
    - `ARecoveryCopyOpensLikeAnyGraph`: save a recovery copy of the demo, then open the path returned.
    - `LogsHoldNoTagNames`: after saving and opening a graph with a tag named `Zanzibar` and a repair that names it, then disposing the provider, no file in `Logs` contains it.
- [ ] **Step 2: Run the Application and Infrastructure tests.** Expect a compile failure.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run the Application, Infrastructure and architecture tests.** Expect all to pass.
- [ ] **Step 5: Commit.** `feat(✨): add the editing slices`

### Task 5: Bring the SDD up to date

**Files:**
- Modify: `Docs/Specs/1-tagstudio-tag-editor-master-design.md`

- [ ] **Step 1: Amend the SDD.**
  - Revision History: a row for this milestone.
  - §4.5: add `IDemoGraphSource` (`EmbeddedDemoGraphSource`).
  - §5.6: the demo graph is embedded in Infrastructure, straight from the prototype's file.
  - §6.1: `Layout` is nullable, and null leaves the current layout alone; `GraphStoreDescription` holds a kind, a file pattern and a default file name, and Presentation supplies
    the display name (§9.7); a repair is a `GraphRepair` that Presentation words.
  - §6.2: the temporary file's name; a null layout is left out.
  - §6.3: `int`-range IDs; what `{version}` shows when it is not a number; text that cannot be decoded is `NotJson`; only `true` counts as true.
  - §11.2: a repair is logged by kind and count only.
  - §14.2: C13, as below.

    | #   | Conflict                                                                                                  | Resolution                                                                               |
    |-----|-----------------------------------------------------------------------------------------------------------|------------------------------------------------------------------------------------------|
    | C13 | The prototype reads a flag like JavaScript: `"isCategory": "yes"` or `1` is true.                         | Only `true` is true. The prototype itself only ever writes `true` or `false`.            |
  - Appendix A: the rulings below that survive.
- [ ] **Step 2: Check the wrap.** No prose line over 180 characters, measured with PowerShell's `[string].Length`.
- [ ] **Step 3: Commit.** `docs(📝): align the SDD with the graph file`

---

## After Task 5 (controller)

- [ ] `dotnet clean Erdmier.TagStudioTagEditor.slnx; dotnet build Erdmier.TagStudioTagEditor.slnx`: no warnings or errors. Then `dotnet test --solution
  Erdmier.TagStudioTagEditor.slnx`: all pass.
- [ ] Run the app once: it still starts, with every service resolving (the composition validates on build). Close it.
- [ ] Final whole-branch review and its fix waves, as `CLAUDE.md` sets out; clean up the ledger.
- [ ] Push the branch and open a pull request.

## Rulings in This Plan

Taken without the owner; each costs little to reverse.

| Ruling                                                                                                                   | Cost if wrong                                             |
|--------------------------------------------------------------------------------------------------------------------------|-----------------------------------------------------------|
| `GraphDocument.Layout` can be null, because §6.2 says a missing layout leaves the current one alone.                     | One property's type.                                      |
| A file holding text that cannot be decoded is refused, not opened with replacement characters that a save would keep.    | One decoding step.                                        |
| A tag whose ID is above `int.MaxValue` is skipped, with the usual repair message.                                        | Wider IDs throughout the app. TagStudio never gets there. |
| Repairs and errors carry data, not wording: §9.7 puts all text in Presentation (milestone 6).                            | None.                                                     |
| The log may hold a file's path, inside an error's reason, but never its contents.                                        | Dropping one log parameter.                               |
| Saving an empty graph is allowed here; the UI disables Save (§6.2).                                                      | One validator.                                            |
