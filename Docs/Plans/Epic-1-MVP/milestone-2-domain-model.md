# Milestone 2 — Domain Model Implementation Plan

**Date:** 2026-12-09

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task.
> Steps use checkbox (`- [ ]`) syntax for tracking. Tick each box in this file as the step is completed.

**Goal:** A tested, immutable domain model: tags, links, the graph and its edits, inheritance, categories, search and the category lens, all matching TagStudio's rules.

**Architecture:** Everything is pure code in Domain. `TagGraph` is the only type that changes a graph, and each edit returns a new one. Inheritance, categories, search and the
lens are static functions over a graph; each tag's categories are computed once per graph and cached on it.

**Tech Stack:** .NET 11, C# 15, ErrorOr, Ardalis.SmartEnum, xUnit v3 + Shouldly. Python 3 (already installed) generates the parity fixtures. No new packages.

**Spec:** [`Docs/Specs/1-tagstudio-tag-editor-master-design.md`](../../Specs/1-tagstudio-tag-editor-master-design.md): §4.4, §5, §7.7, §11.1, §12.1–§12.3. Read them before each
task. The SDD wins over this plan; a disagreement is a plan defect for the ledger. Task 5 amends the SDD where this plan's research found it wrong.

## Global Constraints

- One type per file, named after the type; file-scoped namespaces mirroring folders; nothing at a project root but the `.csproj`; `Common/GlobalUsings.cs` per assembly.
- XML docs on every public member in `Source/` (a missing one fails the build); British English; `[ Attribute ]` spacing; no inside whitespace in `<c>…</c>`; no
  `[ UsedImplicitly ]`.
- Domain references nothing but ErrorOr, Ardalis.SmartEnum and JetBrains.Annotations. No new package.
- TagStudio parity: never simplify or "improve" a rule in SDD §5, loops and stale exclusions included.
- The graph is immutable, and nothing depends on the enumeration order of a `Dictionary` or `HashSet`.
- Expected failures are `ErrorOr` values. `ArgumentException` is for callers that break `TagGraph.From`'s contract.
- No recursion over the graph.
- Shell commands via PowerShell; no background commands; no filesystem-wide searches. Build only what changed, to avoid the Presentation file lock.
- Commit each task automatically on `feat/milestone-2-domain-model` as `type(emoji): subject` with the *why* in the body, ending with
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Stage only the task's files.
- A new project, or a new file under `Docs/`, is added to `Erdmier.TagStudioTagEditor.slnx` in the same commit.

**Commands used below**

- *Domain tests:* `dotnet test --project Tests/Domain.Tests.Unit/Domain.Tests.Unit.csproj`
- *Architecture tests:* `dotnet test --project Tests/Tests.Architecture/Tests.Architecture.csproj`

## Review Focus

1. **A tag whose ID is `int.MaxValue`** (a hand-edited file). Adding a tag still works instead of overflowing to a negative ID. Task 2, `CreateFindsAFreeIdWhenTheHighestIsTaken`.
2. **Tag ID 0** (Archived) is a real tag, not "none": it can be a parent, a disambiguating parent and a search match. Task 1, `TagZeroCanDisambiguate`.
3. **A draft that names a parent no longer in the graph** fails with `Tag.NotFound` instead of making a dangling link. Task 2, `AMissingParentIsRefused`.
4. **A caller that changes a list after passing it in** does not change the graph. Task 1, `TheGraphCopiesItsInputs`.
5. **Search text with special characters, or on a Turkish PC:** `(` is matched literally, and `i` still finds `I`. Task 4, `QueryIsLiteral` and `SearchIgnoresTheCulture`.

## Files

```text
Source/Domain/
├── Tags/        Tag, TagLink, TagDraft, TagEdit, TagErrors, TagGraph, TagHierarchy
├── Categories/  TagCategories, TagCategoriser, CategoryLens
├── Search/      TagSearch, TagSearchResult
└── Layout/      LayoutKind
Tests/Domain.Tests.Unit/
├── Common/      GlobalUsings, Graphs (builder), DemoGraph
├── Tags/        TagGraphTests, TagGraphCreateTests, TagGraphUpdateTests, TagGraphDeleteTests, TagHierarchyTests
├── Categories/  TagCategoriserTests, CategoryLensTests, CategoryParityTests
├── Search/      TagSearchTests
├── Layout/      LayoutKindTests
└── Fixtures/    generate_category_parity.py, category-parity.json
```

