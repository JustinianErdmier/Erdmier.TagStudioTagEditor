# Tag Graph Desktop App: Design Spec for the SDD

Dec 9, 2026 · @Justinian

## Purpose and how to use this spec

This spec defines a Windows desktop application, built with Avalonia, that reproduces the behaviour of the browser prototype "TagStudio Tag Graph View". You, the agent, will use it
to write a Software Design Document (SDD) that a developer can build from.

Rules for the agent:

- **The prototype is the reference.** Where this spec is silent, match the prototype source `TagGraphApp.jsx` (supplied with this spec). Where the two disagree, this spec wins;
  flag the conflict in the SDD.
- **"Must" is a requirement; "should" is guidance; "may" is optional.** Do not turn guidance into requirements or drop requirements.
- **TagStudio parity is non-negotiable.** Every rule in *Domain model and TagStudio parity rules* mirrors TagStudio's own code. Do not simplify or "improve" them.
- **Do not invent scope.** Anything not listed here is out of scope; propose it as a future option at most.
- **Resolve open decisions explicitly.** The *Open decisions* section lists choices the author has not made. Recommend an option for each, mark it as a recommendation, and do not
  treat it as settled.
- **Language:** write the SDD in British English. All code samples in C#.

## Product summary and scope

The app lets a person build, explore and edit a TagStudio-style tag hierarchy as an interactive graph, and save it as a JSON file. Tags are nodes; child-to-parent relationships are
arrows. The MVP is JSON-only: it does not read or write TagStudio libraries.

The first published version will read and write the TagStudio library database directly, pinned to one TagStudio release and its database version. The MVP must be designed so that
this can be added without reworking the domain, layout or UI (see *Planned: TagStudio database support*).

**In scope (MVP)**

- Windows 10 and 11 desktop app, Avalonia, single window, dark theme only.
- Create, edit and delete tags, with every property listed in the domain model.
- Three automatic layouts: Force-Directed (default), Hierarchical and Circular.
- Pan, zoom (centred on the cursor), Fit, select, hover highlighting.
- Search (verbatim, with an optional "Include child tags" mode) and the category lens.
- Details sidebar, tag editor dialog, right-click context menu.
- File: New, Open, Save, Close, Load Demo; unsaved-changes protection.

**Out of scope (do not build)**

- Tag colours and colour groups (every tag is uncoloured).
- Tag icons.
- Manual node positioning: tags cannot be dragged, and positions are never saved.
- Reading or writing a TagStudio library (`ts_library.sqlite`) in the MVP. It is required for the first published version.
- File (entry) counts per tag.
- Light theme, localisation into other languages, macOS or Linux packaging (Avalonia makes these possible later; do not design them in now beyond keeping strings in resources).
- Undo/redo (see *Open decisions*).

## Domain model and TagStudio parity rules

The model has two kinds of record: tags and parent links. Every rule below mirrors TagStudio v9.6.4 and its main branch (checked December 2026); the SDD must keep them exactly.

### Tag