## Before Task 1 (controller)

- [x] Create `feat/milestone-2-domain-model` from `main`. If there is uncommitted work other than this plan and its `.slnx` entry, ask the owner first.
- [x] Commit this plan if it is not yet committed. Create `Docs/Ledgers/Epic-1-MVP/milestone-2-ledger.md` (rulings, plan defects, outstanding items, incidents), register it in
  the `.slnx` under `/Docs/Ledgers/Epic-1-MVP/`, and commit. Copy the rulings at the end of this plan into it.

---

### Task 1: Tags, links and the graph

**Files:**
- Create: `Source/Domain/Tags/Tag.cs`, `TagLink.cs`, `TagGraph.cs`; `Source/Domain/Layout/LayoutKind.cs`
- Create: `Tests/Domain.Tests.Unit/Domain.Tests.Unit.csproj` (the shape of `Application.Tests.Unit.csproj`, without the TestingHelpers package, referencing Domain),
  `Common/GlobalUsings.cs`, `Common/Graphs.cs`
- Modify: `Source/Domain/Common/GlobalUsings.cs` (each Domain namespace, as it appears), `Erdmier.TagStudioTagEditor.slnx` (the project, under `/Tests/`)
- Test: `Tests/Domain.Tests.Unit/Tags/TagGraphTests.cs`, `Layout/LayoutKindTests.cs`

**Interfaces — produces:**

```csharp
// Domain.Tags
public sealed record Tag
{
    public const int HighestBuiltInId = 998;
    public required int Id { get; init; }
    public required string Name { get; init; }
    public string Shorthand { get; init; } = "";
    public IReadOnlyList<string> Aliases { get; init; } = [];
    public bool IsCategory { get; init; }
    public bool IsHidden { get; init; }
    public int? DisambiguationId { get; init; }
    public IReadOnlyList<int> ExclusionIds { get; init; } = [];
    public bool IsBuiltIn { get; }            // Id <= HighestBuiltInId
    internal Tag Normalised();                // trims Name, Shorthand and Aliases; drops empty aliases and duplicate exclusions; copies both lists
}

public readonly record struct TagLink(int ChildId, int ParentId);

public sealed class TagGraph
{
    public static TagGraph Empty { get; }
    public static TagGraph From(IEnumerable<Tag> tags, IEnumerable<TagLink> links);
    public IReadOnlyList<Tag> Tags { get; }                  // insertion order
    public IReadOnlyList<TagLink> Links { get; }             // insertion order, no duplicates
    public IReadOnlyDictionary<int, Tag> ById { get; }
    public ILookup<int, int> ParentsOf { get; }              // child ID → parent IDs; empty for an unknown ID
    public ILookup<int, int> ChildrenOf { get; }             // parent ID → child IDs
    public string DisplayName(Tag tag);
}

// Domain.Layout: SmartEnum<LayoutKind>: ForceDirected ("Force-Directed", 0), Hierarchical ("Hierarchical", 1), Circular ("Circular", 2)
```

`From` normalises every tag, drops duplicate links silently, and throws `ArgumentException` for: a duplicate or negative ID, a blank name, a link to a missing tag, a tag linked to
itself, or a `DisambiguationId` that is not one of the tag's parents. Exclusions are *not* checked: stale ones are legal (R-7). `Tag` is a record, but its lists compare by
reference, so tests compare fields, never whole tags.

The test builder, used by every later task:

```csharp
// Domain.Tests.Unit.Common
public static class Graphs
{
    public static Tag Tag(int id, string? name = null, bool category = false, int? disambiguation = null, params int[] excludes); // name defaults to "T{id}"
    public static TagGraph Of(Tag[] tags, params (int Child, int Parent)[] links);
}
```

- [ ] **Step 1: Create the test project and `Graphs`, and write the failing tests.**
  - `TagsAndLinksKeepInsertionOrder`: tags 5, 3, 9 and links 9→3, 5→3 come back in that order.
  - `DuplicateLinksAreDropped`: 5→3 twice gives one link.
  - `IndexesFollowTheLinks`: links 5→3, 5→9: `ParentsOf[5]` is `[3, 9]`, `ChildrenOf[3]` is `[5]`, and `ParentsOf[404]` is empty.
  - `LoopsAreAllowed`: 1→2 and 2→1 builds (R-2).
  - `InvalidGraphsThrow`: a theory with one case for each `ArgumentException` cause above.
  - `StaleExclusionsAreKept`: a tag excluding the missing ID 404 builds and keeps it.
  - `TextIsTrimmedAndEmptyAliasesDropped`: `" A "`, shorthand `" b "`, aliases `[" x ", "  "]` → `"A"`, `"b"`, `["x"]`.
  - `TheGraphCopiesItsInputs`: clearing the caller's tag, link and alias lists after `From` leaves the graph unchanged.
  - `BuiltInIdsEndAt998`: 0 and 998 are built-in; 999 and 1000 are not.
  - `DisplayNameIsTheNameWithoutADisambiguatingParent`: `"T1"`.
  - `DisplayNamePrefersTheParentsShorthand`: Freddy, parent "Five Nights at Freddy's" / "FNAF" → `"Freddy (FNAF)"`; with no shorthand → `"Freddy (Five Nights at Freddy's)"`.
  - `TagZeroCanDisambiguate`: child of tag 0 "Archived", disambiguated by it → `"T1 (Archived)"`.
  - `EmptyHasNoTags`.
  - `NamesMatchTheFileFormat` (`LayoutKindTests`): `LayoutKind.FromName("Force-Directed")` is `ForceDirected`, and likewise for the other two.
- [ ] **Step 2: Run the Domain tests.** Expect a compile failure.
- [ ] **Step 3: Implement the four types.**
- [ ] **Step 4: Run the Domain tests, then the architecture tests.** Expect both to pass.
- [ ] **Step 5: Commit.** `feat(✨): add tags, links and the immutable tag graph`

### Task 2: Creating, updating and deleting tags

**Files:**
- Create: `Source/Domain/Tags/TagDraft.cs`, `TagEdit.cs`, `TagErrors.cs`
- Modify: `Source/Domain/Tags/TagGraph.cs`
- Test: `Tests/Domain.Tests.Unit/Tags/TagGraphCreateTests.cs`, `TagGraphUpdateTests.cs`, `TagGraphDeleteTests.cs`

**Interfaces:**
- Consumes: Task 1's types.
- Produces:

```csharp
public sealed record TagDraft   // Tag's properties and defaults, less Id (Name required), plus:
{
    public IReadOnlyList<int> ParentIds { get; init; } = [];
    public bool ExcludesItself { get; init; }
}

public sealed record TagEdit(TagGraph Graph, int TagId);

public static class TagErrors   // descriptions are for the log: never include a tag's name
{
    public static Error BuiltIn(int tagId);      // Error.Forbidden,  "Tag.BuiltIn"
    public static Error NotFound(int tagId);     // Error.NotFound,   "Tag.NotFound"
    public static Error NameRequired { get; }    // Error.Validation, "Tag.NameRequired"
}

// TagGraph
public ErrorOr<TagEdit> Create(TagDraft draft);
public ErrorOr<TagEdit> Update(int tagId, TagDraft draft);
public ErrorOr<TagEdit> Delete(int tagId);
```

**Rules the tests pin**, beyond SDD §5.2–§5.3:

- The new ID is `max(999, highest ID) + 1`. When the highest is `int.MaxValue`, it is the lowest unused ID from 1000 up.
- `ExcludesItself` adds the tag's own ID to `ExclusionIds`. When false, `ExclusionIds` is taken as given.
- `Update` keeps the tag's place in `Tags`, removes its parent links and appends the new ones at the end of `Links`, as the prototype does.
- Checks run in this order: unknown tag (`Update`, `Delete`), blank name, missing parent. `Delete` checks built-in IDs before unknown ones.