| Field              | Type           | Rules                                                                                                                         |
|--------------------|----------------|-------------------------------------------------------------------------------------------------------------------------------|
| `Id`               | int            | Unique, non-negative. IDs 0–998 are built-in (reserved). New tags get `max(999, highest ID) + 1`, so user tags start at 1000. |
| `Name`             | string         | Required, trimmed, non-empty. Need not be unique.                                                                             |
| `Shorthand`        | string         | Optional (empty string when absent).                                                                                          |
| `Aliases`          | list of string | Trimmed, empty entries dropped.                                                                                               |
| `IsCategory`       | bool           | See *Categories*.                                                                                                             |
| `IsHidden`         | bool           | Hides the tag's **files** from TagStudio searches by default. The tag itself is always shown in this app.                     |
| `DisambiguationId` | int?           | At most one; must be one of the tag's parents.                                                                                |
| `ExclusionIds`     | list of int    | Categories the tag opts out of (TagStudio's `CategoryExclusion`). May contain the tag's own ID.                               |

### Parent link

`{ ChildId, ParentId }`. A tag may have any number of parents (many-to-many). Duplicate links are ignored.

### Rules

1. **No self-parent.** A tag cannot be its own parent; the editor never offers it and the model drops it.
2. **Loops are allowed.** A → B → A is valid, as in TagStudio. Every traversal must track visited tags (or use TagStudio's 1,024-step cut-off where stated) so loops terminate.
3. **Display name.** If `DisambiguationId` is set, display `"{Name} ({parent.Shorthand or parent.Name})"`; otherwise `Name`.
4. **Disambiguation integrity.** Removing that parent link, or deleting that parent tag, sets `DisambiguationId` to null. Selecting a different disambiguating parent replaces the
   old one.
5. **Built-in tags** (IDs 0–998) can be edited but never deleted.
6. **Deleting a tag** removes its parent links (both directions), clears any other tag's `DisambiguationId` pointing at it, and removes its ID from every other tag's
   `ExclusionIds`.
7. **Removing a parent does not prune exclusions.** Stale `ExclusionIds` stay until that category tag is deleted (TagStudio behaviour).

### Categories

Port TagStudio's `TileList.get_tag_categories` exactly. For one tag it returns the categories the tag shows under, the categories it has opted out of, and whether it falls into the
uncategorised group:

```csharp
public sealed record TagCategories(ISet<int> Shown, ISet<int> OptedOut, bool Uncategorised);

public static TagCategories GetTagCategories(Tag tag, IReadOnlyDictionary<int, Tag> byId, ILookup<int, int> parentsOf)
{
    var excluded = tag.ExclusionIds.ToHashSet();
    var shown = new HashSet<int>(); var optedOut = new HashSet<int>();
    var hasCategoryParent = false; var loop = 0;
    var parentIds = parentsOf[tag.Id].ToList();
    while (parentIds.Count > 0)
    {
        if (++loop >= 1024) break;                 // TagStudio's loop cut-off
        var next = new HashSet<int>();
        foreach (var pid in parentIds)
        {
            if (!byId.TryGetValue(pid, out var p)) continue;
            if (p.IsCategory)
            {
                if (!excluded.Contains(p.Id)) { shown.Add(p.Id); hasCategoryParent = true; }
                else optedOut.Add(p.Id);
            }
            foreach (var gp in parentsOf[p.Id]) next.Add(gp);
        }
        parentIds = next.ToList();
    }
    var uncategorised = false;
    if (tag.IsCategory && !excluded.Contains(tag.Id)) shown.Add(tag.Id);
    else
    {
        if (tag.IsCategory) optedOut.Add(tag.Id);
        if (!hasCategoryParent) uncategorised = true;
    }
    optedOut.ExceptWith(shown);
    return new TagCategories(shown, optedOut, uncategorised);
}
```

In plain terms: a tag shows under every category tag among **all** its ancestors (any depth), except those in its own `ExclusionIds`. A category tag also shows under itself unless
it excludes itself. Opting out does not affect descendants: if League of Legends excludes Series, Jinx (a child of League of Legends) still shows under Series.

### Inheritance (for search)

"Descendants of X" means X plus every tag that inherits from X, directly or through a chain of parents (TagStudio's `TagCache.with_descendants`), found by breadth-first search with
a visited set.

## Graph file format (.json, version 1)

A graph is saved as one UTF-8 JSON file. Files must be interchangeable with the prototype in both directions.

```json
{
  "format": "tagstudio-tag-graph",
  "version": 1,
  "savedAt": "2026-12-09T13:20:02.000Z",
  "layout": "Force-Directed",
  "tags": [
    { "id": 1006, "name": "Freddy", "shorthand": "", "aliases": ["Freddy Fazbear"],
      "isCategory": false, "isHidden": false, "disambiguationId": 1007, "exclusionIds": [] }
  ],
  "edges": [ { "from": 1006, "to": 1007 } ]
}
```

- `edges[].from` is the child, `to` the parent.
- `layout` is one of `Force-Directed`, `Hierarchical`, `Circular`; on open it selects that layout.
- Property names are camelCase; write with two-space indentation.
- Unknown properties are ignored on open (older files may contain `positions` or `entryCount`; both are ignored and not written back).

### Save

- **Save (Ctrl+S)** writes to the current file. With no current file, it behaves as Save As.
- **Save As** (see *Open decisions*) shows a save dialog filtered to `*.json`, defaulting to `tag-graph.json`.
- Save is disabled when the graph has no tags.
- Write atomically: write a temporary file in the same folder, then replace the target.
- After a successful save: clear the unsaved flag, show the file name in the title bar, show a success toast.

### Open: validation and repair

Refuse the file, with this message in an error toast, when:

| Condition                                 | Message                                                                |
|-------------------------------------------|------------------------------------------------------------------------|
| Not valid JSON                            | This file isn't valid JSON.                                            |
| `format` missing or different             | This isn't a tag graph file (missing "format": "tagstudio-tag-graph"). |
| `version` not a number, or greater than 1 | This file was saved by a newer version ({version}) of the tag graph.   |
| `tags` missing or not an array            | This file has no tag list.                                             |
| Two tags share an ID                      | Two tags share the ID {id}.                                            |

Otherwise open it, repairing these and listing each repair once in a warning toast ("Fixed while opening: …"):

- A tag without a valid non-negative integer ID is skipped.
- A tag with an empty name is skipped.
- A link to a missing tag is skipped; a self-link is skipped; duplicates are dropped silently.
- A `disambiguationId` that is not one of the tag's parents is cleared.
- Non-integer `exclusionIds` entries are dropped; non-string aliases are dropped.

## Planned: TagStudio database support

The MVP reads and writes only the JSON graph file. The first published version will open a TagStudio library and edit its tags in the library database
(`.TagStudio/ts_library.sqlite`) directly. The SDD must design the MVP for that step and describe it as a planned phase; the MVP must not build it.

### What the published version must do

- **Version pinning.** Each release supports exactly one TagStudio release and its database version. On open, read the library's database version the way TagStudio does
  (`Library.get_version`) and refuse any other version with a clear message naming both versions. Never migrate a library.
- **Mapping.** Tags ↔ the `tags` table (`id`, `name`, `shorthand`, `is_category`, `is_hidden`, `disambiguation_id`); parent links ↔ `tag_parents` (`parent_id`, `child_id`);
  aliases ↔ `tag_aliases`; exclusions ↔ TagStudio's category exclusions table. Confirm the exact names against the pinned release's models.
- **Preserve what the app does not edit.** Leave colour (`color_namespace`, `color_slug`), `icon`, entries, fields and folders untouched on every write.
- **Built-in tags** (Archived 0, Favorite 1, Meta Tags 2) always exist in a library and stay undeletable.
- **Same semantics as TagStudio's own writes.** Port the behaviour of `Library.add_tag`, `update_tag`, `remove_tag`, `update_parent_tags` and `update_aliases`. In particular,
  deleting a tag also removes it from every file tagged with it (TagStudio deletes the `tag_entries` rows); the delete confirmation must say so when a library is open.
- **Safety.** Every save is one transaction. Back up the database once per session before the first write. Detect a library that changed on disk (for example, edited in TagStudio
  meanwhile) and reload or refuse to overwrite rather than losing the other change.

### What this means for the MVP's design

- Put storage behind an interface (for example `IGraphStore` with `Load`, `Save` and `Describe`), with the JSON file as the first implementation, so a SQLite store can be added
  later without touching the domain, layout or UI.
- Keep the domain free of store details, but give each store a way to carry fields it must preserve (such as colours and icons) through a load and save.
- Treat the document lifecycle (nothing open, untitled, saved, modified) as independent of the store, so "Open library…" can join the File menu as a second source.

### Decisions for the SDD to recommend

- **D12** SQLite access: `Microsoft.Data.Sqlite` with hand-written SQL, or EF Core mapped to TagStudio's schema.
- **D13** Behaviour when TagStudio has the same library open: read-only with a warning, or allow writes with change detection.
- **D14** How the version pin is shipped: one app build per TagStudio release, or a table of supported versions in one build.

The SDD's Persistence chapter must design both stores, and its testing strategy must include fixtures created by the pinned TagStudio release.

## Functional requirements

The window has five regions: a menu bar, a toolbar, the graph canvas, a details sidebar that overlays the canvas's right edge (270 px), and floating overlays on the canvas (legend
bottom-left, hint bar bottom-right, toasts top-right). The prototype shows each one.

### Window title and start-up

- **FR-1** The app opens with no graph: a blank canvas showing "No graph open", the line "Create a tag, open a saved tag graph (.json), or load the demo graph to explore.", and
  three buttons: + New Tag, Open…, Load Demo.
- **FR-2** When a graph is open but empty (after New), the canvas shows "This graph is empty" and "Add a tag to start building it, or open a saved tag graph (.json) instead."
- **FR-3** Window title: `TagStudio — Tag Graph View` with nothing open; `… — {file name or Untitled}` once a graph is open; a trailing `  • ` while there are unsaved changes. The
  menu bar's right side shows `{n} tags · {m} relationships`.

### File menu

| Item      | Shortcut | Behaviour                                                                                   |
|-----------|----------|---------------------------------------------------------------------------------------------|
| New       | Ctrl+N   | Empty, untitled graph.                                                                      |
| Open…     | Ctrl+O   | Open dialog filtered to `*.json`, then the open rules in *Graph file format*.               |
| Save      | Ctrl+S   | As in *Graph file format*. Disabled with no tags.                                           |
| Close     | —        | Back to the start screen. Disabled when nothing is open.                                    |
| Load Demo | —        | Loads the 28-tag demo graph from the prototype (`INITIAL_TAGS`, `INITIAL_EDGES`), untitled. |
| Exit      | Alt+F4   | Closes the app.                                                                             |

- **FR-4** New, Open, Close, Load Demo and Exit (including the window's close button) must ask first when there are unsaved changes: "Discard unsaved changes?" with Cancel and
  Discard changes (the desktop app should add **Save** as a third choice).
- **FR-5** Unsaved changes = any create, edit or delete since the last New, Open, Load Demo or Save. Layout, zoom, selection, search and lens never count.
- **FR-6** Opening or loading resets selection, hover, search and lens, and runs a fresh layout with Fit.

### Toolbar (left to right)

1. **Search box** ("Search tags…", clear button). Case-insensitive substring match against name, display name, shorthand and every alias.
2. **Include child tags** checkbox. When on, the highlight is the matches plus all their descendants (TagStudio's search inheritance).
3. **Result count**, shown while searching: `{n} match(es)`, plus `  + {k} child ` when child tags add any.
4. **Lens chip**, shown only while a lens is open, preceded by its own vertical separator: `◆ {category}: {n} shown · {k} hidden` and a × button.
5. Separator, then **Layout:** Force-Directed, Hierarchical, Circular (the active one highlighted; clicking it again re-runs it from scratch).
6. Spacer, then **zoom controls:** −, the percentage, +, **Fit**.
7. Separator, then **+ New Tag**.

### Canvas interaction

| Input                        | Result                                                           |
|------------------------------|------------------------------------------------------------------|
| Hover a tag                  | Pointer cursor; tag glows; its lines highlight.                  |
| Click a tag                  | Select it; open the sidebar.                                     |
| Click empty canvas           | Deselect; close the sidebar.                                     |
| Double-click a tag           | Open the editor for it.                                          |
| Right-click a tag            | Select it and open its context menu.                             |
| Mouse wheel                  | Zoom by ×1.08 / ×0.92, keeping the point under the cursor fixed. |
| − / + buttons                | Zoom by ×0.85 / ×1.15 about the centre of the visible canvas.    |
| Alt+left-drag or middle-drag | Pan.                                                             |
| Esc                          | Close the lens (and any open menu).                              |

Tags cannot be dragged. Zoom is clamped to 10%–300%. When selecting a tag would leave it under the sidebar, pan just enough to keep it 24 px clear of the sidebar.

### Context menu

Edit Tag · Add Child Tag (opens the editor for a new tag with this tag pre-filled as its parent) · Add Parent Tag (opens the editor) · separator · Add to Search (sets the search
text to the tag's name) · lens items · separator · Delete Tag (disabled for built-in tags, tooltip "Built-in tags can't be deleted").

Lens items: a category tag offers **Category Lens**. Every tag also offers **Category Lens: {category}** for each category it shows under (sorted by name, excluding itself). A tag
with none shows a disabled "No categories". The menu must stay inside the window.

### Details sidebar

Shown for the selected tag, top to bottom:

1. Display name, with **Category** and **Built-in** badges where they apply; the base name underneath when it differs from the display name.
2. **Shorthand** and **Aliases**, when present.
3. **Parent Tags** as chips (click selects that tag); the disambiguating parent carries a DISAMB marker.
4. **Shows Under**: category chips (click opens that lens); "No category (general tag group)" when uncategorised. **Hidden From**: opted-out categories, each with an eye-off icon.
   The note "Change category visibility in Edit Tag."
5. **Child Tags** as chips (click selects).
6. **Edit Tag** and **Delete Tag** buttons (Delete disabled for built-ins).
7. For hidden tags: "Is Hidden: files with this tag are left out of searches unless 'Show Hidden Entries' is on."

### Tag editor (create and edit)

A modal dialog titled Create Tag or Edit Tag, with these fields in order:

- **Name** (required; Save disabled while blank), **Shorthand**, **Aliases** (comma-separated), **Is Category**, **Is Hidden**, each with the helper text from the prototype.
- **Parent Tags**: a list of chosen parents, each with a **Disambiguate** radio and a remove button; a search box to add parents. The picker lists every tag except this tag and its
  current parents, matching name, shorthand and aliases. Only one parent can disambiguate; clicking the selected one clears it; removing that parent clears it.
- **Category Visibility** ("Inherited from parent tags"): an eye toggle per row, shown = not in `ExclusionIds`. Rows: the tag itself, labelled "(this tag)", when Is Category is
  ticked; then every category among the chosen parents and their ancestors, sorted case-insensitively by name. With no rows: "No categories. This tag appears in the general
  (uncategorised) group."
- **Display Name Preview**, shown while a disambiguating parent is set.
- Buttons: Cancel, and Create Tag or Save Changes.

The editor works on a copy; nothing changes until Save. For a new tag that excludes itself, map the placeholder to the new ID on save. TagStudio cannot show a brand-new tag's own
row (a known TagStudio bug); this app shows it.

### Delete

Confirm with "Delete "{display name}"?" and "This removes the tag, its aliases and all its parent/child relationships. Tags that used it for disambiguation go back to their base
name." Buttons: Cancel, Delete (destructive style).

### Category lens

- **What it highlights**, for category C: *reach* = C plus its descendants; *members* = tags in reach whose categories include C; *opted out* = tags in reach that would show under
  C but exclude it; *on path* = reach ∩ (members plus all their ancestors).
- **Drawing**: members and C get the lens outline (C thicker); opted-out tags at 55% opacity with an eye-off badge on their top-right corner; other reach tags at 30%; everything
  else at 12%. A line is lit when both ends are in reach and its child end is on path; faint (20%) when both ends are in reach but it is not on a member's path; near-invisible
  otherwise.
- **Opening** a lens fits the view to the reach (respecting the sidebar). It closes on ×, Esc, or when C stops being a category or is deleted.
- The lens takes over dimming from search and selection while open.

### Toasts and legend

- Toasts stack top-right and disappear after 3 s (click to dismiss). Kinds: success, warning, error. Created, updated and deleted tags, file actions and repairs all toast.
- The legend lists: Tag (pill), Category tag (◆, rounded rect), Hidden tag (hides its files), → Child to parent, → Disambiguating parent; plus Search match and Child of a match
  while searching; plus Shows under the category and Hidden from the category while a lens is open.
- The hint bar reads: Click select · Double-click edit · Right-click menu · Scroll zoom · Alt+drag pan.

## Layout engine

The app places every tag automatically; there is no manual positioning. Three layouts share one contract: given tags, links, node sizes and the canvas size, return a position per
tag (and, for Hierarchical, routes for some links). The layout code must have no UI dependencies so it can be unit-tested. Port the prototype's `forceLayout`, `hierLayout`,
`circLayout`, `computeDepths` and `avoidLinesPass` faithfully; the constants are collected in the appendix.

**Shared rules**

- Node size: width = max(50, label width + 32) at 11 px semibold; height 30. The label is the display name.
- Minimum gaps between node boxes: **24 px** between unrelated tags, **60 px** between tags joined by a link. Every layout must meet them.
- Link geometry: a quadratic curve bending left of child → parent, offset min(0.15 × length, 60) at the midpoint. Layouts that keep lines clear of tags must test against this
  curve, not a straight line.

### Force-directed (default)

A spring simulation: tags repel each other, links pull their ends together, and tags are drawn towards their categories.

1. **Spring length** k = 0.6 × √(W × H ÷ N).
2. **Start** (fresh): tags evenly on a ring of radius 0.35 × min(W, H), in tag order.
3. **Each iteration** (300; temperature starts at 0.08 × W and decays ×0.985; each tag's step is capped at the temperature):
    1. Repulsion between every pair closer than 2.5k: k² ÷ d × (1 − d ÷ 2.5k).
    2. Attraction along each link: d² ÷ k × 0.4.
    3. Category grouping: each tag is pulled towards every category it shows under (from *Categories*), except itself and its direct parents: d² ÷ k × 0.25.
    4. Centring: (W/2 − x) × 0.02 horizontally, (H/2 − y) × 0.02 × max(1, W/H) vertically, so the result matches the window's shape.
    5. Overlap pass: any pair closer than its minimum gap is pushed apart along the axis of smaller overlap (each by 0.52 × the overlap).
    6. After the first 30% of iterations, the line-clearing pass: a tag that a link (not its own) runs through, with a 12 px margin, is pushed off the curve (sampled as 6 segments)
       by half the overlap; the link's ends move 0.2 × that the other way.
4. **No window boundary.** Do not clamp to the canvas; Fit brings the result into view.
5. **Final settle**, up to 40 rounds: one line-clearing pass, then overlap passes (up to 200, pushing each pair fully apart) until no pair breaks its gap; stop when the
   line-clearing pass moved nothing.

### Hierarchical

Parents sit above children, one row per depth, with rows 130 px apart.

1. **Depth** = the longest chain of parents above a tag, starting from tags with no parents. A link that would close a loop is skipped; tags reachable only through a loop start at
   depth 0.
2. **Placeholders**: a link spanning more than one row gets a 14 px placeholder in each row it crosses.
3. **Ordering**: pack each row with 24 px gaps; then 12 alternating down/up sweeps, each sorting a row by the mean x of its neighbours in the row above (down) or below (up) and
   re-placing it; then swap neighbours in a row whenever that lowers the crossings with the adjacent rows (up to 30 rounds).
4. **Placement**: four passes placing each tag as near as the gap allows to the mean x of all its neighbours. Each row is placed left to right, then right to left, then shifted so
   it sits on average where its tags want to be.
5. **Compression**: any vertical band empty in every row and wider than 60 px is shrunk to 60 px.
6. **Line clearing**, up to 40 rounds: a tag that a link (not its own) runs through, with a 12 px margin, slides sideways within its row; then each row is re-packed in x order
   **without** re-centring.
7. **Routes**: links with placeholders are drawn as a Catmull-Rom curve through the placeholder points; other links use the shared curve.

Measured on the demo graph: 9 line crossings (down from 79 in a naive layered layout) and no line through a tag.

### Circular

Tags sit on one circle in tag order, starting at the top. Each tag's share of the circle is proportional to its width + 14; the radius is the larger of 0.38 × min(W, H) and 1.15 ×
(total of width + 14) ÷ 2π, so labels never overlap.

### When the layout runs

| Trigger                                                 | Layout                                         | View      |
|---------------------------------------------------------|------------------------------------------------|-----------|
| Open, Load Demo, New, first tag added to an empty graph | Fresh                                          | Fit       |
| Switch layout, or click the active layout button        | Fresh                                          | Fit       |
| Canvas resized                                          | Fresh                                          | Fit       |
| An edit that changes the layout signature (below)       | Incremental (Force-Directed) or fresh (others) | Unchanged |
| Any other edit (aliases, Is Hidden)                     | None                                           | Unchanged |

**Layout signature** = the sorted tag IDs with each tag's rounded width, plus the sorted links, plus (Force-Directed only) each tag's set of categories shown. So renaming a tag,
changing a disambiguating parent or its shorthand, adding or removing a tag or link, and (in Force-Directed) changing Is Category or category visibility all re-run the layout.

**Incremental force-directed run (warm start).** Start from the current positions; a new tag starts 70 px below a linked tag, or near the centre. *Affected* tags = new tags, tags
whose width, parents, children or categories changed, and their direct neighbours. Affected tags move freely under the normal forces; every other tag replaces the centring pull
with a pull of strength 1.0 back to its previous position. Run 40 iterations at a starting temperature of 0.01 × W, then the final settle. On the demo graph this keeps unaffected
tags within about 10–15 px of where they were.

### Fit

Zoom and pan so every tag (plus 12 px above for the category marker) fits the visible canvas with 32 px padding. The visible canvas excludes the sidebar when it is open. The fitted
zoom is clamped to **50%–300%**: when the graph does not fit at 50%, centre it. Then, while any tag would sit under the legend (with 8 px margin), reduce the zoom by ×0.95, up to
20 times, never below 50%. Manual zoom can still go down to 10%.

## Rendering and visual spec

The app uses one dark theme, matching the prototype's colours exactly. Draw order: background and grid, then links, then tags, then overlays. Labels scale with zoom; line widths,
dashes and arrowheads keep a constant on-screen size.

### Colours

| Element                                  | Value                                                                                                                |
|------------------------------------------|----------------------------------------------------------------------------------------------------------------------|
| Canvas background                        | `#1A1A1E`, grid lines every 40 px at white 2.5%                                                                      |
| Menu bar / toolbar / sidebar             | `#111113` / `#1F1F23` / `#1F1F23`; borders `#2A2A2E`                                                                 |
| Controls                                 | fill `#28282E`, border `#3A3A40`, text `#B0B0B8`                                                                     |
| Text: primary / secondary / muted        | `#D4D4D8` / `#8B8B92` / `#6B6B72`                                                                                    |
| Tag fill / border / hover border / label | `#2C2C32` / `#55555E` / `#9A9AA6` / `#E4E4E8`                                                                        |
| Selected tag                             | white border 2.5 px, soft radial glow `rgba(140,170,220,0.22)`                                                       |
| Search match / child of a match          | border `#6B9FD4` / `#4F7099`, 2 px                                                                                   |
| Category lens accent                     | `rgb(212,178,106)`                                                                                                   |
| Primary button                           | fill `#2D6B3F`, border `#3A8A50`, text `#C0E8C8`                                                                     |
| Destructive button                       | fill `#6A2020`, border `#8A3030`, text `#F0A0A0`                                                                     |
| Toasts: success / warning / error        | `#1A3A2A`·`#2A6A3A`·`#A0F0B0` / `#4A3A1A`·`#7A6020`·`#F0D080` / `#4A1A1A`·`#7A2020`·`#F0A0A0` (fill · border · text) |

### Tags

- **Regular tag**: a pill (corner radius = half the height), 30 px tall, 1.2 px border, label 11 px semibold, centred.
- **Category tag**: corner radius 5 px, 2 px border, and a small ◆ (10 px, white 60%) centred 7.5 px above the box.
- **Hidden tag**: dashed border (4 on, 3 off).
- **Dimming**: with a tag selected, tags not linked to it drop to 15% opacity; while searching, non-highlighted tags drop to 15%; the lens has its own levels (see *Category lens*).

### Links and arrowheads

- Each link runs from the edge of the child's outline to the edge of the parent's outline, found by searching along the curve for where it crosses each rounded-rectangle outline
  (port `insideNode` and `crossing`).
- **Arrowhead**: a filled triangle 11 px long with a 0.42 rad half-angle, its tip 1 px outside the parent's outline, pointing along the line as it arrives. The line stops 30% of
  the way into the arrowhead. Draw arrowheads only when the line's opacity is above 5%.
- **Disambiguating link**: dashed (6 on, 3 off).
- **States** (colour · opacity · width):
    - Resting: `rgb(160,160,180)` · 8% · 1.2 px.
    - Link of the selected tag: `rgb(130,180,255)` · 90% · 2 px.
    - Link of the hovered tag: `rgb(180,180,210)` · 80% · 1.8 px.
    - Any other link while a tag is selected or hovered: 3%.
    - While searching: links between highlighted tags `rgb(130,170,230)` · 40%; others 4%.
    - Category lens: see *Category lens*.

### Typography

Use the platform UI font (Segoe UI Variable / Segoe UI on Windows). Sizes: section labels 10 px bold upper-case with 0.8 px letter spacing; body 12 px; dialog titles 14 px
semibold; tag labels 11 px semibold.

## Avalonia architecture guidance

Split the solution into three UI-free libraries and one Avalonia app, so the domain rules, layouts and file handling can be tested without a window. These are recommendations; the
SDD may change them if it says why.

&#91;embedded content: solution structure · 4 projects, arrows point to the project depended on\]

Arrows point to the project depended on. Add one test project per library plus a headless UI test project (*Testing*).

### Recommendations

- **MVVM** with CommunityToolkit.Mvvm (D3): `MainWindowViewModel` (document lifecycle, File commands, toolbar state), `GraphViewModel` (selection, hover, search, lens, zoom and
  pan), `SidebarViewModel`, `TagEditorViewModel`.
- **Immutable domain.** `TagGraph` is an immutable value; every edit is an operation that returns a new graph. This makes rules easy to test, keeps the background layout thread
  safe, and leaves room for undo (D4).
- **Graph control.** A custom `Control` that overrides `Render(DrawingContext)`. Apply zoom and pan with one transform; build link curves with `StreamGeometry`; cache each tag's
  `FormattedText`; divide pen widths by the zoom so lines keep their on-screen size. Hit-test in world coordinates with the same rounded-rectangle test the layout uses; add a
  spatial index once the graph is large.
- **Text measurement stays in the app.** Node widths depend on the font, so the app measures labels and passes sizes to the layout library. Tests use fixed sizes.
- **Layout coordinator.** Each layout request runs with `Task.Run` and a `CancellationToken`; a newer request cancels the older one; results are applied on the UI thread through
  `Dispatcher.UIThread`. Layouts must be deterministic.
- **Files.** Use `TopLevel.StorageProvider` (`OpenFilePickerAsync`, `SaveFilePickerAsync`) with a `*.json` filter, and `System.Text.Json` with a source-generated
  `JsonSerializerContext` so the app can be trimmed or compiled ahead of time.
- **Dialogs and toasts** are services behind interfaces, so view models can be tested without windows.

**Storage behind an interface.** TagGraph.Persistence exposes a store interface with the JSON file as its only MVP implementation; the TagStudio database store planned for the
first published version is a second implementation in its own project (see *Planned: TagStudio database support*).

The layout library's core contract:

```csharp
public enum LayoutKind { ForceDirected, Hierarchical, Circular }

public sealed record NodeSize(double Width, double Height);

public sealed record LayoutRequest(
    TagGraph Graph,
    IReadOnlyDictionary<int, NodeSize> Sizes,
    double CanvasWidth, double CanvasHeight,
    LayoutKind Kind,
    IReadOnlyDictionary<int, Point2>? Previous,   // null = fresh run
    IReadOnlySet<int>? Affected);                 // tags free to move in a warm run

public sealed record LayoutResult(
    IReadOnlyDictionary<int, Point2> Positions,
    IReadOnlyDictionary<(int Child, int Parent), IReadOnlyList<Point2>> Routes);

public interface ILayoutEngine
{
    LayoutResult Run(LayoutRequest request, CancellationToken cancellationToken);
}
```

## Non-functional requirements

The app must stay responsive on real libraries, which are far larger than the 28-tag demo. The prototype's algorithms are quadratic (repulsion over every pair, line clearing over
every tag × link), so the SDD must address scale explicitly.

| Area                    | Requirement                                                                                                                                                                                                                                                                                           |
|-------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Fresh layout time       | ≤ 2 s for 500 tags and 1,000 links on a mid-range PC (4 cores, 2020 or later).                                                                                                                                                                                                                        |
| Incremental layout time | ≤ 0.5 s for the same graph.                                                                                                                                                                                                                                                                           |
| UI responsiveness       | Layout runs off the UI thread and can be cancelled by a newer request; show a progress indicator after 300 ms; the old layout stays visible until the new one is ready.                                                                                                                               |
| Rendering               | Pan and zoom at 60 fps with 1,000 tags.                                                                                                                                                                                                                                                               |
| Larger graphs           | May replace the all-pairs repulsion with an approximation (e.g. Barnes–Hut) above a threshold the SDD sets, provided every layout invariant in *Testing* still holds.                                                                                                                                 |
| Start-up                | Window usable within 2 s on the reference PC.                                                                                                                                                                                                                                                         |
| Display scaling         | Per-monitor DPI aware; crisp at 100%–200% scaling.                                                                                                                                                                                                                                                    |
| Reliability             | Saves are atomic. A refused or failed open leaves the current graph untouched. An unhandled exception shows an error dialog and offers to save the graph to a recovery file before closing.                                                                                                           |
| Accessibility           | Every command is reachable from the menu bar or toolbar by keyboard. The canvas is focusable; Delete deletes the selected tag (with confirmation), Enter edits it, Esc closes the lens. The canvas exposes its tags to screen readers as a list (name, category, parents) through an automation peer. |
| Strings                 | All user-facing text lives in resource files, in the exact wording this spec and the prototype use (TagStudio's US spellings such as "Favorite" stay).                                                                                                                                                |

## Testing and acceptance criteria

The build is accepted when every automated check below passes and the acceptance scenarios behave as described. The prototype passed all of them; the SDD must specify the test
projects that reproduce them.

### Automated checks

1. **Category parity with TagStudio.** Generate 300 random graphs (3–14 tags; 35% categories; any ordered pair linked with 18% probability, loops included; each tag excludes each
   category with 20% probability). Run TagStudio's own `get_tag_categories` (from `tile_list.py`) once in Python, store the results as JSON fixtures, and assert the C# port gives
   identical groupings for all 300, including the uncategorised group. The prototype matched 300/300.
2. **Domain rules**: one test per rule in *Domain model* (self-parent dropped, single disambiguation, clearing on parent removal and on deletion, exclusions kept on parent removal
   and pruned on deletion, built-ins undeletable, new IDs from 1000, display names).
3. **File format**: round trip preserves every field; each refusal in the table gives its message; each repair happens and is reported; files containing `positions` or `entryCount`
   open and are saved without them; the prototype's `demo-tag-graph.json` opens.
4. **Layout invariants** on the demo graph and on 50 random graphs, for each layout:
    - No two tags closer than 24 px, or 60 px when linked.
    - Force-Directed and Hierarchical: no link curve passes through a tag other than its own ends.
    - Hierarchical on the demo: at most 9 crossings.
    - Same input gives the same output (no randomness, no time dependence).
    - Incremental force-directed run after a rename, an Is Category change, a deletion and an added child: tags outside the affected set move on average ≤ 15 px and at most 40 px.
5. **Fit**: fitted zoom is never below 50%; no tag is under the legend unless the zoom is at 50%.

### Acceptance scenarios (UI)

Run these with Avalonia's headless test platform where possible:

1. Start-up shows "No graph open" and the three buttons; Close and Save are disabled.
2. Load Demo shows 28 tags and 28 relationships, fitted.
3. Adding an alias changes no tag positions; Is Hidden changes only that tag's outline; renaming re-runs the layout without changing the zoom.
4. Selecting a tag near the right edge pans it clear of the sidebar; double-clicking it opens the editor.
5. In the editor, choosing a second disambiguating parent replaces the first; the preview reads "Name (Shorthand)".
6. Right-clicking Jinx offers "Category Lens: Character"; the Series lens reports 10 shown and 1 hidden (Jinx), with Jinx shown faded and carrying the eye-off badge.
7. Editing, then New, asks to discard changes; after Save, New does not ask.
8. Save, Close, then Open restores the same tags and links.
9. Opening a non-tag-graph JSON file shows the refusal message and leaves the current graph unchanged.
10. The wheel zooms around the cursor; Fit returns to the fitted view; zooming out by button goes below 50%.

## Open decisions and the SDD to produce

The author has not settled the choices below. The SDD must recommend one option for each, say why, and mark it "Recommended, awaiting confirmation".

| #   | Decision              | Options                                                                                         | Suggested starting point                                          |
|-----|-----------------------|-------------------------------------------------------------------------------------------------|-------------------------------------------------------------------|
| D1  | Target framework      | .NET 10 (LTS, supported to 14 Nov 2028) or .NET 11 (STS, also to 14 Nov 2028)                   | .NET 10 LTS                                                       |
| D2  | Avalonia version      | 12.x (12.2.0 is the latest stable, 23 Nov 2026)                                                 | Latest 12.x                                                       |
| D3  | MVVM library          | CommunityToolkit.Mvvm or ReactiveUI                                                             | CommunityToolkit.Mvvm                                             |
| D4  | Undo and redo         | Out of version 1, or a command stack for every edit                                             | Out of version 1, but design edits as commands so it can be added |
| D5  | Save As               | Add File → Save As… (Ctrl+Shift+S) or keep Save only                                            | Add it                                                            |
| D6  | Discard prompt        | Discard / Cancel (prototype) or Save / Discard / Cancel                                         | Save / Discard / Cancel                                           |
| D7  | New graph contents    | Empty (prototype) or seeded with TagStudio's built-ins (Archived, Favorite, Meta Tags)          | Empty                                                             |
| D8  | Panning               | Alt+drag and middle-drag only, or also left-drag on empty canvas                                | Also left-drag on empty canvas                                    |
| D9  | Window chrome         | Standard Windows title bar with an in-window menu bar, or a custom title bar like the prototype | Standard title bar                                                |
| D10 | Distribution          | Self-contained single-file .exe, MSIX, or an installer; Native AOT or not                       | Self-contained single-file .exe                                   |
| D11 | Large-graph threshold | The tag count above which the layout switches to approximations                                 | Set from measurements in the SDD                                  |

### The SDD the agent must write

1. **Introduction**: purpose, scope, definitions (tag, link, category, lens, reach), references.
2. **Requirements traceability**: every FR, rule and non-functional requirement in this spec, with the component and the test that covers it.
3. **Architecture**: solution and project structure, dependencies between projects, and the data flow from a user action to a redraw.
4. **Domain design**: types, invariants, the operations that change the graph, and how each rule is enforced.
5. **Layout engine design**: interfaces, each algorithm as specified, the signature and affected-set logic, threading and cancellation, and the large-graph strategy.
6. **Rendering design**: the graph control, hit testing, the geometry helpers, invalidation and performance.
7. **UI design**: views, view models, commands, dialogs, keyboard map, and the state machine for document lifecycle (nothing open → untitled → saved → modified).
8. **Persistence**: the store interface, file format, serialisation, atomic save, validation and repair, and the planned TagStudio database store.
9. **Error handling and logging.**
10. **Testing strategy**: projects, fixtures (including the TagStudio parity fixtures), and how each acceptance scenario runs.
11. **Build, packaging and release.**
12. **Decisions**: D1–D14 with recommendations, plus any new decisions the SDD raises.
13. **Risks and mitigations.**

## Appendix: constants and references

### Constants

| Constant                                            | Value                                                                |
|-----------------------------------------------------|----------------------------------------------------------------------|
| Reserved (built-in) tag IDs                         | 0–998; first user ID 1000                                            |
| Demo built-in IDs                                   | Archived 0 (hidden), Favorite 1, Meta Tags 2 (category)              |
| Node height / minimum width / label padding         | 30 / 50 / 32 px                                                      |
| Category corner radius                              | 5 px                                                                 |
| Minimum gap: unrelated / linked                     | 24 / 60 px                                                           |
| Link bend                                           | min(0.15 × length, 60) px                                            |
| Arrowhead                                           | 11 px long, 0.42 rad half-angle, 1 px gap                            |
| Force spring length factor                          | 0.6                                                                  |
| Repulsion cut-off                                   | 2.5 × spring length                                                  |
| Link / category pull factors                        | 0.4 / 0.25                                                           |
| Centring pull                                       | 0.02 (vertical × max(1, W/H))                                        |
| Fresh run                                           | 300 iterations, temperature 0.08 W, decay 0.985                      |
| Warm run                                            | 40 iterations, temperature 0.01 W, anchor pull 1.0                   |
| Line-clearing margin                                | 12 px                                                                |
| Hierarchical row gap / placeholder width / band cap | 130 / 14 / 60 px                                                     |
| Hierarchical sweeps / swap rounds / clearing rounds | 12 / 30 / 40                                                         |
| Circular                                            | radius ≥ 0.38 × min(W, H); spacing per tag = width + 14; factor 1.15 |
| Zoom: manual / fitted                               | 10%–300% / 50%–300%                                                  |
| Zoom steps: wheel / buttons                         | ×1.08 or ×0.92 / ×1.15 or ×0.85                                      |
| Fit padding / legend margin / legend step           | 32 / 8 px / ×0.95 (20 tries)                                         |
| Sidebar width                                       | 270 px                                                               |
| Toast duration                                      | 3 s                                                                  |

### References

- Prototype: [TagStudio Tag Graph View (mockup)](https://claude.ai/artifact/7LaP3iyYqJX9LFYnP4mJj2), with its source `TagGraphApp.jsx` and the sample file `demo-tag-graph.json`
  (supplied alongside this spec).
- TagStudio source: [TagStudioDev/TagStudio](https://github.com/TagStudioDev/TagStudio). Key files: `src/tagstudio/qt/controllers/tiles/tile_list.py` (categories),
  `src/tagstudio/qt/controllers/edit_tag_panel.py` (tag editor), `src/tagstudio/core/library/alchemy/library.py` (tag rules), `src/tagstudio/core/library/tag_cache.py`
  (inheritance, display names).
- [TagStudio tag documentation](https://docs.tagstud.io/tags/).
- [TagStudio releases](https://github.com/TagStudioDev/TagStudio/releases) (v9.6.4 at the time of writing).
- [Avalonia releases](https://github.com/AvaloniaUI/Avalonia/releases) and [Avalonia (Wikipedia)](<https://en.wikipedia.org/wiki/Avalonia_(software_framework)>) for the current
  stable version.
- [.NET support policy](https://dotnet.microsoft.com/platform/support/policy/dotnet-core).