- [ ] **Step 1: Write the failing tests.**
  - Create:
    - `FirstUserTagIs1000`: on an empty graph, and on one holding only tag 2.
    - `NextIdFollowsTheHighest`: highest 1028 → 1029.
    - `CreateFindsAFreeIdWhenTheHighestIsTaken`: tags 1000 and `int.MaxValue` → 1001.
    - `CreateAppendsTheTagAndItsLinks`: parents `[3, 5]` add links new→3 and new→5 after the existing ones, and the original graph is unchanged.
    - `SelfAndDuplicateParentsAreDropped`: on an empty graph plus tag 3, parents `[1000, 3, 3]` → one link, 1000→3 (R-1).
    - `DisambiguationThatIsNotAParentIsCleared`.
    - `ExcludesItselfBecomesTheNewId`: `ExclusionIds [3]` and `ExcludesItself` → `[3, 1000]`.
    - `ABlankNameIsRefused`: `""` and `"  "` → `Tag.NameRequired`.
    - `AMissingParentIsRefused`: parent 404 → `Tag.NotFound`.
  - Update:
    - `UpdateReplacesFieldsInPlace`: every field of the middle of three tags changes; its index does not, and the other two are the same instances.
    - `UpdateReplacesOnlyItsParentLinks`: links 1→2, 1→3, 4→1, with new parents `[5]` → links 4→1, 1→5.
    - `RemovingTheDisambiguatingParentClearsIt` (R-4).
    - `ChoosingAnotherDisambiguatingParentReplacesTheFirst` (R-4).
    - `RemovingAParentKeepsExclusions` (R-7): the category parent is removed and its ID stays in `ExclusionIds`.
    - `BuiltInTagsCanBeEdited` (R-5).
    - `UpdatingAnUnknownTagIsRefused`: `Tag.NotFound`; a blank name → `Tag.NameRequired`.
  - Delete:
    - `DeletingCleansUpEveryReference` (R-6): tag 2 is a parent of 1, a child of 3, 1's disambiguation, and in the exclusions of 1 and 4. Afterwards nothing mentions 2, 1's other
      exclusions stay, and an unrelated tag is the same instance.
    - `BuiltInTagsCannotBeDeleted` (R-5): 0 and 998 → `Tag.BuiltIn`, whether or not the tag exists; 999 can be deleted.
    - `DeletingAnUnknownTagIsRefused`: `Tag.NotFound`.
- [ ] **Step 2: Run the Domain tests.** Expect a compile failure.
- [ ] **Step 3: Implement the operations.** Each builds its result through `From`, so every edit is re-checked.
- [ ] **Step 4: Run the Domain tests, then the architecture tests.** Expect both to pass.
- [ ] **Step 5: Commit.** `feat(✨): add creating, updating and deleting tags`

### Task 3: Inheritance and categories

**Files:**
- Create: `Source/Domain/Tags/TagHierarchy.cs`; `Source/Domain/Categories/TagCategories.cs`, `TagCategoriser.cs`
- Modify: `Source/Domain/Tags/TagGraph.cs`
- Test: `Tests/Domain.Tests.Unit/Tags/TagHierarchyTests.cs`, `Categories/TagCategoriserTests.cs`

**Interfaces:**
- Consumes: Task 1's types.
- Produces:

```csharp
// Domain.Tags
public static class TagHierarchy
{
    public static IReadOnlySet<int> WithDescendants(TagGraph graph, IEnumerable<int> tagIds);
    public static IReadOnlySet<int> WithAncestors(TagGraph graph, IEnumerable<int> tagIds);
}

// Domain.Categories
public sealed record TagCategories(IReadOnlySet<int> Shown, IReadOnlySet<int> OptedOut, bool Uncategorised);

public static class TagCategoriser
{
    public static TagCategories GetTagCategories(Tag tag, IReadOnlyDictionary<int, Tag> byId, ILookup<int, int> parentsOf);
}

// TagGraph
public TagCategories CategoriesOf(int tagId);   // cached; KeyNotFoundException for an unknown ID
```

`GetTagCategories` is SDD §5.4's code, reformatted to the house style and otherwise unchanged: keep the 1,024 cut-off and do not add a visited set. `CategoriesOf` fills a
`Lazy<IReadOnlyDictionary<int, TagCategories>>` for every tag on first use; `Lazy`'s default mode makes that safe when a background layout and the UI read it together.

- [ ] **Step 1: Write the failing tests.**
  - Hierarchy, on links 2→1, 3→2, 4→2 and an unrelated 5:
    - `DescendantsIncludeTheGivenTagsAndEverythingBelow`: `[2]` → `{2, 3, 4}`.
    - `AncestorsIncludeTheGivenTagsAndEverythingAbove`: `[3]` → `{1, 2, 3}`.
    - `NoTagsGivesNoTags`: `[]` → empty, both ways.
    - `LoopsTerminate` (R-2): 1→2→3→1 → `{1, 2, 3}` both ways, from any tag.
    - `ADeepChainDoesNotOverflow`: 5,000 tags in a chain, both ways.
  - Categories:
    - `ShowsUnderEveryCategoryAmongItsAncestors`: tag → category → plain tag → category shows under both.
    - `ACategoryShowsUnderItself`.
    - `WithNoCategoryAncestorATagIsUncategorised`.
    - `AnExcludedCategoryIsOptedOut`: `Shown` empty, `OptedOut` holds it, and `Uncategorised` is true.
    - `ACategoryThatExcludesItself`: `OptedOut` holds it; uncategorised without a category ancestor, but not with one.
    - `OptingOutDoesNotAffectDescendants`: category ← parent (opts out) ← child: the child still shows under it.
    - `LoopsTerminate` (R-2): categories 1→2→1: each shows under both, and neither is uncategorised.
    - `TheLoopCutOffStopsAt1023Levels`: in a chain of plain tags topped by one category, a tag 1,023 links below the category shows under it; one 1,024 links below is
      uncategorised.
    - `CategoriesAreCachedPerGraph`: `CategoriesOf(1)` twice is the same instance; after an `Update` that sets a parent's `IsCategory`, the new graph's answer includes it and the
      old graph's does not.
- [ ] **Step 2: Run the Domain tests.** Expect a compile failure.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run the Domain tests, then the architecture tests.** Expect both to pass.
- [ ] **Step 5: Commit.** `feat(✨): add tag inheritance and TagStudio's category rules`

### Task 4: Search and the category lens

**Files:**
- Create: `Source/Domain/Search/TagSearch.cs`, `TagSearchResult.cs`; `Source/Domain/Categories/CategoryLens.cs`
- Create: `Tests/Domain.Tests.Unit/Common/DemoGraph.cs`
- Modify: `Tests/Domain.Tests.Unit/Domain.Tests.Unit.csproj`: link `..\..\Docs\UserInterfaceDesign\Prototype\demo-tag-graph.json` as `Fixtures\demo-tag-graph.json`, copied to the
  output
- Test: `Tests/Domain.Tests.Unit/Search/TagSearchTests.cs`, `Categories/CategoryLensTests.cs`

**Interfaces:**
- Consumes: `TagGraph.DisplayName`, `TagGraph.CategoriesOf`, `TagHierarchy`.
- Produces:

```csharp
// Domain.Search
public sealed record TagSearchResult(IReadOnlySet<int> Matches, IReadOnlySet<int> ChildTags); // ChildTags: descendants of a match that are not matches themselves

public static class TagSearch
{
    public static TagSearchResult Find(TagGraph graph, string query, bool includeChildTags);
}

// Domain.Categories
public sealed record CategoryLens(int CategoryId, IReadOnlySet<int> Reach, IReadOnlySet<int> Members, IReadOnlySet<int> OptedOut, IReadOnlySet<int> OnPath)
{
    public static CategoryLens? For(TagGraph graph, int categoryId); // null when the tag is missing or not a category: the lens must close
}

// Domain.Tests.Unit.Common
public static class DemoGraph { public static TagGraph Load(); }     // a minimal JsonDocument reader, for tests only; milestone 3 writes the real one
```

Matching is `Contains(…, StringComparison.OrdinalIgnoreCase)` on the trimmed query. A blank query matches nothing.

- [ ] **Step 1: Write the failing tests.**
  - Search:
    - `FindsByEachField`: one case each for name, display name, shorthand and alias, in the wrong case.
    - `TheQueryIsTrimmed`: `"  jinx "` finds Jinx.
    - `ABlankQueryMatchesNothing`: `""` and `"  "`, with child tags on.
    - `ChildTagsAreListedApart`: links 2→1 and 3→2, where 1 and 3 match: `Matches {1, 3}`, `ChildTags {2}`; with the option off, `ChildTags` is empty.
    - `QueryIsLiteral`: on the demo graph `"(fnaf)"` finds only 1006; `".*"` finds nothing.
    - `SearchIgnoresTheCulture`: with `CultureInfo.CurrentCulture` set to `tr-TR` (restored afterwards), `"i"` finds `"ICON"`.
  - Lens, on the demo graph:
    - `DemoGraphHas28TagsAnd28Links`.
    - `SeriesLens` (AS-6), category 1004: `Reach` is `{1004, 1006, 1007, 1008, 1021, 1022, 1023, 1024, 1025, 1027, 1028}`; `OptedOut` is `{1027}`; `Members` and `OnPath` are
      `Reach` without 1027.
    - `JinxShowsUnderCharacterOnly` (AS-6): `CategoriesOf(1027)`: `Shown {1001}`, `OptedOut {1004}`.
  - Lens, built by hand:
    - `AnOptedOutTagOnThePathOfAMember`: category 1 ← 2 (excludes 1) ← 3: `Members {1, 3}`, `OptedOut {2}`, `OnPath {1, 2, 3}`.
    - `NoLensForAMissingTagOrAPlainTag`: both give `null`.
- [ ] **Step 2: Run the Domain tests.** Expect a compile failure.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run the Domain tests, then the architecture tests.** Expect both to pass.
- [ ] **Step 5: Commit.** `feat(✨): add tag search and the category lens`

### Task 5: Bring the SDD up to date

**Files:**
- Modify: `Docs/Specs/1-tagstudio-tag-editor-master-design.md`

Checked against the TagStudio source on 2026-12-09: the SDD pins 9.6.4, but cites two files that exist only on TagStudio's `main` branch. The category rule itself reads the same in
both.

- [ ] **Step 1: Amend the SDD.**
  - Revision History: a row for this milestone.
  - §1.3: in 9.6.4 the category rule is `FieldContainers.get_tag_categories` in `qt/mixed/field_containers.py`. `qt/controllers/tiles/tile_list.py` and
    `core/library/tag_cache.py` are on `main` only.
  - §5.1: `TagCategories` holds `IReadOnlySet<int>`s; the ID rule when the highest ID is `int.MaxValue`.
  - §5.2: add `Empty`, and `From` with its checks; a draft naming a missing parent → `Tag.NotFound`.
  - §5.4: name 9.6.4's method, and `CategoriesOf` as the cache. §5.5: the `TagCache` methods it mirrors are on `main`.
  - §7.7: `TagSearchResult`, and that `CategoryLens.For` gives null when the lens must close.
  - §14.1, D13: the tag cache is on `main`, not in 9.6.4.
  - §14.2: three rows.

    | #   | Conflict                                                                                                                                  | Resolution                                                                         |
    |-----|-------------------------------------------------------------------------------------------------------------------------------------------|------------------------------------------------------------------------------------|
    | C10 | The design spec and SDD cite `tile_list.py` and `tag_cache.py` for 9.6.4; they exist only on `main`.                                      | The 9.6.4 equivalents are cited.                                                   |
    | C11 | R-6 clears a deleted tag from other tags' exclusions. TagStudio's `main` does so; 9.6.4's `Library.remove_tag` does not.                  | R-6 stands: this app can reuse the highest ID, so a stale one could bind wrongly.  |
    | C12 | 9.6.4 ignores a disambiguating parent whose ID is 0 (`if tag.disambiguation_id:`).                                                        | R-3 stands: tag 0 is a parent like any other.                                      |
- [ ] **Step 2: Check the wrap.** No prose line over 180 characters, measured with PowerShell's `[string].Length`.
- [ ] **Step 3: Commit.** `docs(📝): align the SDD with the domain model and TagStudio 9.6.4`

### Task 6: TagStudio parity fixtures

**⚠ Owner approval first.** SDD §12.2 needs a Python script that downloads one GPL-3.0 file from TagStudio and *runs* a function from it. Claude's permission checks blocked this
once while the plan was being written, so the script is untried. Before Step 2, the controller asks the owner either to allow it or to run the command themself. If the owner
declines, do not work around it: skip Steps 2–5, list them in the ledger as outstanding, and report R-8's parity as **unproven**.

**Files:**
- Create: `Tests/Domain.Tests.Unit/Fixtures/generate_category_parity.py`, `Fixtures/category-parity.json` (generated)
- Modify: `Tests/Domain.Tests.Unit/Domain.Tests.Unit.csproj` (copy `category-parity.json` to the output); SDD §12.2
- Test: `Tests/Domain.Tests.Unit/Categories/CategoryParityTests.cs`

**Interfaces:**
- Consumes: `TagGraph.From`, `TagGraph.CategoriesOf`.
- Produces: the fixture file, one graph per line:

```json
{
"tagStudioVersion": "9.6.4",
"graphs": [
{"tags":[{"id":1000,"isCategory":true,"exclusionIds":[1001]}],"links":[{"childId":1001,"parentId":1000}],"expected":[{"id":1000,"shown":[1000],"uncategorised":false}]}
]
}
```

- [ ] **Step 1: Write the generator**, with the Python standard library only.
  - Usage: `python generate_category_parity.py <output.json>`. Output is UTF-8 with LF endings.
  - Download `https://raw.githubusercontent.com/TagStudioDev/TagStudio/v9.6.4/src/tagstudio/qt/mixed/field_containers.py`. Refuse to continue unless its SHA-256 matches a constant
    in the script, taken from a copy the implementer has read. The source is never saved in this repository.
  - With `ast`, extract only the `get_tag_categories` function and compile that, so nothing else in the file runs and PySide6 is not needed.
  - Call it with a stand-in `self` whose `lib.get_tag_hierarchy(ids)` returns `{id: tag}` for the given tags and all their ancestors. Stand-in tags carry `id`, `is_category`,
    `exclusion_ids` (IDs) and `parent_tags` (a set of tags), hashed and compared by ID.
  - Generate 300 graphs from `random.Random(20261209)` by SDD §12.2's rules: 3–14 tags with IDs from 1000; 35% categories; each ordered pair of different tags linked with 18%
    probability; each tag excluding each category, itself included, with 20%.
  - The function returns category → tags, with `None` for the uncategorised group; turn it into each tag's sorted `shown` list and `uncategorised` flag.
- [ ] **Step 2: With the owner's approval, generate the fixture twice.** Both files must be identical.
- [ ] **Step 3: Write the test.** `MatchesTagStudioOnEveryGraph`: the fixture holds 300 graphs; for every tag, `CategoriesOf(id).Shown` and `.Uncategorised` equal the expected
  values. Collect all mismatches and assert the list is empty. (`OptedOut` is not in TagStudio's answer; Task 3 covers it.)
- [ ] **Step 4: Run the Domain tests.** Expect a pass. Then prove the test can fail: temporarily change `TagCategoriser` to ignore exclusions, see it fail, and restore it.
- [ ] **Step 5: Update SDD §12.2** to describe the generator as built, and **commit.** `test(✅): prove category parity with TagStudio 9.6.4`

---

## After Task 6 (controller)

- [ ] `dotnet clean Erdmier.TagStudioTagEditor.slnx; dotnet build Erdmier.TagStudioTagEditor.slnx`: no warnings or errors. Then `dotnet test --solution
  Erdmier.TagStudioTagEditor.slnx`: all pass.
- [ ] Final whole-branch review and its fix waves, as `CLAUDE.md` sets out; clean up the ledger.
- [ ] Push the branch and open a pull request.

## Rulings in This Plan

Taken without the owner; each costs little to reverse.

| Ruling                                                                                           | Cost if wrong                                                                                      |
|--------------------------------------------------------------------------------------------------|----------------------------------------------------------------------------------------------------|
| `TagGraph.From` throws on an invalid graph: milestone 3's reader repairs files before calling it. | Changing one signature to `ErrorOr`.                                                               |
| A draft naming a missing parent is refused, not repaired.                                        | One condition.                                                                                     |
| R-6 and R-3 stand where they differ from 9.6.4 (C11, C12).                                       | One condition each.                                                                                |
| `GetTagCategories` keeps TagStudio's full 1,023 steps inside a loop.                             | Slow only if hundreds of tags form one big loop. Milestone 4 measures it; list it as outstanding.  |
