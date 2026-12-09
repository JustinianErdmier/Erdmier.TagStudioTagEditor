import {useCallback, useEffect, useMemo, useReducer, useRef, useState} from 'react';

/*
 Tag model (per https://docs.tagstud.io/tags/ and TagStudio's `Tag` SQLAlchemy model):
 id, name, shorthand, aliases[], isCategory, isHidden,
 disambiguationId (int | null), exclusionIds[]

 Parent relationships (TagStudio's `tag_parents` join table):
 { from: child_id, to: parent_id }

 Rules mirrored from TagStudio:
 - A tag may have any number of parents, but at most ONE disambiguation parent
 (`Tag.disambiguation_id`). It must be one of the tag's parents; removing that
 parent, or deleting the parent tag, clears it.
 - Display name = "Name (ParentShorthand)", or "Name (ParentName)" if the parent
 has no shorthand.
 - "Is Hidden" hides the ENTRIES tagged with the tag from searches by default.
 The tag itself is still listed and shown.
 - Built-in tags (IDs 0–999) cannot be deleted, but can be edited.
 - A tag cannot be its own parent. Loops through other tags (A → B → A) are
 permitted; every traversal here tracks visited tags so loops are safe.
 - Categories (TileList.get_tag_categories): a tag shows under every category tag among
 ALL its ancestors, except categories in its own `exclusionIds` (CategoryExclusion).
 A category tag also shows under its own heading unless it excludes itself. A tag with
 no shown category ancestor (and not shown under itself) goes to the uncategorised group.
 Removing a parent does NOT prune exclusions; deleting the category tag does.
 - Colours are deliberately omitted from this mockup for now; every tag is uncoloured.
 */

// ─── Constants (mirrors tagstudio.core.constants) ───
const TAG_ARCHIVED = 0, TAG_FAVORITE = 1, TAG_META = 2;
const RESERVED_TAG_START = 0, RESERVED_TAG_END = 999;
const MIN_ZOOM = 0.1, MAX_ZOOM = 3;
const MIN_FIT_ZOOM = 0.5; // Fit and automatic fits never zoom out past 50%; manual zoom can
const isReserved = id => id >= RESERVED_TAG_START && id < RESERVED_TAG_END;

// Uncoloured tag styling
const TAG_FILL = '#2c2c32', TAG_BORDER = '#55555e', TAG_BORDER_HOVER = '#9a9aa6', TAG_TEXT = '#e4e4e8';
const MATCH_BORDER = '#6b9fd4', INHERITED_BORDER = '#4f7099';
// Line clarity behaviours, always on: faint lines with the focused tag's lines highlighted,
// curved lines, grouping by category and keeping lines clear of tags (force-directed).
const VIEW_OPTS = {
    fadeLines:       true,
    curvedLines:     true,
    groupByCategory: true,
    avoidLines:      true
};
const TAG_GAP = 24, LINKED_GAP = 60; // minimum space between tags (unrelated / linked)
const LENS_RGB = '212,178,106'; // category lens accent (UI highlight only, not a tag colour)

// Is point q inside a node (rounded rectangle centred on c, size d, corner radius cr)? 1px tolerance.
export function insideNode(q, c, d, cr) {
    const hw = d.w / 2 + 1, hh = d.h / 2 + 1, dx = Math.abs(q.x - c.x), dy = Math.abs(q.y - c.y);
    if (dx > hw || dy > hh) return false;
    cr = Math.min(cr + 1, hw, hh);
    if (dx <= hw - cr || dy <= hh - cr) return true;
    const ex = dx - (hw - cr), ey = dy - (hh - cr);
    return ex * ex + ey * ey <= cr * cr;
}

// Parameter t in [lo, hi] where test(at(t)) flips. Default: the last t from lo where test holds
// (leaving a shape); fromEnd: the last t from hi where test fails (entering a shape).
export function crossing(at, test, lo, hi, fromEnd = false) {
    const N = 60;
    let a = lo, b = hi;
    if (!fromEnd) { // scan forward for the first t where test is false
        if (!test(at(lo))) return lo;
        let prev = lo;
        for (let i = 1; i <= N; i++) {
            const t = lo + (hi - lo) * i / N;
            if (!test(at(t))) {
                a = prev;
                b = t;
                break;
            }
            prev = t;
            if (i === N) return hi;
        }
    } else { // scan backward for the first t where test is true (outside the target)
        if (test(at(hi))) return hi;
        let prev = hi;
        for (let i = 1; i <= N; i++) {
            const t = hi - (hi - lo) * i / N;
            if (test(at(t))) {
                a = t;
                b = prev;
                break;
            }
            prev = t;
            if (i === N) return lo;
        }
    }
    for (let k = 0; k < 20; k++) {
        const m = (a + b) / 2;
        if (test(at(m)) === test(at(a))) a = m; else b = m;
    }
    return fromEnd ? a : b;
}

// Distance from a node's centre to its rounded-rectangle outline along unit direction (ux, uy).
export function boundaryDistance(ux, uy, w, h, cr) {
    const hw = w / 2, hh = h / 2;
    cr = Math.min(cr, hw, hh);
    const ax = Math.abs(ux), ay = Math.abs(uy);
    const t = Math.min(ax > 1e-9 ? hw / ax : Infinity, ay > 1e-9 ? hh / ay : Infinity);
    const px = ax * t, py = ay * t;
    if (cr > 0 && px > hw - cr && py > hh - cr) { // ray exits through a rounded corner
        const cx = hw - cr, cy = hh - cr, b = ax * cx + ay * cy;
        return b + Math.sqrt(Math.max(0, b * b - (cx * cx + cy * cy) + cr * cr));
    }
    return t;
}

// ─── Initial sample data ───
const INITIAL_TAGS = [// Built-in tags (match TagStudio's get_default_tags)
    {
        id:               TAG_ARCHIVED,
        name:             'Archived',
        shorthand:        '',
        isCategory:       false,
        isHidden:         true,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          ['Archive']
    }, {
        id:               TAG_FAVORITE,
        name:             'Favorite',
        shorthand:        '',
        isCategory:       false,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          ['Favorited', 'Favorites']
    }, {
        id:               TAG_META,
        name:             'Meta Tags',
        shorthand:        '',
        isCategory:       true,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          ['Meta', 'Meta Tag']
    }, // User tags (IDs start at 1000, as in TagStudio)
    {
        id:               1001,
        name:             'Character',
        shorthand:        '',
        isCategory:       true,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          ['OC', 'Person']
    }, {
        id:               1002,
        name:             'Artist',
        shorthand:        '',
        isCategory:       true,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          ['Creator']
    }, {
        id:               1003,
        name:             'Location',
        shorthand:        'Loc',
        isCategory:       true,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          ['Place']
    }, {
        id:               1004,
        name:             'Series',
        shorthand:        '',
        isCategory:       true,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          ['Franchise']
    }, {
        id:               1005,
        name:             'Medium',
        shorthand:        '',
        isCategory:       true,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          []
    }, {
        id:               1006,
        name:             'Freddy',
        shorthand:        '',
        isCategory:       false,
        isHidden:         false,
        disambiguationId: 1007,
        exclusionIds:     [],
        aliases:          ['Freddy Fazbear']
    }, {
        id:               1007,
        name:             'Five Nights at Freddy\'s',
        shorthand:        'FNAF',
        isCategory:       false,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          []
    }, {
        id:               1008,
        name:             'Horror',
        shorthand:        '',
        isCategory:       false,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          []
    }, {
        id:               1009,
        name:             'Pixel Art',
        shorthand:        '',
        isCategory:       false,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          []
    }, {
        id:               1010,
        name:             'Digital Art',
        shorthand:        '',
        isCategory:       false,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          ['Digital']
    }, {
        id:               1011,
        name:             'Photography',
        shorthand:        'Photo',
        isCategory:       false,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          []
    }, {
        id:               1012,
        name:             'Landscape',
        shorthand:        '',
        isCategory:       false,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          []
    }, {
        id:               1013,
        name:             'Urban',
        shorthand:        '',
        isCategory:       false,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          ['City']
    }, {
        id:               1014,
        name:             'Nature',
        shorthand:        '',
        isCategory:       false,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          ['Outdoors']
    }, {
        id:               1015,
        name:             'Portrait',
        shorthand:        '',
        isCategory:       false,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          []
    }, {
        id:               1016,
        name:             'CyanVoxel',
        shorthand:        'CV',
        isCategory:       false,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          []
    }, {
        id:               1017,
        name:             'Commission',
        shorthand:        '',
        isCategory:       false,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          []
    }, {
        id:               1020,
        name:             'Concept Art',
        shorthand:        '',
        isCategory:       false,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          []
    }, {
        id:               1021,
        name:             'Fan Art',
        shorthand:        '',
        isCategory:       false,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          ['Fanart']
    }, {
        id:               1022,
        name:             'Sci-Fi',
        shorthand:        '',
        isCategory:       false,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          ['Science Fiction']
    }, {
        id:               1023,
        name:             'Fantasy',
        shorthand:        '',
        isCategory:       false,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          []
    }, {
        id:               1024,
        name:             'Anime',
        shorthand:        '',
        isCategory:       false,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          []
    }, {
        id:               1025,
        name:             'Video Game',
        shorthand:        'Game',
        isCategory:       false,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          []
    }, {
        id:               1027,
        name:             'Jinx',
        shorthand:        '',
        isCategory:       false,
        isHidden:         false,
        disambiguationId: 1028,
        exclusionIds:     [1004],
        aliases:          ['Jinxy']
    }, {
        id:               1028,
        name:             'League of Legends',
        shorthand:        'LoL',
        isCategory:       false,
        isHidden:         false,
        disambiguationId: null,
        exclusionIds:     [],
        aliases:          ['League']
    }];

// from = child, to = parent
const INITIAL_EDGES = [{
    from: TAG_ARCHIVED,
    to:   TAG_META
}, {
    from: TAG_FAVORITE,
    to:   TAG_META
}, {
    from: 1006,
    to:   1001
}, {
    from: 1006,
    to:   1007
},   // Freddy -> Character, FNAF (disambiguates: "Freddy (FNAF)")
                       {
                           from: 1007,
                           to:   1004
                       }, {
        from: 1007,
        to:   1025
    }, {
        from: 1008,
        to:   1004
    }, {
        from: 1009,
        to:   1010
    }, {
        from: 1010,
        to:   1005
    }, {
        from: 1011,
        to:   1005
    }, {
        from: 1012,
        to:   1003
    }, {
        from: 1013,
        to:   1003
    }, {
        from: 1014,
        to:   1003
    }, {
        from: 1012,
        to:   1014
    }, {
        from: 1015,
        to:   1001
    }, {
        from: 1016,
        to:   1002
    }, {
        from: 1017,
        to:   1002
    }, {
        from: 1020,
        to:   1010
    }, {
        from: 1021,
        to:   1010
    }, {
        from: 1021,
        to:   1025
    }, {
        from: 1022,
        to:   1004
    }, {
        from: 1023,
        to:   1004
    }, {
        from: 1024,
        to:   1004
    }, {
        from: 1025,
        to:   1004
    }, {
        from: 1027,
        to:   1028
    }, {
        from: 1027,
        to:   1001
    },   // Jinx -> LoL (disambiguates: "Jinx (LoL)"), Character
                       {
                           from: 1028,
                           to:   1004
                       }, {
        from: 1028,
        to:   1023
    }];

// ─── Tag logic ───
export function getDisplayName(tag, allTags) {
    if (tag.disambiguationId == null) return tag.name;
    const parent = allTags.find(t => t.id === tag.disambiguationId);
    if (!parent) return tag.name;
    return `${tag.name} (${parent.shorthand || parent.name})`;
}

// Mirrors TagCache.with_descendants: the given IDs plus every tag that inherits from them,
// directly or through a chain of parents. The visited set makes loops safe.
export function withDescendants(tagIds, edges) {
    const childrenOf = new Map();
    for (const e of edges) {
        if (!childrenOf.has(e.to)) childrenOf.set(e.to, []);
        childrenOf.get(e.to).push(e.from);
    }
    const found = new Set(tagIds), queue = [...found];
    while (queue.length) {
        for (const c of childrenOf.get(queue.pop()) || []) {
            if (!found.has(c)) {
                found.add(c);
                queue.push(c);
            }
        }
    }
    return found;
}

// Verbatim search: name, display name, shorthand or alias contains the query (case-insensitive).
export function matchTags(tags, query, displayNames) {
    const q = query.trim().toLowerCase();
    if (!q) return new Set();
    return new Set(tags.filter(
        t => t.name.toLowerCase().includes(q) || (displayNames[t.id] || '').toLowerCase().includes(q) || t.shorthand && t.shorthand.toLowerCase().includes(q) ||
             t.aliases.some(a => a.toLowerCase().includes(q))).map(t => t.id));
}

export function parentsMap(edges) {
    const m = new Map();
    for (const e of edges) {
        if (!m.has(e.from)) m.set(e.from, []);
        m.get(e.from).push(e.to);
    }
    return m;
}

// The given IDs plus all their ancestors (TagCache.with_ancestors). Loop-safe.
export function withAncestors(tagIds, edges) {
    const pm = parentsMap(edges), found = new Set(tagIds), queue = [...found];
    while (queue.length) {
        for (const p of pm.get(queue.pop()) || []) {
            if (!found.has(p)) {
                found.add(p);
                queue.push(p);
            }
        }
    }
    return found;
}

// Port of TileList.get_tag_categories for one tag.
//   shown:      category IDs the tag appears under
//   optedOut:   category ancestors (or itself) the tag would appear under but excludes
//   uncategorised: true when it lands in the general (no category) group
export function getTagCategories(tag, tagsById, pm) {
    const excl = new Set(tag.exclusionIds || []);
    const shown = new Set(), optedOut = new Set();
    let hasCategoryParent = false, parentIds = pm.get(tag.id) || [], loopCounter = 0;
    while (parentIds.length > 0) {
        loopCounter += 1;
        if (loopCounter >= 1024) break; // same loop cut-off as TagStudio
        const grandparentIds = new Set();
        for (const pid of parentIds) {
            const pt = tagsById.get(pid);
            if (!pt) continue;
            if (pt.isCategory) {
                if (!excl.has(pt.id)) {
                    shown.add(pt.id);
                    hasCategoryParent = true;
                } else {
                    optedOut.add(pt.id);
                }
            }
            for (const gp of pm.get(pt.id) || []) grandparentIds.add(gp);
        }
        parentIds = [...grandparentIds];
    }
    let uncategorised = false;
    if (tag.isCategory && !excl.has(tag.id)) {
        shown.add(tag.id);
    } else {
        if (tag.isCategory) optedOut.add(tag.id);
        if (!hasCategoryParent) uncategorised = true;
    }
    for (const id of shown) optedOut.delete(id);
    return {
        shown,
        optedOut,
        uncategorised
    };
}

// Everything the category lens needs for one category tag.
export function getCategoryLens(categoryId, tags, edges) {
    const tagsById = new Map(tags.map(t => [t.id, t])), pm = parentsMap(edges);
    const reach = withDescendants([categoryId], edges); // tags that inherit from the category (and itself)
    const members = new Set(), optedOut = new Set();
    for (const id of reach) {
        const t = tagsById.get(id);
        if (!t) continue;
        const c = getTagCategories(t, tagsById, pm);
        if (c.shown.has(categoryId)) members.add(id); else if (c.optedOut.has(categoryId)) optedOut.add(id);
    }
    // An edge is lit when it lies on a path from a member up to the category.
    const onPath = new Set([...withAncestors(members, edges)].filter(id => reach.has(id)));
    return {
        categoryId,
        reach,
        members,
        optedOut,
        onPath
    };
}

// ─── Graph file (.json) ───
// { format: "tagstudio-tag-graph", version: 1, savedAt, layout, tags: [...], edges: [{from, to}] }.
// Tag positions are never saved: the graph is always laid out when opened. (Older files that
// contain "positions" still open; the positions are ignored.)
export const FILE_FORMAT = 'tagstudio-tag-graph', FILE_VERSION = 1;

export function serialiseGraph(tags, edges, layout) {
    return JSON.stringify({
                              format:  FILE_FORMAT,
                              version: FILE_VERSION,
                              savedAt: new Date().toISOString(),
                              layout,
                              tags:    tags.map(t => ({
                                  id:               t.id,
                                  name:             t.name,
                                  shorthand:        t.shorthand || '',
                                  aliases:          t.aliases || [],
                                  isCategory:       !!t.isCategory,
                                  isHidden:         !!t.isHidden,
                                  disambiguationId: t.disambiguationId ?? null,
                                  exclusionIds:     t.exclusionIds || []
                              })),
                              edges:   edges.map(e => ({
                                  from: e.from,
                                  to:   e.to
                              }))
                          }, null, 2);
}

// Parse and check a graph file. Throws an Error with a readable message when the file is unusable;
// returns { tags, edges, layout, warnings } with anything inconsistent repaired.
export function parseGraph(text) {
    let raw;
    try { raw = JSON.parse(text); } catch { throw new Error('This file isn\'t valid JSON.'); }
    if (!raw || typeof raw !== 'object' || raw.format !== FILE_FORMAT) throw new Error('This isn\'t a tag graph file (missing "format": "' + FILE_FORMAT + '").');
    if (typeof raw.version !== 'number' || raw.version > FILE_VERSION) throw new Error(`This file was saved by a newer version (${raw.version}) of the tag graph.`);
    if (!Array.isArray(raw.tags)) throw new Error('This file has no tag list.');
    const warnings = [], seen = new Set(), tags = [];
    const str = v => typeof v === 'string' ? v : '';
    for (const t of raw.tags) {
        if (!t || !Number.isInteger(t.id) || t.id < 0) {
            warnings.push('skipped a tag without a valid ID');
            continue;
        }
        if (seen.has(t.id)) throw new Error(`Two tags share the ID ${t.id}.`);
        const name = str(t.name).trim();
        if (!name) {
            warnings.push(`skipped tag ${t.id}, which has no name`);
            continue;
        }
        seen.add(t.id);
        tags.push({
                      id:               t.id,
                      name,
                      shorthand:        str(t.shorthand).trim(),
                      aliases:          Array.isArray(t.aliases) ? t.aliases.map(str).map(a => a.trim()).filter(Boolean) : [],
                      isCategory:       !!t.isCategory,
                      isHidden:         !!t.isHidden,
                      disambiguationId: Number.isInteger(t.disambiguationId) ? t.disambiguationId : null,
                      exclusionIds:     Array.isArray(t.exclusionIds) ? t.exclusionIds.filter(Number.isInteger) : []
                  });
    }
    const edges = [], edgeKeys = new Set();
    for (const e of Array.isArray(raw.edges) ? raw.edges : []) {
        if (!e || !seen.has(e.from) || !seen.has(e.to)) {
            warnings.push('skipped a link to a missing tag');
            continue;
        }
        if (e.from === e.to) {
            warnings.push('skipped a tag set as its own parent');
            continue;
        }
        const k = e.from + '>' + e.to;
        if (edgeKeys.has(k)) continue;
        edgeKeys.add(k);
        edges.push({
                       from: e.from,
                       to:   e.to
                   });
    }
    // Same rules as TagStudio: the disambiguation parent must be one of the tag's parents.
    for (const t of tags) {
        if (t.disambiguationId != null && !edgeKeys.has(t.id + '>' + t.disambiguationId)) {
            t.disambiguationId = null;
            warnings.push(`cleared ${t.name}'s disambiguation (not one of its parents)`);
        }
    }
    const layout = ['Force-Directed', 'Hierarchical', 'Circular'].includes(raw.layout) ? raw.layout : null;
    return {
        tags,
        edges,
        layout,
        warnings: [...new Set(warnings)]
    };
}

// ─── Reducer ───
export function dataReducer(state, action) {
    switch (action.type) {
        case 'ADD_TAG': {
            const id = Math.max(RESERVED_TAG_END, ...state.tags.map(t => t.id)) + 1;
            const {
                      parentIds,
                      ...tagData
                  } = action.payload;
            const parents = (parentIds || []).filter(p => p !== id);
            const disambiguationId = parents.includes(tagData.disambiguationId) ? tagData.disambiguationId : null;
            const exclusionIds = (tagData.exclusionIds || []).map(x => x === '__new__' ? id : x);
            const newTag = {
                id, ...tagData,
                exclusionIds,
                disambiguationId
            };
            return {
                tags:  [...state.tags, newTag],
                edges: [...state.edges, ...parents.map(p => ({
                    from: id,
                    to:   p
                }))]
            };
        }
        case 'UPDATE_TAG': {
            const {
                      id,
                      changes
                  } = action.payload;
            const {
                      parentIds,
                      ...tagChanges
                  } = changes;
            let edges = state.edges;
            let parents = state.edges.filter(e => e.from === id).map(e => e.to);
            if (parentIds !== undefined) {
                parents = parentIds.filter(p => p !== id); // a tag cannot be its own parent
                edges = [...edges.filter(e => e.from !== id), ...parents.map(p => ({
                    from: id,
                    to:   p
                }))];
            }
            const tags = state.tags.map(t => {
                if (t.id !== id) return t;
                const merged = {...t, ...tagChanges};
                if (!parents.includes(merged.disambiguationId)) merged.disambiguationId = null;
                return merged;
            });
            return {
                tags,
                edges
            };
        }
        case 'DELETE_TAG': {
            const id = action.payload;
            if (isReserved(id)) return state;
            return {
                // As in Library.remove_tag: clear disambiguation and category exclusions that point at it.
                tags:  state.tags.filter(t => t.id !== id).map(t => {
                    let n = t;
                    if (n.disambiguationId === id) {
                        n = {
                            ...n,
                            disambiguationId: null
                        };
                    }
                    if ((n.exclusionIds || []).includes(id)) {
                        n = {
                            ...n,
                            exclusionIds: n.exclusionIds.filter(x => x !== id)
                        };
                    }
                    return n;
                }),
                edges: state.edges.filter(e => e.from !== id && e.to !== id)
            };
        }
        case 'LOAD':
            return {
                tags:  action.payload.tags,
                edges: action.payload.edges
            };
        default:
            return state;
    }
}

// ─── Text measurement ───
let _mc = null;

function measureText(text, fontSize = 11) {
    if (!_mc) _mc = document.createElement('canvas');
    const ctx = _mc.getContext('2d');
    ctx.font = `600 ${fontSize}px -apple-system, BlinkMacSystemFont, "Segoe UI", sans-serif`;
    return ctx.measureText(text).width;
}

function getNodeDims(displayName) {
    return {
        w: Math.max(50, measureText(displayName, 11) + 32),
        h: 30
    };
}

// ─── Layouts ───
// opts.groups: Map(tagId -> category IDs it shows under) — pulls tags towards their categories.
// opts.avoidLines: runs longer and pushes tags off lines that pass through them.
export function forceLayout(tags, edges, W, H, dn, opts = {}) {
    const pos = {}, dims = {}, N = tags.length, groups = opts.groups, avoid = !!opts.avoidLines;
    if (!N) {
        return {
            positions: pos,
            dims
        };
    }
    tags.forEach(t => { dims[t.id] = getNodeDims(dn[t.id] || t.name); });
    const step = (2 * Math.PI) / N;
    const init = opts.initial;
    if (init) { // warm start: keep current positions; new tags start beside a placed parent or child
        const placed = id => init[id];
        tags.forEach((t, i) => {
            let p = placed(t.id);
            if (!p) {
                const nb = edges.filter(e => e.from === t.id || e.to === t.id).map(e => placed(e.from === t.id ? e.to : e.from)).find(Boolean);
                p = nb ? {
                    x: nb.x + 40 * Math.cos(i),
                    y: nb.y + 70
                } : {
                    x: W / 2 + 30 * Math.cos(i),
                    y: H / 2 + 30 * Math.sin(i)
                };
            }
            pos[t.id] = {
                x:  p.x,
                y:  p.y,
                vx: 0,
                vy: 0
            };
        });
    } else {
        tags.forEach((t, i) => {
            const a = step * i, r = Math.min(W, H) * 0.35;
            pos[t.id] = {
                x:  W / 2 + r * Math.cos(a),
                y:  H / 2 + r * Math.sin(a),
                vx: 0,
                vy: 0
            };
        });
    }
    const eMap = edges.filter(e => pos[e.from] && pos[e.to]).map(e => ({
        s: e.from,
        t: e.to
    }));
    const linked = new Set(eMap.map(e => e.s + '>' + e.t));
    const aspectPull = Math.max(1, W / H);
    const k = Math.sqrt((W * H) / N) * 0.6;
    let temp = init ? W * 0.01 : W * 0.08; // warm start: small moves only
    const iterations = init ? (avoid ? 40 : 20) : (avoid ? 300 : 150); // warm start: a short re-settle
    // Warm start: tags the edit didn't affect are held near where they are; affected tags (opts.free:
    // new, resized, regrouped or relinked tags and their direct neighbours) move freely.
    const free = opts.free || new Set();
    const anchor = init ? Object.fromEntries(tags.filter(t => init[t.id] && !free.has(t.id)).map(t => [t.id, {
        x: init[t.id].x,
        y: init[t.id].y
    }])) : null;
    for (let it = 0; it < iterations; it++) {
        for (let i = 0; i < N; i++) {
            const a = tags[i];
            pos[a.id].vx = 0;
            pos[a.id].vy = 0;
            // Repulsion fades out beyond 2.5k, so separate groups don't drive each other far apart.
            for (let j = 0; j < N; j++) {
                if (i === j) continue;
                const b = tags[j];
                const dx = pos[a.id].x - pos[b.id].x, dy = pos[a.id].y - pos[b.id].y, d = Math.max(Math.sqrt(dx * dx + dy * dy), 1);
                if (d > k * 2.5) continue;
                const f = (k * k) / d * (1 - d / (k * 2.5));
                pos[a.id].vx += (dx / d) * f;
                pos[a.id].vy += (dy / d) * f;
            }
        }
        for (const e of eMap) {
            const a = pos[e.s], b = pos[e.t];
            if (!a || !b) continue;
            const dx = a.x - b.x, dy = a.y - b.y, d = Math.max(Math.sqrt(dx * dx + dy * dy), 1), f = (d * d) / k, fx = (dx / d) * f * 0.4, fy = (dy / d) * f * 0.4;
            a.vx -= fx;
            a.vy -= fy;
            b.vx += fx;
            b.vy += fy;
        }
        if (groups) {
            for (const t of tags) { // category grouping: a softer spring towards each category the tag shows under
                const a = pos[t.id];
                for (const cid of groups.get(t.id) || []) {
                    const c = pos[cid];
                    if (!c || cid === t.id || linked.has(t.id + '>' + cid)) continue; /* direct parent: link spring already pulls */
                    const dx = c.x - a.x, dy = c.y - a.y, d = Math.max(Math.sqrt(dx * dx + dy * dy), 1), f = (d * d) / k * 0.25;
                    a.vx += (dx / d) * f;
                    a.vy += (dy / d) * f;
                }
            }
        }
        for (const t of tags) {
            const p = pos[t.id];
            const an = anchor && anchor[t.id];
            if (an) {
                p.vx += (an.x - p.x) * 1.0;
                p.vy += (an.y - p.y) * 1.0;
            } // warm start: stay near the current position
            else {
                p.vx += (W / 2 - p.x) * 0.02;
                p.vy += (H / 2 - p.y) * 0.02 * aspectPull;
            } /* centring pull, stronger vertically to match the window's shape */
            const sp = Math.sqrt(p.vx * p.vx + p.vy * p.vy);
            if (sp > temp) {
                p.vx = (p.vx / sp) * temp;
                p.vy = (p.vy / sp) * temp;
            }
            p.x += p.vx;
            p.y += p.vy;
        }
        // Minimum gaps: 24px between unrelated tags; 60px between linked tags, so every line is long
        // enough to read and to carry its arrowhead.
        for (let i = 0; i < N; i++) {
            for (let j = i + 1; j < N; j++) {
                const pa = pos[tags[i].id], pb = pos[tags[j].id], da = dims[tags[i].id], db = dims[tags[j].id];
                const pad = linked.has(tags[i].id + '>' + tags[j].id) || linked.has(tags[j].id + '>' + tags[i].id) ? LINKED_GAP : TAG_GAP;
                const dx = pa.x - pb.x, dy = pa.y - pb.y, ox = (da.w / 2 + db.w / 2 + pad) - Math.abs(dx), oy = (da.h / 2 + db.h / 2 + pad) - Math.abs(dy);
                if (ox > 0 && oy > 0) {
                    if (ox < oy) {
                        const p2 = ox * 0.52, s = dx >= 0 ? 1 : -1;
                        pa.x += s * p2;
                        pb.x -= s * p2;
                    } else {
                        const p2 = oy * 0.52, s = dy >= 0 ? 1 : -1;
                        pa.y += s * p2;
                        pb.y -= s * p2;
                    }
                }
            }
        }
        if (avoid && it > iterations * 0.3) avoidLinesPass(tags, eMap, pos, dims, !!opts.curved);
        // No clamping to the window: squeezing the graph into the canvas packed tags against the
        // edges. The centring pull above keeps it compact, and Fit brings it into view.
        temp *= avoid ? 0.985 : 0.97;
    }
    // Final settle: with every other force off, push overlapping pairs apart in full until every
    // pair keeps its minimum gap (24px unrelated, 60px linked); with line clearing on, alternate
    // with the line check until neither needs to move anything.
    for (let round = 0; round < 40; round++) {
        const pushes = avoid ? avoidLinesPass(tags, eMap, pos, dims, !!opts.curved) : 0;
        for (let pass = 0; pass < 200; pass++) {
            let moved = false;
            for (let i = 0; i < N; i++) {
                for (let j = i + 1; j < N; j++) {
                    const pa = pos[tags[i].id], pb = pos[tags[j].id], da = dims[tags[i].id], db = dims[tags[j].id];
                    const pad = linked.has(tags[i].id + '>' + tags[j].id) || linked.has(tags[j].id + '>' + tags[i].id) ? LINKED_GAP : TAG_GAP;
                    const dx = pa.x - pb.x, dy = pa.y - pb.y, ox = (da.w / 2 + db.w / 2 + pad) - Math.abs(dx), oy = (da.h / 2 + db.h / 2 + pad) - Math.abs(dy);
                    if (ox > 0.01 && oy > 0.01) {
                        moved = true;
                        if (ox < oy) {
                            const s = dx >= 0 ? 1 : -1, h = ox / 2 + 0.01;
                            pa.x += s * h;
                            pb.x -= s * h;
                        } else {
                            const s = dy >= 0 ? 1 : -1, h = oy / 2 + 0.01;
                            pa.y += s * h;
                            pb.y -= s * h;
                        }
                    }
                }
            }
            if (!moved) break;
        }
        if (!pushes) break;
    }
    return {
        positions: pos,
        dims
    };
}

// Shared with drawing: the control point of a link's curve (bends left of child→parent).
export function curveControl(from, to, curved) {
    const dx = to.x - from.x, dy = to.y - from.y, dist = Math.sqrt(dx * dx + dy * dy) || 1;
    const bend = curved ? Math.min(dist * 0.15, 60) : 0;
    return {
        x: (from.x + to.x) / 2 - (dy / dist) * bend,
        y: (from.y + to.y) / 2 + (dx / dist) * bend,
        bend
    };
}

// Point at u ∈ [0,1] along a link as drawn: a smooth curve through `via` waypoints when the
// hierarchical layout routed it through reserved gaps, otherwise the single bent curve.
export function edgePathAt(a, b, via, curved) {
    if (via && via.length) {
        const P = [a, ...via, b], n = P.length - 1;
        return u => { // Catmull-Rom through every point
            const f = Math.min(n - 1e-9, Math.max(0, u * n)), i = Math.floor(f), t = f - i;
            const p0 = P[Math.max(0, i - 1)], p1 = P[i], p2 = P[i + 1], p3 = P[Math.min(n, i + 2)], t2 = t * t, t3 = t2 * t;
            const c = k => 0.5 * (2 * p1[k] + (-p0[k] + p2[k]) * t + (2 * p0[k] - 5 * p1[k] + 4 * p2[k] - p3[k]) * t2 + (-p0[k] + 3 * p1[k] - 3 * p2[k] + p3[k]) * t3);
            return {
                x: c('x'),
                y: c('y')
            };
        };
    }
    const c = curveControl(a, b, curved);
    return u => {
        const m = 1 - u;
        return {
            x: m * m * a.x + 2 * m * u * c.x + u * u * b.x,
            y: m * m * a.y + 2 * m * u * c.y + u * u * b.y
        };
    };
}

// Pushes each tag off any line (between two other tags) that runs through it, and nudges
// that line's ends the other way. Curved lines are checked as drawn (as 6 short segments).
function avoidLinesPass(tags, eMap, pos, dims, curved) {
    const margin = 12, SEG = curved ? 6 : 1;
    let pushes = 0;
    for (const t of tags) {
        const n = pos[t.id], d = dims[t.id];
        for (const e of eMap) {
            if (e.s === t.id || e.t === t.id) continue;
            const a = pos[e.s], b = pos[e.t];
            if (!a || !b) continue;
            const c = curveControl(a, b, curved);
            const at = u => {
                const m = 1 - u;
                return {
                    x: m * m * a.x + 2 * m * u * c.x + u * u * b.x,
                    y: m * m * a.y + 2 * m * u * c.y + u * u * b.y
                };
            };
            for (let i = 0; i < SEG; i++) {
                const p0 = at(i / SEG), p1 = at((i + 1) / SEG);
                const sx = p1.x - p0.x, sy = p1.y - p0.y, len2 = sx * sx + sy * sy;
                if (len2 < 1) continue;
                const u = Math.max(0, Math.min(1, ((n.x - p0.x) * sx + (n.y - p0.y) * sy) / len2));
                const qx = p0.x + u * sx, qy = p0.y + u * sy, dx = n.x - qx, dy = n.y - qy;
                const ox = d.w / 2 + margin - Math.abs(dx), oy = d.h / 2 + margin - Math.abs(dy);
                if (ox <= 0 || oy <= 0) continue;
                let len = Math.sqrt(dx * dx + dy * dy), ux = dx / len, uy = dy / len;
                if (len < 0.5) {
                    const sl = Math.sqrt(len2);
                    ux = -sy / sl;
                    uy = sx / sl;
                } // on the line: move sideways
                const m = Math.min(ox, oy) * 0.5;
                n.x += ux * m;
                n.y += uy * m;
                a.x -= ux * m * 0.2;
                a.y -= uy * m * 0.2;
                b.x -= ux * m * 0.2;
                b.y -= uy * m * 0.2;
                pushes++;
                break; // one push per line per pass
            }
        }
    }
    return pushes;
}

// Depth = longest chain of parents above a tag. Edges that would close a loop
// (pointing back to a tag already on the current path) are skipped, so loops terminate.
export function computeDepths(tags, edges) {
    const childrenOf = {}, hasParent = new Set();
    edges.forEach(e => {
        (childrenOf[e.to] ||= []).push(e.from);
        hasParent.add(e.from);
    });
    const depths = {}, onPath = new Set();

    function visit(id, d) {
        if (onPath.has(id)) return;
        if (depths[id] !== undefined && depths[id] >= d) return;
        depths[id] = d;
        onPath.add(id);
        (childrenOf[id] || []).forEach(c => visit(c, d + 1));
        onPath.delete(id);
    }

    tags.filter(t => !hasParent.has(t.id)).forEach(r => visit(r.id, 0));
    // Tags reachable only through a loop have no parent-free ancestor; start them at the top.
    tags.forEach(t => { if (depths[t.id] === undefined) visit(t.id, 0); });
    return depths;
}

// Hierarchical (layered) layout. Parents sit above children, one row per depth.
//  1. Rows ordered to reduce crossings (barycentre sweeps: each tag moves towards the average
//     position of the tags it links to in the rows above and below).
//  2. Each tag placed as close as possible to that average, keeping the 24px minimum gap.
//  3. Tags nudged sideways off any (curved) line that passes through them.
export function hierLayout(tags, edges, W, H, dn, opts = {}) {
    const dims = {};
    tags.forEach(t => { dims[t.id] = getNodeDims(dn[t.id] || t.name); });
    const N = tags.length, positions = {};
    if (!N) {
        return {
            positions,
            dims
        };
    }
    const depths = computeDepths(tags, edges);
    const md = Math.max(0, ...Object.values(depths));
    const rows = Array.from({length: md + 1}, () => []);
    tags.forEach(t => rows[depths[t.id]].push(t.id));
    const ids = new Set(tags.map(t => t.id)), nbrs = new Map(tags.map(t => [t.id, []]));
    // A line that skips rows gets a narrow placeholder in each row it crosses, so the row ordering
    // reserves a gap for it to pass through instead of running through a tag.
    const link = (p, q) => {
        nbrs.get(p).push(q);
        nbrs.get(q).push(p);
    };
    for (const e of edges) {
        if (!ids.has(e.from) || !ids.has(e.to) || e.from === e.to) continue;
        const d0 = depths[e.from], d1 = depths[e.to], step = d1 > d0 ? 1 : -1;
        if (Math.abs(d1 - d0) <= 1) {
            link(e.from, e.to);
            continue;
        }
        let prev = e.from;
        for (let d = d0 + step; d !== d1; d += step) {
            const v = `v:${e.from}:${e.to}:${d}`;
            depths[v] = d;
            dims[v] = {
                w: 14,
                h: 30
            };
            nbrs.set(v, []);
            rows[d].push(v);
            link(prev, v);
            prev = v;
        }
        link(prev, e.to);
    }
    const allIds = rows.flat();
    const ROW_GAP = 130, GAP = TAG_GAP; // rows far enough apart for curves and arrowheads
    const x = {};

    // Pack a row in its current order, each tag as near its target as the gap allows.
    const placeRow = (row, target, keepCentre = true) => {
        if (!row.length) return;
        const want = row.map(id => target(id));
        const xs = [];
        for (let i = 0; i < row.length; i++) {
            const min = i ? xs[i - 1] + dims[row[i - 1]].w / 2 + GAP + dims[row[i]].w / 2 : -Infinity;
            xs.push(Math.max(want[i], min));
        }
        for (let i = row.length - 2; i >= 0; i--) {
            const max = xs[i + 1] - dims[row[i + 1]].w / 2 - GAP - dims[row[i]].w / 2;
            xs[i] = Math.min(xs[i], max);
        }
        // Shift the whole row so it sits, on average, where its tags want to be.
        let shift = 0;
        if (keepCentre) {
            for (let i = 0; i < row.length; i++) shift += want[i] - xs[i];
            shift /= row.length;
        }
        row.forEach((id, i) => { x[id] = xs[i] + shift; });
    };
    const bary = (id, fallback, rowSel) => {
        const ns = nbrs.get(id).filter(n => rowSel(depths[n]) && x[n] !== undefined);
        return ns.length ? ns.reduce((s, n) => s + x[n], 0) / ns.length : fallback;
    };

    // Initial order: as given; then alternate downward and upward sweeps.
    rows.forEach(r => placeRow(r, () => 0));
    rows.forEach(r => {
        let cx = 0;
        r.forEach(id => {
            x[id] = cx + dims[id].w / 2;
            cx += dims[id].w + GAP;
        });
        const off = cx / 2;
        r.forEach(id => x[id] -= off);
    });
    for (let sweep = 0; sweep < 12; sweep++) {
        const down = sweep % 2 === 0;
        const order = down ? rows.map((_, i) => i) : rows.map((_, i) => md - i);
        for (const d of order) {
            const row = rows[d];
            const key = new Map(row.map(id => [id, bary(id, x[id], dd => down ? dd < d : dd > d)]));
            row.sort((p, q) => key.get(p) - key.get(q));
            placeRow(row, id => key.get(id));
        }
    }
    // Transpose: swap neighbours in a row whenever that lowers the number of crossings between it
    // and the rows directly above and below (all links run between adjacent rows now).
    const crossBetween = (upper, lower) => {
        const pos = new Map(lower.map((id, i) => [id, i])), segs = [];
        upper.forEach((id, i) => { for (const n of nbrs.get(id)) if (pos.has(n)) segs.push([i, pos.get(n)]); });
        let c = 0;
        for (let i = 0; i < segs.length; i++) for (let j = i + 1; j < segs.length; j++) if ((segs[i][0] - segs[j][0]) * (segs[i][1] - segs[j][1]) < 0) c++;
        return c;
    };
    const rowCross = d => (d > 0 ? crossBetween(rows[d - 1], rows[d]) : 0) + (d < md ? crossBetween(rows[d], rows[d + 1]) : 0);
    for (let round = 0, improved = true; improved && round < 30; round++) {
        improved = false;
        for (let d = 0; d <= md; d++) {
            const row = rows[d];
            for (let i = 0; i + 1 < row.length; i++) {
                const before = rowCross(d);
                [row[i], row[i + 1]] = [row[i + 1], row[i]];
                if (rowCross(d) < before) improved = true; else [row[i], row[i + 1]] = [row[i + 1], row[i]];
            }
        }
    }
    // Final placement: average of neighbours in both directions.
    for (let pass = 0; pass < 4; pass++) for (const row of rows) placeRow(row, id => bary(id, x[id], dd => true));

    // Close up empty vertical bands: any stretch of x that no tag in any row occupies is shrunk to
    // 60px, so separate groups sit side by side instead of drifting apart.
    {
        const spans = allIds.map(id => [x[id] - dims[id].w / 2, x[id] + dims[id].w / 2]).sort((p, q) => p[0] - q[0]);
        const cuts = [];
        let reach = spans[0][1];
        for (const [l, r] of spans.slice(1)) {
            if (l - reach > 60) cuts.push([reach, l - reach - 60]);
            reach = Math.max(reach, r);
        }
        for (const id of allIds) {
            let sh = 0;
            for (const [at, by] of cuts) if (x[id] > at) sh += by;
            x[id] -= sh;
        }
        const mid = (Math.min(...tags.map(t => x[t.id] - dims[t.id].w / 2)) + Math.max(...tags.map(t => x[t.id] + dims[t.id].w / 2))) / 2;
        for (const id of allIds) x[id] -= mid;
    }
    rows.forEach((row, d) => row.forEach(id => {
        positions[id] = {
            x: W / 2 + x[id],
            y: H / 2 + (d - md / 2) * ROW_GAP
        };
    }));
    const isReal = id => ids.has(id);
    const chains = new Map(); // "from>to" -> placeholder ids, child side first
    for (const id of allIds) {
        if (typeof id === 'string') {
            const [, f, t, d] = id.split(':');
            const k = f + '>' + t;
            (chains.get(k) || chains.set(k, []).get(k)).push([Number(d), id]);
        }
    }
    for (const [k, list] of chains) {
        const [f, t] = k.split('>').map(Number);
        const down = depths[t] > depths[f];
        list.sort((p, q) => down ? p[0] - q[0] : q[0] - p[0]);
        chains.set(k, list.map(([, id]) => id));
    }
    const viaOf = e => (chains.get(e.from + '>' + e.to) || []).map(id => positions[id]);

    // Keep lines clear of tags: slide a tag sideways (staying in its row) off any curve through
    // it, then re-pack that row so the minimum gap still holds.
    const curved = opts.curved !== false;
    const eMap = edges.filter(e => positions[e.from] && positions[e.to] && e.from !== e.to);
    for (let round = 0; round < 40; round++) {
        let pushes = 0;
        for (const t of tags) {
            const n = positions[t.id], dd = dims[t.id];
            for (const e of eMap) {
                if (e.from === t.id || e.to === t.id) continue;
                const a = positions[e.from], b = positions[e.to], at = edgePathAt(a, b, viaOf(e), curved);
                for (let i = 1; i < 48; i++) {
                    const q = at(i / 48);
                    if (Math.abs(q.x - n.x) < dd.w / 2 + 12 && Math.abs(q.y - n.y) < dd.h / 2 + 12) {
                        const dir = n.x >= q.x ? 1 : -1;
                        n.x = q.x + dir * (dd.w / 2 + 14);
                        pushes++;
                        break;
                    }
                }
            }
        }
        // Re-pack without re-centring, so tags stay where the clearing step moved them.
        for (const row of rows) {
            row.sort((p, q) => positions[p].x - positions[q].x);
            const cur = new Map(row.map(id => [id, positions[id].x]));
            placeRow(row, id => cur.get(id), false);
            row.forEach(id => { positions[id].x = x[id]; });
        }
        if (!pushes) break;
    }
    const routes = {};
    for (const e of edges) {
        const via = viaOf(e);
        if (via.length) {
            routes[e.from + '>' + e.to] = via.map(p => ({
                x: p.x,
                y: p.y
            }));
        }
    }
    for (const id of Object.keys(positions)) {
        if (!isReal(isNaN(id) ? id : Number(id))) {
            delete positions[id];
            delete dims[id];
        }
    }
    return {
        positions,
        dims,
        routes
    };
}

function circLayout(tags, edges, W, H, dn) {
    const dims = {};
    tags.forEach(t => {dims[t.id] = getNodeDims(dn[t.id] || t.name);});
    const positions = {}, N = tags.length;
    if (!N) {
        return {
            positions,
            dims
        };
    }
    const cx = W / 2, cy = H / 2, perimeter = tags.reduce((s, t) => s + dims[t.id].w + 14, 0), r = Math.max(Math.min(W, H) * 0.38, perimeter * 1.15 / (2 * Math.PI)); // ring sized
                                                                                                                                                                      // so pills
                                                                                                                                                                      // don't
                                                                                                                                                                      // overlap;
                                                                                                                                                                      // Fit zooms
                                                                                                                                                                      // it into
                                                                                                                                                                      // view
    let acc = 0;
    tags.forEach(t => {
        const share = (dims[t.id].w + 14) / perimeter, a = 2 * Math.PI * (acc + share / 2) - Math.PI / 2;
        acc += share;
        positions[t.id] = {
            x: cx + r * Math.cos(a),
            y: cy + r * Math.sin(a)
        };
    }); // arc share ∝ pill width
    return {
        positions,
        dims
    };
}

// ─── Toasts ───
function Toasts({
                    items,
                    dismiss
                }) {
    return <div style={{
        position:      'fixed',
        top:           46,
        right:         12,
        zIndex:        999,
        display:       'flex',
        flexDirection: 'column',
        gap:           6
    }}>{items.map(t => <div key={t.id}
                            onClick={() => dismiss(t.id)}
                            style={{
                                background:   t.type === 'error' ? '#4a1a1a' : t.type === 'warn' ? '#4a3a1a' : '#1a3a2a',
                                border:       `1px solid ${t.type === 'error' ? '#7a2020' : t.type === 'warn' ? '#7a6020' : '#2a6a3a'}`,
                                color:        t.type === 'error' ? '#f0a0a0' : t.type === 'warn' ? '#f0d080' : '#a0f0b0',
                                padding:      '8px 14px',
                                borderRadius: 6,
                                fontSize:     12,
                                cursor:       'pointer',
                                boxShadow:    '0 4px 16px rgba(0,0,0,0.4)',
                                maxWidth:     280,
                                animation:    'fadeIn 0.2s ease'
                            }}>{t.message}</div>)}</div>;
}

// Small uncoloured tag chip used in lists
function Chip({
                  children,
                  onClick,
                  title
              }) {
    return <span onClick={onClick}
                 title={title}
                 style={{
                     background:   TAG_FILL,
                     border:       `1px solid ${TAG_BORDER}`,
                     borderRadius: 10,
                     padding:      '2px 9px',
                     fontSize:     11,
                     fontWeight:   600,
                     color:        TAG_TEXT,
                     cursor:       onClick ? 'pointer' : 'default',
                     display:      'inline-flex',
                     alignItems:   'center'
                 }}>{children}</span>;
}

function EyeIcon({
                     off,
                     size = 14
                 }) {
    return <svg width={size}
                height={size}
                viewBox="0 0 24 24"
                fill="none"
                stroke="currentColor"
                strokeWidth="2"
                strokeLinecap="round"
                strokeLinejoin="round"
                aria-hidden="true">
        <path d="M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12z" />
        <circle cx="12"
                cy="12"
                r="3" />
        {off && <line x1="3"
                      y1="3"
                      x2="21"
                      y2="21" />}
    </svg>;
}

// ─── Tag Form Modal ───
function TagFormModal({
                          tag,
                          allTags,
                          edges,
                          onSave,
                          onCancel,
                          title,
                          initialParentId
                      }) {
    const [name, setName] = useState(tag?.name || '');
    const [shorthand, setShorthand] = useState(tag?.shorthand || '');
    const [isCategory, setIsCategory] = useState(tag?.isCategory || false);
    const [isHidden, setIsHidden] = useState(tag?.isHidden || false);
    const [aliasText, setAliasText] = useState((tag?.aliases || []).join(', '));
    const [parentIds, setParentIds] = useState(() => {
        if (tag) return edges.filter(e => e.from === tag.id).map(e => e.to);
        return initialParentId != null ? [initialParentId] : [];
    });
    const [disambiguationId, setDisambiguationId] = useState(tag?.disambiguationId ?? null);
    const [exclusionIds, setExclusionIds] = useState(() => new Set(tag?.exclusionIds || []));

    // Category Visibility rows, as EditTagPanel._set_categories builds them: this tag itself when
    // "Is Category" is ticked, then every category among the chosen parents and their ancestors,
    // sorted by name. (TagStudio can't show the self row for a brand-new tag yet; that's a known
    // bug in TagStudio, so the mockup shows it either way.)
    const categoryRows = useMemo(() => {
        const selfId = tag ? tag.id : '__new__';
        const rows = [];
        if (isCategory) {
            rows.push({
                          id:     selfId,
                          label:  name.trim() || 'This tag',
                          isSelf: true
                      });
        }
        const anc = withAncestors(parentIds, edges);
        const cats = allTags.filter(t => anc.has(t.id) && t.isCategory && t.id !== selfId);
        cats.sort((a, b) => a.name.toLowerCase().localeCompare(b.name.toLowerCase()));
        for (const c of cats) {
            rows.push({
                          id:     c.id,
                          label:  getDisplayName(c, allTags),
                          isSelf: false
                      });
        }
        return rows;
    }, [tag, isCategory, name, parentIds, edges, allTags]);
    const toggleExclusion = id => setExclusionIds(prev => {
        const n = new Set(prev);
        if (n.has(id)) n.delete(id); else n.add(id);
        return n;
    });
    const [parentSearch, setParentSearch] = useState('');

    // Only the tag itself is excluded from the parent chooser, as in TagStudio's EditTagPanel.
    const availableParents = useMemo(() => {
        const q = parentSearch.toLowerCase();
        return allTags.filter(t => (!tag || t.id !== tag.id) && !parentIds.includes(t.id))
                      .filter(
                          t => !q || t.name.toLowerCase().includes(q) || t.shorthand && t.shorthand.toLowerCase().includes(q) || t.aliases.some(a => a.toLowerCase().includes(q)));
    }, [allTags, tag, parentIds, parentSearch]);

    const handleSubmit = () => {
        if (!name.trim()) return;
        onSave({
                   name:             name.trim(),
                   shorthand:        shorthand.trim(),
                   isCategory,
                   isHidden,
                   aliases:          aliasText.split(',').map(s => s.trim()).filter(Boolean),
                   parentIds,
                   disambiguationId: parentIds.includes(disambiguationId) ? disambiguationId : null, // TagStudio saves the panel's whole exclusion set; stale entries for
                                                                                                     // categories no longer
                   // inherited are kept (they only go when that category tag is deleted).
                   // A new tag has no ID yet, so its own "__new__" self-exclusion is mapped on save.
                   exclusionIds: [...exclusionIds]
               });
    };
    // Same toggle behaviour as EditTagPanel._toggle_disam_id: selecting one parent replaces any other.
    const toggleDisambiguation = pid => setDisambiguationId(cur => cur === pid ? null : pid);
    const removeParent = pid => {
        setParentIds(prev => prev.filter(p => p !== pid));
        setDisambiguationId(cur => cur === pid ? null : cur);
    };

    const previewName = useMemo(() => getDisplayName({
                                                         name,
                                                         disambiguationId
                                                     }, allTags), [name, disambiguationId, allTags]);

    const inp = {
        background:   '#28282e',
        border:       '1px solid #3a3a40',
        borderRadius: 4,
        color:        '#d4d4d8',
        padding:      '6px 10px',
        fontSize:     12,
        outline:      'none',
        width:        '100%',
        boxSizing:    'border-box'
    };
    const lbl = {
        fontSize:      10,
        fontWeight:    700,
        textTransform: 'uppercase',
        letterSpacing: 0.8,
        color:         '#6b6b72',
        marginBottom:  4,
        display:       'block'
    };
    const help = {
        fontSize:  10,
        color:     '#5a5a62',
        marginTop: 3
    };

    return <div style={{
        position:       'fixed',
        inset:          0,
        background:     'rgba(0,0,0,0.6)',
        display:        'flex',
        alignItems:     'center',
        justifyContent: 'center',
        zIndex:         500
    }}
                onClick={onCancel}>
        <div onClick={e => e.stopPropagation()}
             style={{
                 background:   '#1f1f23',
                 border:       '1px solid #2a2a2e',
                 borderRadius: 8,
                 width:        400,
                 maxHeight:    '85vh',
                 overflow:     'auto',
                 boxShadow:    '0 16px 48px rgba(0,0,0,0.6)'
             }}>
            <div style={{
                padding:        '12px 16px',
                borderBottom:   '1px solid #2a2a2e',
                display:        'flex',
                alignItems:     'center',
                justifyContent: 'space-between'
            }}>
                <span style={{
                    fontWeight: 600,
                    fontSize:   14,
                    color:      '#eee'
                }}>{title}</span>
                <button onClick={onCancel}
                        style={{
                            background: 'none',
                            border:     'none',
                            color:      '#6b6b72',
                            fontSize:   18,
                            cursor:     'pointer',
                            lineHeight: 1,
                            padding:    0
                        }}>×
                </button>
            </div>
            <div style={{
                padding:       16,
                display:       'flex',
                flexDirection: 'column',
                gap:           14
            }}>
                <div><label style={lbl}>Name</label><input value={name}
                                                           onChange={e => setName(e.target.value)}
                                                           placeholder="Full tag name…"
                                                           style={inp}
                                                           autoFocus />
                    <div style={help}>The base name of the tag. Does not have to be unique.</div>
                </div>
                <div><label style={lbl}>Shorthand</label><input value={shorthand}
                                                                onChange={e => setShorthand(e.target.value)}
                                                                placeholder="Optional short name…"
                                                                style={inp} />
                    <div style={help}>Abbreviation used when space is limited, for disambiguation labels, and for search.</div>
                </div>
                <div><label style={lbl}>Aliases</label><input value={aliasText}
                                                              onChange={e => setAliasText(e.target.value)}
                                                              placeholder="Comma-separated alternate names…"
                                                              style={inp} />
                    <div style={help}>Alternate names that are searchable alongside the tag name and shorthand.</div>
                </div>
                <div style={{
                    display:       'flex',
                    flexDirection: 'column',
                    gap:           6
                }}>
                    <label style={{
                        display:    'flex',
                        alignItems: 'center',
                        gap:        6,
                        fontSize:   12,
                        color:      '#b0b0b8',
                        cursor:     'pointer'
                    }}><input type="checkbox"
                              checked={isCategory}
                              onChange={e => setIsCategory(e.target.checked)}
                              style={{accentColor: '#5a80b0'}} />Is Category</label>
                    <label style={{
                        display:    'flex',
                        alignItems: 'center',
                        gap:        6,
                        fontSize:   12,
                        color:      '#b0b0b8',
                        cursor:     'pointer'
                    }}><input type="checkbox"
                              checked={isHidden}
                              onChange={e => setIsHidden(e.target.checked)}
                              style={{accentColor: '#5a80b0'}} />Is Hidden</label>
                    <div style={{
                        ...help,
                        marginTop: 0
                    }}>Hidden: files with this tag are left out of searches unless "Show Hidden Entries" is on. The tag itself stays visible.
                    </div>
                </div>
                <div>
                    <label style={lbl}>Parent Tags</label>
                    {parentIds.length > 0 && <div style={{
                        display:       'flex',
                        flexDirection: 'column',
                        gap:           4,
                        marginBottom:  6
                    }}>
                        {parentIds.map(pid => {
                            const pt = allTags.find(t => t.id === pid);
                            if (!pt) return null;
                            const on = disambiguationId === pid;
                            return <div key={pid}
                                        style={{
                                            display:      'flex',
                                            alignItems:   'center',
                                            gap:          6,
                                            background:   '#28282e',
                                            border:       '1px solid #3a3a40',
                                            borderRadius: 5,
                                            padding:      '4px 8px'
                                        }}>
                                <span style={{
                                    fontSize: 12,
                                    color:    '#d4d4d8',
                                    flex:     1
                                }}>{pt.name}{pt.shorthand ? ` (${pt.shorthand})` : ''}</span>
                                <label title="Use this parent tag for disambiguation (only one parent can be used)"
                                       style={{
                                           display:    'flex',
                                           alignItems: 'center',
                                           gap:        3,
                                           fontSize:   10,
                                           color:      on ? '#a0c8f0' : '#5a5a62',
                                           cursor:     'pointer',
                                           flexShrink: 0
                                       }}>
                                    <input type="radio"
                                           name="disambiguation"
                                           checked={on}
                                           onChange={() => {}}
                                           onClick={() => toggleDisambiguation(pid)}
                                           style={{
                                               accentColor: '#5a80b0',
                                               width:       12,
                                               height:      12
                                           }} />Disambiguate</label>
                                <span onClick={() => removeParent(pid)}
                                      style={{
                                          cursor:     'pointer',
                                          color:      '#6b6b72',
                                          fontSize:   14,
                                          lineHeight: 1,
                                          marginLeft: 2
                                      }}>×</span>
                            </div>;
                        })}
                        <div style={{
                            ...help,
                            marginTop: 0
                        }}>Only one parent can disambiguate. Click the selected one again to clear it.
                        </div>
                    </div>}
                    <input value={parentSearch}
                           onChange={e => setParentSearch(e.target.value)}
                           placeholder="Search to add parent…"
                           style={inp} />
                    {parentSearch && <div style={{
                        maxHeight:    120,
                        overflowY:    'auto',
                        background:   '#28282e',
                        border:       '1px solid #3a3a40',
                        borderRadius: 4,
                        marginTop:    4
                    }}>
                        {availableParents.slice(0, 8).map(t => <div key={t.id}
                                                                    onClick={() => {
                                                                        setParentIds(prev => [...prev, t.id]);
                                                                        setParentSearch('');
                                                                    }}
                                                                    style={{
                                                                        padding:  '5px 10px',
                                                                        fontSize: 12,
                                                                        cursor:   'pointer',
                                                                        color:    '#d4d4d8'
                                                                    }}
                                                                    onMouseEnter={e => e.currentTarget.style.background = '#3a3a40'}
                                                                    onMouseLeave={e => e.currentTarget.style.background = 'transparent'}>
                            {t.name}{t.shorthand ? ` (${t.shorthand})` : ''}</div>)}
                        {availableParents.length === 0 && <div style={{
                            padding:   '8px 10px',
                            fontSize:  11,
                            color:     '#5a5a62',
                            fontStyle: 'italic'
                        }}>No matches</div>}
                    </div>}
                </div>
                <div>
                    <label style={{
                        ...lbl,
                        marginBottom: 0
                    }}>Category Visibility</label>
                    <div style={{
                        fontSize:     10,
                        color:        '#6b6b72',
                        marginBottom: 6
                    }}>Inherited from parent tags
                    </div>
                    {categoryRows.length === 0 ? <div style={{
                        fontSize:  11,
                        color:     '#5a5a62',
                        fontStyle: 'italic'
                    }}>No categories. This tag appears in the general (uncategorised) group.</div> : <div style={{
                        display:       'flex',
                        flexDirection: 'column',
                        gap:           4
                    }}>
                         {categoryRows.map(r => {
                             const shown = !exclusionIds.has(r.id);
                             return <div key={r.id}
                                         style={{
                                             display:    'flex',
                                             alignItems: 'center',
                                             gap:        8
                                         }}>
                                 <button type="button"
                                         onClick={() => toggleExclusion(r.id)}
                                         title="Show tag in this category"
                                         aria-pressed={shown}
                                         style={{
                                             width:          26,
                                             height:         22,
                                             borderRadius:   4,
                                             border:         '1px solid #3a3a40',
                                             background:     shown ? '#2f3a4a' : '#28282e',
                                             color:          shown ? '#a0c8f0' : '#5a5a62',
                                             cursor:         'pointer',
                                             padding:        0,
                                             display:        'flex',
                                             alignItems:     'center',
                                             justifyContent: 'center'
                                         }}>
                                     <EyeIcon off={!shown} />
                                 </button>
                                 <span style={{opacity: shown ? 1 : 0.5}}><Chip>{r.label}{r.isSelf ? ' (this tag)' : ''}</Chip></span>
                             </div>;
                         })}
                         <div style={{
                             ...help,
                             marginTop: 2
                         }}>Hide a category to stop showing the tag under it while keeping the parent tag. Categories only affect how tags are grouped, not searches.
                         </div>
                     </div>}
                </div>
                {disambiguationId != null && parentIds.includes(disambiguationId) && <div style={{
                    background:   '#28282e',
                    border:       '1px solid #3a3a40',
                    borderRadius: 5,
                    padding:      '8px 10px'
                }}>
                    <div style={{
                        fontSize:      10,
                        color:         '#6b6b72',
                        marginBottom:  4,
                        fontWeight:    700,
                        textTransform: 'uppercase',
                        letterSpacing: 0.8
                    }}>Display Name Preview
                    </div>
                    <Chip>{previewName}</Chip>
                </div>}
            </div>
            <div style={{
                padding:        '12px 16px',
                borderTop:      '1px solid #2a2a2e',
                display:        'flex',
                justifyContent: 'flex-end',
                gap:            8
            }}>
                <button onClick={onCancel}
                        style={{
                            background:   '#28282e',
                            color:        '#8b8b92',
                            border:       '1px solid #3a3a40',
                            borderRadius: 4,
                            padding:      '6px 14px',
                            fontSize:     12,
                            cursor:       'pointer'
                        }}>Cancel
                </button>
                <button onClick={handleSubmit}
                        disabled={!name.trim()}
                        style={{
                            background:   name.trim() ? '#2d6b3f' : '#222',
                            color:        name.trim() ? '#c0e8c8' : '#555',
                            border:       `1px solid ${name.trim() ? '#3a8a50' : '#333'}`,
                            borderRadius: 4,
                            padding:      '6px 14px',
                            fontSize:     12,
                            fontWeight:   600,
                            cursor:       name.trim() ? 'pointer' : 'not-allowed'
                        }}>{tag ? 'Save Changes' : 'Create Tag'}</button>
            </div>
        </div>
    </div>;
}

function ConfirmModal({
                          message,
                          detail,
                          confirmLabel,
                          danger,
                          onConfirm,
                          onCancel
                      }) {
    return <div style={{
        position:       'fixed',
        inset:          0,
        background:     'rgba(0,0,0,0.6)',
        display:        'flex',
        alignItems:     'center',
        justifyContent: 'center',
        zIndex:         500
    }}
                onClick={onCancel}>
        <div onClick={e => e.stopPropagation()}
             style={{
                 background:   '#1f1f23',
                 border:       '1px solid #2a2a2e',
                 borderRadius: 8,
                 width:        340,
                 boxShadow:    '0 16px 48px rgba(0,0,0,0.6)',
                 padding:      20
             }}>
            <div style={{
                fontWeight:   600,
                fontSize:     14,
                color:        '#eee',
                marginBottom: 8
            }}>{message}</div>
            {detail && <div style={{
                fontSize:     12,
                color:        '#8b8b92',
                marginBottom: 16,
                lineHeight:   1.5
            }}>{detail}</div>}
            <div style={{
                display:        'flex',
                justifyContent: 'flex-end',
                gap:            8
            }}>
                <button onClick={onCancel}
                        style={{
                            background:   '#28282e',
                            color:        '#8b8b92',
                            border:       '1px solid #3a3a40',
                            borderRadius: 4,
                            padding:      '6px 14px',
                            fontSize:     12,
                            cursor:       'pointer'
                        }}>Cancel
                </button>
                <button onClick={onConfirm}
                        style={{
                            background:   danger ? '#6a2020' : '#2d6b3f',
                            color:        danger ? '#f0a0a0' : '#c0e8c8',
                            border:       `1px solid ${danger ? '#8a3030' : '#3a8a50'}`,
                            borderRadius: 4,
                            padding:      '6px 14px',
                            fontSize:     12,
                            fontWeight:   600,
                            cursor:       'pointer'
                        }}>{confirmLabel}</button>
            </div>
        </div>
    </div>;
}

// ════════════════════════════════════════
// Main
// ════════════════════════════════════════
export default function TagGraphApp() {
    const [data, rawDispatch] = useReducer(dataReducer, {
        tags:  [],
        edges: []
    }); // opens blank
    const [fileName, setFileName] = useState(null); // name of the open/saved file, if any
    const [docOpen, setDocOpen] = useState(false);   // false = start screen (nothing open); true after New / Open / Load Demo
    const [dirty, setDirty] = useState(false);       // unsaved changes since the last open/save/new
    const [fileMenuOpen, setFileMenuOpen] = useState(false);
    const fileInputRef = useRef(null), downloadsRef = useRef(undefined);
    const dispatch = useCallback(action => {
        rawDispatch(action);
        if (action.type !== 'LOAD') setDirty(true);
    }, []);
    const canvasRef = useRef(null), containerRef = useRef(null);
    const [selectedTag, setSelectedTag] = useState(null);
    const [hoveredTag, setHoveredTag] = useState(null);
    const [searchQuery, setSearchQuery] = useState('');
    const [includeChildren, setIncludeChildren] = useState(false);
    const [lensId, setLensId] = useState(null); // category tag ID for the category lens
    const [layoutAlgo, setLayoutAlgo] = useState('Force-Directed');
    const [zoom, setZoom] = useState(1);
    const [pan, setPan] = useState({
                                       x: 0,
                                       y: 0
                                   });
    const [isPanning, setIsPanning] = useState(false);
    const [panStart, setPanStart] = useState({
                                                 x: 0,
                                                 y: 0
                                             });
    const [contextMenu, setContextMenu] = useState(null);
    const [canvasSize, setCanvasSize] = useState({
                                                     w: 900,
                                                     h: 620
                                                 });
    const [modal, setModal] = useState(null);
    const [toasts, setToasts] = useState([]);
    const [layoutKey, setLayoutKey] = useState(0);
    // Line clarity options (all on by default). The last two only shape the force-directed layout.
    const viewOpts = VIEW_OPTS;

    const toast = useCallback((msg, type = 'success') => {
        const id = Date.now() + Math.random();
        setToasts(p => [...p, {
            id,
            message: msg,
            type
        }]);
        setTimeout(() => setToasts(p => p.filter(t => t.id !== id)), 3000);
    }, []);
    const dismissToast = useCallback(id => setToasts(p => p.filter(t => t.id !== id)), []);

    const tags = data.tags, edges = data.edges;
    const displayNames = useMemo(() => {
        const dn = {};
        tags.forEach(t => { dn[t.id] = getDisplayName(t, tags); });
        return dn;
    }, [tags]);
    const isDisambEdge = useCallback(e => tags.find(t => t.id === e.from)?.disambiguationId === e.to, [tags]);

    const tagsById = useMemo(() => new Map(tags.map(t => [t.id, t])), [tags]);
    const pm = useMemo(() => parentsMap(edges), [edges]);
    const dims = useMemo(() => {
        const d = {};
        tags.forEach(t => { d[t.id] = getNodeDims(displayNames[t.id] || t.name); });
        return d;
    }, [tags, displayNames]);
    const posRef = useRef({});

    // What the current layout depends on. The layout is recalculated whenever this changes:
    //  - every layout: which tags exist, the parent links, and each tag's drawn width (its display
    //    name — name, or its disambiguation parent's shorthand/name);
    //  - force-directed only (it groups by category): the categories each tag shows under, which
    //    change with Is Category, category visibility and parents.
    // Edits that change none of these (aliases, Is Hidden, …) leave the layout alone.
    const layoutSignature = useMemo(() => {
        const ids = tags.map(t => t.id).sort((p, q) => p - q);
        const parts = [ids.map(id => id + ':' + Math.round(dims[id].w)).join(','), edges.map(e => e.from + '>' + e.to).sort().join(',')];
        if (layoutAlgo === 'Force-Directed' && viewOpts.groupByCategory) {
            parts.push(ids.map(id => id + '@' + [...getTagCategories(tagsById.get(id), tagsById, pm).shown].sort((p, q) => p - q).join('+')).join(','));
        }
        return parts.join('|');
    }, [tags, edges, dims, layoutAlgo, tagsById, pm]);

    // Fresh layout (and Fit) on: opening a file or the demo, switching layout, clicking the active
    // layout button, resizing the window, or adding the first tag. After an edit the layout is
    // recalculated starting from the current positions (force-directed), so only what changed moves
    // much, and the zoom/pan stay where they are.
    const lastFreshKeyRef = useRef(null), tagSigRef = useRef(new Map());
    const fullLayout = useMemo(() => {
        const freshKey = `${layoutAlgo}|${layoutKey}|${canvasSize.w}x${canvasSize.h}`;
        const fresh = freshKey !== lastFreshKeyRef.current || !Object.keys(posRef.current).length;
        lastFreshKeyRef.current = freshKey;
        // Which tags this change affects: new tags, and tags whose width, links or categories changed —
        // plus their direct neighbours, so the area around an edit can rearrange.
        const sig = new Map(tags.map(t => [t.id, [Math.round(dims[t.id].w), (pm.get(t.id) || []).slice().sort().join('+'),
                                                  edges.filter(e => e.to === t.id).map(e => e.from).sort().join('+'),
                                                  viewOpts.groupByCategory ? [...getTagCategories(t, tagsById, pm).shown].sort().join('+') : ''].join('|')]));
        const free = new Set();
        for (const [id, v] of sig) if (tagSigRef.current.get(id) !== v) free.add(id);
        for (const id of [...free]) {
            for (const e of edges) {
                if (e.from === id) free.add(e.to);
                if (e.to === id) free.add(e.from);
            }
        }
        // (A deleted tag's former neighbours lose a link, so their signature changes and they're freed too.)
        tagSigRef.current = sig;
        let result;
        if (layoutAlgo === 'Hierarchical') {
            result = hierLayout(tags, edges, canvasSize.w, canvasSize.h, displayNames, {curved: viewOpts.curvedLines});
        } else if (layoutAlgo === 'Circular') {
            result = circLayout(tags, edges, canvasSize.w, canvasSize.h, displayNames);
        } else {
            let groups = null;
            if (viewOpts.groupByCategory) {
                groups = new Map();
                for (const t of tags) groups.set(t.id, [...getTagCategories(t, tagsById, pm).shown]);
            }
            result = forceLayout(tags, edges, canvasSize.w, canvasSize.h, displayNames, {
                groups,
                avoidLines: viewOpts.avoidLines,
                curved:     viewOpts.curvedLines,
                initial:    fresh ? null : posRef.current,
                free
            });
        }
        return {
            ...result,
            fresh
        };
    }, [canvasSize, layoutAlgo, layoutKey, layoutSignature]); // eslint-disable-line react-hooks/exhaustive-deps

    const legendRef = useRef(null);
    const viewRef = useRef({
                               zoom: 1,
                               pan:  {
                                   x: 0,
                                   y: 0
                               }
                           });
    viewRef.current = {
        zoom,
        pan
    };
    const sidebarOpenRef = useRef(false);
    sidebarOpenRef.current = !!selectedTag;

    // Fit: zoom and pan so every tag is in view.
    // Leaves room for the details sidebar when it is open.
    const fitView = useCallback(onlyIds => {
        const positions = posRef.current;
        let minX = Infinity, minY = Infinity, maxX = -Infinity, maxY = -Infinity;
        for (const [id, p] of Object.entries(positions)) {
            const nd = dims[id];
            if (!nd) continue;
            if (onlyIds && !onlyIds.has(Number(id))) continue;
            minX = Math.min(minX, p.x - nd.w / 2);
            maxX = Math.max(maxX, p.x + nd.w / 2);
            minY = Math.min(minY, p.y - nd.h / 2 - 12);
            maxY = Math.max(maxY, p.y + nd.h / 2); // -12: category ◆ marker
        }
        if (!isFinite(minX)) {
            setZoom(1);
            setPan({
                       x: 0,
                       y: 0
                   });
            return;
        }
        const pad = 32, availW = canvasSize.w - (sidebarOpenRef.current ? 270 : 0), availH = canvasSize.h;
        const bw = Math.max(1, maxX - minX), bh = Math.max(1, maxY - minY);
        let z = Math.max(MIN_FIT_ZOOM, Math.min(MAX_ZOOM, (availW - pad * 2) / bw, (availH - pad * 2) / bh));
        const panFor = zz => ({
            x: (availW - bw * zz) / 2 - minX * zz,
            y: (availH - bh * zz) / 2 - minY * zz
        });
        // Keep tags out from under the legend: zoom out a little at a time until none overlap it.
        const lg = legendRef.current, cont = containerRef.current;
        if (lg && cont) {
            const lr = lg.getBoundingClientRect(), cr = cont.getBoundingClientRect();
            const L = {
                x0: lr.left - cr.left - 8,
                y0: lr.top - cr.top - 8,
                x1: lr.right - cr.left + 8,
                y1: lr.bottom - cr.top + 8
            };
            for (let tries = 0; tries < 20 && z > MIN_FIT_ZOOM; tries++) {
                const pn = panFor(z);
                const hit = Object.entries(positions).some(([id, p]) => {
                    const nd = dims[id];
                    if (!nd || onlyIds && !onlyIds.has(Number(id))) return false;
                    const sx0 = (p.x - nd.w / 2) * z + pn.x, sx1 = (p.x + nd.w / 2) * z + pn.x, sy0 = (p.y - nd.h / 2) * z + pn.y, sy1 = (p.y + nd.h / 2) * z + pn.y;
                    return sx1 > L.x0 && sx0 < L.x1 && sy1 > L.y0 && sy0 < L.y1;
                });
                if (!hit) break;
                z = Math.max(MIN_FIT_ZOOM, z * 0.95);
            }
        }
        setZoom(z);
        setPan(panFor(z));
    }, [dims, canvasSize]);

    // Apply each computed layout; fit the view only for a fresh layout.
    const routesRef = useRef({}), layoutPosRef = useRef({});
    useEffect(() => {
        posRef.current = {};
        layoutPosRef.current = {};
        for (const [k, v] of Object.entries(fullLayout.positions)) {
            posRef.current[k] = {
                x: v.x,
                y: v.y
            };
            layoutPosRef.current[k] = {
                x: v.x,
                y: v.y
            };
        }
        routesRef.current = fullLayout.routes || {};
        if (fullLayout.fresh) fitView();
    }, [fullLayout]); // eslint-disable-line react-hooks/exhaustive-deps

    // Search: verbatim matches, plus (optionally) every tag that inherits from a match.
    const directMatches = useMemo(() => matchTags(tags, searchQuery, displayNames), [tags, searchQuery, displayNames]);
    const highlightedIds = useMemo(() => includeChildren ? withDescendants(directMatches, edges) : directMatches, [includeChildren, directMatches, edges]);
    const inheritedCount = highlightedIds.size - directMatches.size;

    const lens = useMemo(() => lensId != null && tagsById.has(lensId) ? getCategoryLens(lensId, tags, edges) : null, [lensId, tags, edges, tagsById]);
    const categoriesOf = useCallback(t => getTagCategories(t, tagsById, pm), [tagsById, pm]);
    // When the sidebar opens over the selected tag, slide the view so the tag stays visible.
    useEffect(() => {
        if (!selectedTag) return;
        const p = posRef.current[selectedTag.id], d = dims[selectedTag.id];
        if (!p || !d) return;
        const {
                  zoom: z,
                  pan:  pn
              } = viewRef.current;
        const right = (p.x + d.w / 2) * z + pn.x, limit = canvasSize.w - 270 - 24;
        if (right > limit) {
            setPan({
                       x: pn.x - (right - limit),
                       y: pn.y
                   });
        }
    }, [selectedTag?.id]); // eslint-disable-line react-hooks/exhaustive-deps
    // Opening a lens frames the category and everything that inherits from it (left of the sidebar).
    useEffect(() => { if (lens) fitView(lens.reach); }, [lensId]); // eslint-disable-line react-hooks/exhaustive-deps
    useEffect(() => { if (lensId != null && !tagsById.get(lensId)?.isCategory) setLensId(null); }, [lensId, tagsById]);
    useEffect(() => {
        const onKey = e => { if (e.key === 'Escape') setLensId(null); };
        window.addEventListener('keydown', onKey);
        return () => window.removeEventListener('keydown', onKey);
    }, []);

    const connectedTo = useCallback(tid => {
        if (tid == null) return new Set();
        const ids = new Set([tid]);
        edges.forEach(e => {
            if (e.from === tid) ids.add(e.to);
            if (e.to === tid) ids.add(e.from);
        });
        return ids;
    }, [edges]);
    const connSel = useMemo(() => connectedTo(selectedTag?.id), [selectedTag, connectedTo]);
    const connHov = useMemo(() => connectedTo(hoveredTag), [hoveredTag, connectedTo]);

    // ─── Draw ───
    const draw = useCallback(() => {
        const canvas = canvasRef.current;
        if (!canvas) return;
        const ctx = canvas.getContext('2d');
        const dpr = window.devicePixelRatio || 1;
        canvas.width = canvasSize.w * dpr;
        canvas.height = canvasSize.h * dpr;
        ctx.scale(dpr, dpr);
        ctx.fillStyle = '#1a1a1e';
        ctx.fillRect(0, 0, canvasSize.w, canvasSize.h);
        ctx.save();
        ctx.translate(pan.x, pan.y);
        ctx.scale(zoom, zoom);
        const gs = 40;
        ctx.strokeStyle = 'rgba(255,255,255,0.025)';
        ctx.lineWidth = 0.5 / zoom;
        for (let x = -canvasSize.w; x < canvasSize.w * 2; x += gs) {
            ctx.beginPath();
            ctx.moveTo(x, -canvasSize.h);
            ctx.lineTo(x, canvasSize.h * 2);
            ctx.stroke();
        }
        for (let y = -canvasSize.h; y < canvasSize.h * 2; y += gs) {
            ctx.beginPath();
            ctx.moveTo(-canvasSize.w, y);
            ctx.lineTo(canvasSize.w * 2, y);
            ctx.stroke();
        }
        const positions = posRef.current;
        const isSrch = searchQuery.trim().length > 0;

        const L = lens; // category lens (takes over dimming while active)

        // Edges
        for (const edge of edges) {
            const from = positions[edge.from], to = positions[edge.to];
            if (!from || !to) continue;
            const isSelE = selectedTag && (edge.from === selectedTag.id || edge.to === selectedTag.id);
            const isHovE = hoveredTag != null && (edge.from === hoveredTag || edge.to === hoveredTag);
            const isHiE = isSrch && highlightedIds.has(edge.from) && highlightedIds.has(edge.to);
            const fade = viewOpts.fadeLines, focusing = selectedTag || hoveredTag != null;
            let al = fade ? 0.08 : 0.12, lw = 1.2, col = '160,160,180';
            if (L) {
                const inReach = L.reach.has(edge.from) && L.reach.has(edge.to);
                if (inReach && L.onPath.has(edge.from)) {
                    al = 0.7;
                    lw = 1.8;
                    col = LENS_RGB;
                } else if (inReach) {
                    al = 0.2;
                    col = LENS_RGB;
                } else {
                    al = 0.03;
                }
                if (isHovE && al < 0.45) {
                    al = 0.45;
                    col = '180,180,210';
                }
            } else if (isSelE) {
                al = fade ? 0.9 : 0.65;
                lw = 2;
                col = '130,180,255';
            } else if (isHovE) {
                al = fade ? 0.8 : 0.45;
                lw = 1.8;
                col = '180,180,210';
            } else if (isSrch && isHiE) {
                al = 0.4;
                col = '130,170,230';
            } else if (isSrch) al = 0.04; else if (fade && focusing) al = 0.03; // fade: only the focused tag's lines stand out
            if (isDisambEdge(edge) && al > 0.08) ctx.setLineDash([6 / zoom, 3 / zoom]);
            ctx.strokeStyle = `rgba(${col},${al})`;
            ctx.lineWidth = lw / zoom;
            const ldx = to.x - from.x, ldy = to.y - from.y, ldist = Math.sqrt(ldx * ldx + ldy * ldy);
            if (ldist < 1) {
                ctx.setLineDash([]);
                continue;
            }
            // Curved lines bend to the left of child→parent, so lines sharing a tag fan apart and
            // A→B / B→A in a loop stay separate.
            const ctrl = curveControl(from, to, viewOpts.curvedLines);
            const lp = layoutPosRef.current, rf = lp[edge.from], rt = lp[edge.to];
            const via = routesRef.current[edge.from + '>' + edge.to];
            const routed = via && rf && rt && Math.hypot(rf.x - from.x, rf.y - from.y) < 0.5 && Math.hypot(rt.x - to.x, rt.y - to.y) < 0.5; // drop the route once either end moves
            const at = edgePathAt(from, to, routed ? via : null, viewOpts.curvedLines), bend = routed ? 1 : ctrl.bend;
            // Find where the line actually leaves the child's outline and meets the parent's outline,
            // so the line runs edge to edge and the arrowhead sits on the line itself.
            const fd = dims[edge.from], td = dims[edge.to], ft = tagsById.get(edge.from), tt = tagsById.get(edge.to);
            if (!fd || !td) {
                ctx.setLineDash([]);
                continue;
            }
            const inFrom = q => insideNode(q, from, fd, ft && ft.isCategory ? 5 : fd.h / 2);
            const inTo = q => insideNode(q, to, td, tt && tt.isCategory ? 5 : td.h / 2);
            const tStart = crossing(at, inFrom, 0, 1), tEnd = crossing(at, q => !inTo(q), 0, 1, true);
            if (tEnd <= tStart) {
                ctx.setLineDash([]);
                continue;
            } // tags overlap: nothing to draw
            const tip = at(tEnd), showArrow = al > 0.05, aL = 11, aA = 0.42;
            // Arrow base: walk back along the line until we're an arrow-length from the tip.
            let tBase = tEnd;
            if (showArrow) {
                for (let t = tEnd; t > tStart; t -= 0.004) {
                    const q = at(t);
                    if (Math.hypot(q.x - tip.x, q.y - tip.y) >= aL) {
                        tBase = t;
                        break;
                    }
                    tBase = tStart;
                }
            }
            const lineEnd = showArrow ? tBase + (tEnd - tBase) * 0.3 : tEnd; // tuck the line under the arrowhead
            ctx.beginPath();
            const steps = routed ? 28 * (via.length + 1) : bend ? 28 : 1;
            for (let i = 0; i <= steps; i++) {
                const q = at(tStart + (lineEnd - tStart) * (i / steps));
                if (i === 0) ctx.moveTo(q.x, q.y); else ctx.lineTo(q.x, q.y);
            }
            ctx.stroke();
            ctx.setLineDash([]);
            if (showArrow) {
                const base = at(tBase), ang = Math.atan2(tip.y - base.y, tip.x - base.x);
                ctx.fillStyle = `rgba(${col},${Math.min(1, al * 1.2)})`;
                ctx.beginPath();
                ctx.moveTo(tip.x, tip.y);
                ctx.lineTo(tip.x - aL * Math.cos(ang - aA), tip.y - aL * Math.sin(ang - aA));
                ctx.lineTo(tip.x - aL * Math.cos(ang + aA), tip.y - aL * Math.sin(ang + aA));
                ctx.closePath();
                ctx.fill();
            }
        }

        function pill(cx, cy, w, h, cr) {
            cr = Math.min(cr, h / 2, w / 2);
            const l = cx - w / 2, t = cy - h / 2, r = cx + w / 2, b = cy + h / 2;
            ctx.moveTo(l + cr, t);
            ctx.lineTo(r - cr, t);
            ctx.quadraticCurveTo(r, t, r, t + cr);
            ctx.lineTo(r, b - cr);
            ctx.quadraticCurveTo(r, b, r - cr, b);
            ctx.lineTo(l + cr, b);
            ctx.quadraticCurveTo(l, b, l, b - cr);
            ctx.lineTo(l, t + cr);
            ctx.quadraticCurveTo(l, t, l + cr, t);
            ctx.closePath();
        }

        function eyeOff(x, y, r) { // small "hidden from this category" badge
            ctx.fillStyle = '#1f1f23';
            ctx.strokeStyle = `rgb(${LENS_RGB})`;
            ctx.lineWidth = 1.2;
            ctx.beginPath();
            ctx.arc(x, y, r, 0, Math.PI * 2);
            ctx.fill();
            ctx.stroke();
            ctx.beginPath();
            ctx.ellipse(x, y, r * 0.6, r * 0.34, 0, 0, Math.PI * 2);
            ctx.stroke();
            ctx.beginPath();
            ctx.arc(x, y, r * 0.16, 0, Math.PI * 2);
            ctx.fillStyle = `rgb(${LENS_RGB})`;
            ctx.fill();
            ctx.beginPath();
            ctx.moveTo(x - r * 0.55, y - r * 0.55);
            ctx.lineTo(x + r * 0.55, y + r * 0.55);
            ctx.stroke();
        }

        // Nodes (all uncoloured)
        for (const tag of tags) {
            const pos = positions[tag.id], d = dims[tag.id];
            if (!pos || !d) continue;
            const {
                      w: nw,
                      h: nh
                  } = d, isSel = selectedTag && selectedTag.id === tag.id, isHov = hoveredTag === tag.id;
            const isDirect = isSrch && directMatches.has(tag.id), isHi = isSrch && highlightedIds.has(tag.id), isCon = connSel.has(tag.id) || connHov.has(tag.id);
            const isLensCat = L && L.categoryId === tag.id, isMember = L && L.members.has(tag.id), isOptOut = L && L.optedOut.has(tag.id);
            let alpha;
            if (L) {
                alpha = isMember || isLensCat ? 1 : isOptOut ? 0.55 : L.reach.has(tag.id) ? 0.3 : 0.12;
            } else {
                alpha = (isSrch && !isHi) || (selectedTag && !isCon && !isSel) ? 0.15 : 1;
            }
            const isDim = alpha < 0.5;
            ctx.save();
            ctx.globalAlpha = alpha;
            if ((isSel || isHov) && !isDim) {
                const gr = Math.max(nw, nh);
                const glow = ctx.createRadialGradient(pos.x, pos.y, gr * 0.3, pos.x, pos.y, gr * 1.3);
                glow.addColorStop(0, 'rgba(140,170,220,0.22)');
                glow.addColorStop(1, 'rgba(140,170,220,0)');
                ctx.fillStyle = glow;
                ctx.beginPath();
                ctx.arc(pos.x, pos.y, gr * 1.3, 0, Math.PI * 2);
                ctx.fill();
            }
            const cr = tag.isCategory ? 5 : nh / 2;
            ctx.fillStyle = TAG_FILL;
            ctx.beginPath();
            pill(pos.x, pos.y, nw, nh, cr);
            ctx.fill();
            ctx.strokeStyle =
                isSel ? '#ffffff' : isLensCat || isMember ? `rgb(${LENS_RGB})` : isDirect ? MATCH_BORDER : isHi ? INHERITED_BORDER : isHov ? TAG_BORDER_HOVER : TAG_BORDER;
            ctx.lineWidth = (isSel ? 2.5 : isLensCat ? 3 : isMember || isDirect || isHi ? 2 : tag.isCategory ? 2 : 1.2) / zoom;
            if (tag.isHidden) ctx.setLineDash([4 / zoom, 3 / zoom]);
            ctx.beginPath();
            pill(pos.x, pos.y, nw, nh, cr);
            ctx.stroke();
            ctx.setLineDash([]);
            const dN = displayNames[tag.id] || tag.name, fs = 11; // scales with zoom so labels always fit their pills
            ctx.font = `600 ${fs}px -apple-system, BlinkMacSystemFont, "Segoe UI", sans-serif`;
            ctx.textAlign = 'center';
            ctx.textBaseline = 'middle';
            ctx.fillStyle = TAG_TEXT;
            ctx.fillText(dN, pos.x, pos.y + 0.5);
            if (tag.isCategory) {
                const is2 = 5;
                ctx.fillStyle = 'rgba(255,255,255,0.6)';
                ctx.font = `${is2 * 2}px sans-serif`;
                ctx.fillText('◆', pos.x, pos.y - nh / 2 - is2 * 1.5);
            }
            if (isOptOut) {
                ctx.globalAlpha = 1;
                eyeOff(pos.x + nw / 2 - 2, pos.y - nh / 2 + 2, 8);
            }
            ctx.restore();
        }
        ctx.restore();
    }, [tags, edges, dims, displayNames, selectedTag, hoveredTag, searchQuery, directMatches, highlightedIds, connSel, connHov, zoom, pan, canvasSize, isDisambEdge, lens,
        viewOpts.fadeLines, viewOpts.curvedLines, tagsById]);

    useEffect(() => draw(), [draw]);
    const animRef = useRef(null);
    const requestDraw = useCallback(() => {
        if (animRef.current) return;
        animRef.current = requestAnimationFrame(() => {
            draw();
            animRef.current = null;
        });
    }, [draw]);

    // ─── Mouse ───
    const getTagAt = useCallback((cx, cy) => {
        const canvas = canvasRef.current;
        if (!canvas) return null;
        const rect = canvas.getBoundingClientRect(), mx = (cx - rect.left - pan.x) / zoom, my = (cy - rect.top - pan.y) / zoom, positions = posRef.current;
        for (let i = tags.length - 1; i >= 0; i--) {
            const tag = tags[i], pos = positions[tag.id], d = dims[tag.id];
            if (!pos || !d) continue;
            if (Math.abs(mx - pos.x) <= d.w / 2 + 2 && Math.abs(my - pos.y) <= d.h / 2 + 2) return tag;
        }
        return null;
    }, [tags, dims, zoom, pan]);

    const handleMouseDown = useCallback(e => {
        setContextMenu(null);
        if (e.button === 1 || e.button === 0 && e.altKey) {
            setIsPanning(true);
            setPanStart({
                            x: e.clientX - pan.x,
                            y: e.clientY - pan.y
                        });
            e.preventDefault();
        } else if (e.button === 0) {
            if (e.detail >= 2 && selectedTag && !getTagAt(e.clientX, e.clientY)) return; // 2nd press of a double-click after the view slid
            const tag = getTagAt(e.clientX, e.clientY);
            setSelectedTag(tag);
        }
    }, [pan, zoom, getTagAt, selectedTag]);

    const handleMouseMove = useCallback(e => {
        if (isPanning) {
            setPan({
                       x: e.clientX - panStart.x,
                       y: e.clientY - panStart.y
                   });
        } else {
            const tag = getTagAt(e.clientX, e.clientY);
            setHoveredTag(tag ? tag.id : null);
            if (canvasRef.current) canvasRef.current.style.cursor = tag ? 'pointer' : 'default';
        }
    }, [isPanning, panStart, getTagAt]);

    const handleMouseUp = useCallback(() => setIsPanning(false), []);
    // Zoom keeping the point (sx, sy) on screen fixed: the cursor for the wheel, the centre for the buttons.
    const zoomAt = useCallback((factor, sx, sy) => {
        const {
                  zoom: z,
                  pan:  p
              } = viewRef.current;
        const nz = Math.max(MIN_ZOOM, Math.min(MAX_ZOOM, z * factor));
        if (nz === z) return;
        const np = {
            x: sx - (sx - p.x) * (nz / z),
            y: sy - (sy - p.y) * (nz / z)
        };
        viewRef.current = {
            zoom: nz,
            pan:  np
        };
        setZoom(nz);
        setPan(np);
    }, []);
    const zoomAtCentre = useCallback(factor => zoomAt(factor, (canvasSize.w - (selectedTag ? 270 : 0)) / 2, canvasSize.h / 2), [zoomAt, canvasSize, selectedTag]);
    const handleWheel = useCallback(e => {
        const rect = canvasRef.current.getBoundingClientRect();
        zoomAt(e.deltaY > 0 ? 0.92 : 1.08, e.clientX - rect.left, e.clientY - rect.top);
    }, [zoomAt]);
    const handleCtx = useCallback(e => {
        e.preventDefault();
        const tag = getTagAt(e.clientX, e.clientY);
        if (tag) {
            setSelectedTag(tag);
            const rect = canvasRef.current.getBoundingClientRect();
            setContextMenu({
                               x: Math.min(e.clientX - rect.left, rect.width - 180),
                               y: Math.min(e.clientY - rect.top, rect.height - 300),
                               tag
                           });
        }
    }, [getTagAt]);
    // Falls back to the tag the first click selected, in case the view slid aside for the sidebar.
    const handleDblClick = useCallback(e => {
        const tag = getTagAt(e.clientX, e.clientY) || selectedTag;
        if (tag) {
            setSelectedTag(tag);
            setModal({
                         type: 'edit',
                         tag
                     });
        }
    }, [getTagAt, selectedTag]);

    useEffect(() => {
        const c = containerRef.current;
        if (!c) return;
        const ro = new ResizeObserver(entries => {
            for (const ent of entries) {
                setCanvasSize({
                                  w: Math.max(400, ent.contentRect.width),
                                  h: Math.max(300, ent.contentRect.height - 44)
                              });
            }
        });
        ro.observe(c);
        return () => ro.disconnect();
    }, []);

    const selected = selectedTag ? tags.find(t => t.id === selectedTag.id) || null : null;
    const parentTags = useMemo(() => {
        if (!selected) return [];
        return edges.filter(e => e.from === selected.id).map(e => tags.find(tg => tg.id === e.to)).filter(Boolean);
    }, [selected, tags, edges]);
    const childTags = useMemo(() => {
        if (!selected) return [];
        return edges.filter(e => e.to === selected.id).map(e => tags.find(t => t.id === e.from)).filter(Boolean);
    }, [selected, tags, edges]);

    // ─── File: New / Open / Save / Load demo ───
    useEffect(() => {
        let live = true;
        (async () => {
            try {
                const d = window.claude?.use ? await window.claude.use('downloads') : null;
                if (live) downloadsRef.current = d;
            } catch { if (live) downloadsRef.current = null; }
        })();
        return () => { live = false; };
    }, []);

    const resetView = useCallback(() => {
        setSelectedTag(null);
        setHoveredTag(null);
        setLensId(null);
        setSearchQuery('');
        setContextMenu(null);
    }, []);
    const loadGraph = useCallback((g, name) => {
        resetView();
        if (g.layout) setLayoutAlgo(g.layout);
        rawDispatch({
                        type:    'LOAD',
                        payload: {
                            tags:  g.tags,
                            edges: g.edges
                        }
                    });
        setLayoutKey(k => k + 1); // fresh layout (or the saved positions) and fit
        setFileName(name);
        setDirty(false);
        setDocOpen(true);
    }, [resetView]);

    // Run an action that would replace the graph, asking first when there are unsaved changes.
    const guardUnsaved = useCallback((label, action) => {
        if (!dirty || !tags.length) {
            action();
            return;
        }
        setModal({
                     type: 'discard',
                     label,
                     action
                 });
    }, [dirty, tags.length]);

    const closeGraph = useCallback(() => guardUnsaved('close this graph', () => {
        loadGraph({
                      tags:  [],
                      edges: []
                  }, null);
        setDocOpen(false);
        toast('Closed');
    }), [guardUnsaved, loadGraph, toast]);
    const newGraph = useCallback(() => guardUnsaved('start a new, empty graph', () => {
        loadGraph({
                      tags:  [],
                      edges: []
                  }, null);
        toast('New empty graph');
    }), [guardUnsaved, loadGraph, toast]);
    const loadDemo = useCallback(() => guardUnsaved('load the demo graph', () => {
        loadGraph({
                      tags:  INITIAL_TAGS.map(t => ({...t})),
                      edges: INITIAL_EDGES.map(e => ({...e}))
                  }, null);
        toast('Loaded the demo graph');
    }), [guardUnsaved, loadGraph, toast]);
    const openFile = useCallback(() => guardUnsaved('open another file', () => fileInputRef.current?.click()), [guardUnsaved]);
    const onFileChosen = useCallback(e => {
        const file = e.target.files && e.target.files[0];
        e.target.value = '';
        if (!file) return;
        const reader = new FileReader();
        reader.onerror = () => toast(`Couldn't read "${file.name}".`, 'error');
        reader.onload = () => {
            try {
                const g = parseGraph(String(reader.result));
                loadGraph(g, file.name);
                toast(`Opened "${file.name}" (${g.tags.length} tags)`);
                if (g.warnings.length) toast(`Fixed while opening: ${g.warnings.join('; ')}`, 'warn');
            } catch (err) { toast(`Couldn't open "${file.name}": ${err.message}`, 'error'); }
        };
        reader.readAsText(file);
    }, [loadGraph, toast]);

    const saveFile = useCallback(async () => {
        const name = fileName && /\.json$/i.test(fileName) ? fileName : 'tag-graph.json';
        const json = serialiseGraph(tags, edges, layoutAlgo);
        try {
            const dl = downloadsRef.current;
            if (dl) {
                await dl.save({
                                  filename: name,
                                  data:     new Blob([json], {type: 'application/json'})
                              });
            } else { // not published (e.g. a local preview): ordinary browser download
                const url = URL.createObjectURL(new Blob([json], {type: 'application/json'}));
                const a = document.createElement('a');
                a.href = url;
                a.download = name;
                document.body.appendChild(a);
                a.click();
                a.remove();
                setTimeout(() => URL.revokeObjectURL(url), 2000);
            }
            setFileName(name);
            setDirty(false);
            toast(`Saved "${name}"`);
        } catch (err) { toast(err && /cancel|declin|denied|abort/i.test(String(err.code || err.message)) ? 'Save cancelled' : `Couldn't save: ${err?.message || err}`, 'error'); }
    }, [fileName, tags, edges, layoutAlgo, toast]);

    useEffect(() => {
        const onKey = e => {
            if (!(e.ctrlKey || e.metaKey) || modal) return;
            const k = e.key.toLowerCase();
            if (k === 's') {
                e.preventDefault();
                saveFile();
            } else if (k === 'o') {
                e.preventDefault();
                openFile();
            }
        };
        window.addEventListener('keydown', onKey);
        return () => window.removeEventListener('keydown', onKey);
    }, [saveFile, openFile, modal]);

    const handleCreate = useCallback(fd => {
        setDocOpen(true);
        dispatch({
                     type:    'ADD_TAG',
                     payload: fd
                 });
        setModal(null);
        toast(`Created tag "${fd.name}"`);
    }, [toast]);
    const handleEdit = useCallback(fd => {
        const tag = modal.tag;
        dispatch({
                     type:    'UPDATE_TAG',
                     payload: {
                         id:      tag.id,
                         changes: fd
                     }
                 });
        setModal(null);
        toast(`Updated tag "${fd.name}"`);
    }, [modal, toast]);
    const handleDelete = useCallback(() => {
        const tag = modal.tag;
        if (isReserved(tag.id)) {
            setModal(null);
            return;
        }
        dispatch({
                     type:    'DELETE_TAG',
                     payload: tag.id
                 });
        setModal(null);
        setSelectedTag(null);
        toast(`Deleted tag "${tag.name}"`, 'warn');
    }, [modal, toast]);
    const ctxAction = useCallback((action, tag) => {
        setContextMenu(null);
        switch (action) {
            case 'edit':
                setModal({
                             type: 'edit',
                             tag
                         });
                break;
            case 'addChild':
                setModal({
                             type:      'create',
                             preParent: tag.id
                         });
                break;
            case 'addParent':
                setModal({
                             type: 'edit',
                             tag
                         });
                break;
            case 'search':
                setSearchQuery(tag.name);
                break;
            case 'lens':
                setLensId(tag.id);
                break;
            case 'delete':
                if (!isReserved(tag.id)) {
                    setModal({
                                 type: 'delete',
                                 tag
                             });
                }
                break;
            default:
                break;
        }
    }, []);

    const builtInTip = 'Built-in tags can\'t be deleted';

    // Context-menu entries for the category lens: a category tag opens its own lens; any other
    // tag offers a lens for each category it shows under (TagStudio's category logic).
    const lensMenuItems = tag => {
        const items = [];
        const c = categoriesOf(tag);
        if (tag.isCategory) {
            items.push({
                           label:  'Category Lens',
                           icon:   '◆',
                           action: 'lens',
                           target: tag
                       });
        }
        const others = [...c.shown].filter(id => id !== tag.id).map(id => tagsById.get(id)).filter(Boolean)
                                   .sort((a, b) => a.name.toLowerCase().localeCompare(b.name.toLowerCase()));
        for (const cat of others) {
            items.push({
                           label:  `Category Lens: ${displayNames[cat.id] || cat.name}`,
                           icon:   '◇',
                           action: 'lens',
                           target: cat
                       });
        }
        if (!items.length) {
            items.push({
                           label:    'No categories',
                           icon:     '◇',
                           action:   'none',
                           disabled: true
                       });
        }
        return items;
    };

    return <div style={{
        width:         '100%',
        height:        '100vh',
        display:       'flex',
        flexDirection: 'column',
        background:    '#1a1a1e',
        color:         '#d4d4d8',
        fontFamily:    '-apple-system, BlinkMacSystemFont, "Segoe UI", sans-serif',
        overflow:      'hidden'
    }}>
        <style>{`@keyframes fadeIn{from{opacity:0;transform:translateY(-6px)}to{opacity:1;transform:translateY(0)}}`}</style>
        <Toasts items={toasts}
                dismiss={dismissToast} />

        {/* Title bar */}
        <div style={{
            height:       32,
            background:   '#111113',
            display:      'flex',
            alignItems:   'center',
            paddingLeft:  12,
            fontSize:     12,
            color:        '#8b8b92',
            borderBottom: '1px solid #2a2a2e',
            flexShrink:   0,
            gap:          8
        }}>
            <span style={{
                color:      '#6b9fd4',
                fontWeight: 600
            }}>TagStudio</span><span style={{opacity: 0.4}}>—</span><span>Tag Graph View</span>
            <div style={{
                position:   'relative',
                marginLeft: 6
            }}>
                <button onClick={() => setFileMenuOpen(o => !o)}
                        aria-expanded={fileMenuOpen}
                        style={{
                            background:   fileMenuOpen ? '#28282e' : 'transparent',
                            border:       '1px solid ' + (fileMenuOpen ? '#3a3a40' : 'transparent'),
                            color:        '#b0b0b8',
                            fontSize:     12,
                            padding:      '2px 8px',
                            borderRadius: 4,
                            cursor:       'pointer'
                        }}>File ▾
                </button>
                {fileMenuOpen && <>
                    <div onClick={() => setFileMenuOpen(false)}
                         style={{
                             position: 'fixed',
                             inset:    0,
                             zIndex:   299
                         }} />
                    <div style={{
                        position:     'absolute',
                        top:          26,
                        left:         0,
                        zIndex:       300,
                        background:   '#28282e',
                        border:       '1px solid #3a3a40',
                        borderRadius: 6,
                        padding:      '4px 0',
                        minWidth:     210,
                        boxShadow:    '0 8px 24px rgba(0,0,0,0.5)'
                    }}>
                        {[{
                            label: 'New',
                            hint:  '',
                            act:   newGraph
                        }, {
                            label: 'Open…',
                            hint:  'Ctrl+O',
                            act:   openFile
                        }, {
                            label:    'Save',
                            hint:     'Ctrl+S',
                            act:      saveFile,
                            disabled: !tags.length
                        }, {
                            label:    'Close',
                            hint:     '',
                            act:      closeGraph,
                            disabled: !docOpen
                        }, {divider: true}, {
                            label: 'Load Demo',
                            hint:  '',
                            act:   loadDemo
                        }].map((it, i) => it.divider ? <div key={i}
                                                            style={{
                                                                height:     1,
                                                                background: '#3a3a40',
                                                                margin:     '4px 0'
                                                            }} /> : <div key={i}
                                                                         onClick={() => {
                                                                             if (it.disabled) return;
                                                                             setFileMenuOpen(false);
                                                                             it.act();
                                                                         }}
                                                                         style={{
                                                                             padding:        '6px 12px',
                                                                             display:        'flex',
                                                                             justifyContent: 'space-between',
                                                                             gap:            16,
                                                                             fontSize:       12,
                                                                             color:          it.disabled ? '#5a5a62' : '#d4d4d8',
                                                                             cursor:         it.disabled ? 'default' : 'pointer'
                                                                         }}
                                                                         onMouseEnter={e => { if (!it.disabled) e.currentTarget.style.background = '#3a3a40'; }}
                                                                         onMouseLeave={e => e.currentTarget.style.background = 'transparent'}>
                                              <span>{it.label}</span><span style={{
                                              color:    '#6b6b72',
                                              fontSize: 11
                                          }}>{it.hint}</span></div>)}
                    </div>
                </>}
            </div>
            <input ref={fileInputRef}
                   type="file"
                   accept=".json,application/json"
                   onChange={onFileChosen}
                   style={{display: 'none'}} />
            <span style={{
                fontSize:   11,
                color:      '#8b8b92',
                marginLeft: 4
            }}>{docOpen || tags.length ? fileName || 'Untitled' : ''}{dirty && tags.length ? ' •' : ''}</span>
            <span style={{
                opacity:     0.4,
                marginLeft:  'auto',
                marginRight: 12,
                fontSize:    11
            }}>{tags.length} tags · {edges.length} relationships</span>
        </div>

        {/* Toolbar */}
        <div style={{
            height:       44,
            background:   '#1f1f23',
            display:      'flex',
            alignItems:   'center',
            padding:      '0 10px',
            gap:          8,
            borderBottom: '1px solid #2a2a2e',
            flexShrink:   0,
            overflow:     'hidden'
        }}>
            <div style={{
                display:      'flex',
                alignItems:   'center',
                background:   '#28282e',
                borderRadius: 4,
                border:       '1px solid #3a3a40',
                padding:      '0 8px',
                flex:         '0 1 220px',
                height:       28,
                minWidth:     100
            }}>
                <svg width="13"
                     height="13"
                     viewBox="0 0 24 24"
                     fill="none"
                     stroke="#6b6b72"
                     strokeWidth="2.5"
                     strokeLinecap="round">
                    <circle cx="11"
                            cy="11"
                            r="8" />
                    <line x1="21"
                          y1="21"
                          x2="16.65"
                          y2="16.65" />
                </svg>
                <input type="text"
                       placeholder="Search tags…"
                       value={searchQuery}
                       onChange={e => setSearchQuery(e.target.value)}
                       style={{
                           background: 'transparent',
                           border:     'none',
                           outline:    'none',
                           color:      '#d4d4d8',
                           fontSize:   12,
                           marginLeft: 6,
                           width:      '100%'
                       }} />
                {searchQuery && <span onClick={() => setSearchQuery('')}
                                      style={{
                                          cursor:     'pointer',
                                          color:      '#6b6b72',
                                          fontSize:   14,
                                          marginLeft: 4,
                                          lineHeight: 1
                                      }}>×</span>}
            </div>
            <label title="Also match every tag that inherits from a matching tag, directly or through a chain of parents (as TagStudio's search does)"
                   style={{
                       display:    'flex',
                       alignItems: 'center',
                       gap:        5,
                       fontSize:   11,
                       color:      '#8b8b92',
                       cursor:     'pointer',
                       flexShrink: 0
                   }}>
                <input type="checkbox"
                       checked={includeChildren}
                       onChange={e => setIncludeChildren(e.target.checked)}
                       style={{accentColor: '#5a80b0'}} /> Include child tags
            </label>
            {searchQuery.trim() && <span style={{
                fontSize:   11,
                color:      '#6b6b72',
                flexShrink: 0
            }}>{directMatches.size} match{directMatches.size === 1 ? '' : 'es'}{includeChildren && inheritedCount > 0 ? ` + ${inheritedCount} child` : ''}</span>}
            {lens && <div style={{
                width:      1,
                height:     20,
                background: '#3a3a40',
                flexShrink: 0
            }} />}
            {lens && <div title="Esc to close"
                          style={{
                              display:      'flex',
                              alignItems:   'center',
                              gap:          6,
                              flexShrink:   0,
                              background:   'rgba(212,178,106,0.12)',
                              border:       `1px solid rgba(${LENS_RGB},0.6)`,
                              borderRadius: 4,
                              padding:      '2px 4px 2px 8px',
                              fontSize:     11,
                              color:        `rgb(${LENS_RGB})`
                          }}>
                <span>◆ {displayNames[lens.categoryId]}: {lens.members.size} shown{lens.optedOut.size ? ` · ${lens.optedOut.size} hidden` : ''}</span>
                <button onClick={() => setLensId(null)}
                        title="Close category lens (Esc)"
                        style={{
                            background: 'none',
                            border:     'none',
                            color:      `rgb(${LENS_RGB})`,
                            cursor:     'pointer',
                            fontSize:   14,
                            lineHeight: 1,
                            padding:    '0 2px'
                        }}>×
                </button>
            </div>}
            <div style={{
                width:      1,
                height:     20,
                background: '#3a3a40',
                flexShrink: 0
            }} />
            <div style={{
                display:    'flex',
                alignItems: 'center',
                gap:        4,
                flexShrink: 0
            }}>
                <span style={{
                    fontSize:    11,
                    color:       '#6b6b72',
                    marginRight: 2
                }}>Layout:</span>
                {['Force-Directed', 'Hierarchical', 'Circular'].map(a => <button key={a}
                                                                                 title={layoutAlgo === a ? 'Click again to re-run this layout' : undefined}
                                                                                 onClick={() => {
                                                                                     setLayoutAlgo(a);
                                                                                     setLayoutKey(k => k + 1);
                                                                                 }}
                                                                                 style={{
                                                                                     background:   layoutAlgo === a ? '#3a5a80' : '#28282e',
                                                                                     color:        layoutAlgo === a ? '#c0d8f0' : '#8b8b92',
                                                                                     border:       `1px solid ${layoutAlgo === a ? '#4a7ab0' : '#3a3a40'}`,
                                                                                     borderRadius: 3,
                                                                                     padding:      '3px 8px',
                                                                                     fontSize:     11,
                                                                                     cursor:       'pointer'
                                                                                 }}>{a}</button>)}
            </div>
            <div style={{flex: 1}} />
            <div style={{
                display:    'flex',
                alignItems: 'center',
                gap:        4,
                flexShrink: 0
            }}>
                <button onClick={() => zoomAtCentre(0.85)}
                        style={zb}>−
                </button>
                <span style={{
                    fontSize:  11,
                    color:     '#6b6b72',
                    minWidth:  36,
                    textAlign: 'center'
                }}>{Math.round(zoom * 100)}%</span>
                <button onClick={() => zoomAtCentre(1.15)}
                        style={zb}>+
                </button>
                <button onClick={() => fitView()}
                        title="Fit the whole graph in view"
                        style={{
                            ...zb,
                            fontSize: 10,
                            padding:  '2px 6px',
                            width:    'auto'
                        }}>Fit
                </button>
            </div>
            <div style={{
                width:      1,
                height:     20,
                background: '#3a3a40',
                flexShrink: 0
            }} />
            <button onClick={() => setModal({type: 'create'})}
                    style={{
                        background:   '#2d6b3f',
                        color:        '#c0e8c8',
                        border:       '1px solid #3a8a50',
                        borderRadius: 4,
                        padding:      '4px 10px',
                        fontSize:     11,
                        fontWeight:   600,
                        cursor:       'pointer',
                        display:      'flex',
                        alignItems:   'center',
                        gap:          4,
                        flexShrink:   0
                    }}><span style={{
                fontSize:   14,
                lineHeight: 1
            }}>+</span> New Tag
            </button>
        </div>

        {/* Main */}
        <div ref={containerRef}
             style={{
                 flex:     1,
                 display:  'flex',
                 position: 'relative',
                 overflow: 'hidden'
             }}>
            {tags.length === 0 && <div style={{
                position:       'absolute',
                inset:          0,
                display:        'flex',
                alignItems:     'center',
                justifyContent: 'center',
                zIndex:         40,
                pointerEvents:  'none'
            }}>
                <div style={{
                    textAlign:     'center',
                    pointerEvents: 'auto',
                    maxWidth:      360,
                    padding:       24
                }}>
                    <div style={{
                        fontSize:     15,
                        fontWeight:   600,
                        color:        '#d4d4d8',
                        marginBottom: 6
                    }}>{docOpen ? 'This graph is empty' : 'No graph open'}</div>
                    <div style={{
                        fontSize:     12,
                        color:        '#6b6b72',
                        lineHeight:   1.5,
                        marginBottom: 16
                    }}>{docOpen ? 'Add a tag to start building it, or open a saved tag graph (.json) instead.' :
                        'Create a tag, open a saved tag graph (.json), or load the demo graph to explore.'}</div>
                    <div style={{
                        display:        'flex',
                        gap:            8,
                        justifyContent: 'center',
                        flexWrap:       'wrap'
                    }}>
                        <button onClick={() => setModal({type: 'create'})}
                                style={{
                                    ...ab,
                                    background:  '#2d6b3f',
                                    borderColor: '#3a8a50',
                                    color:       '#c0e8c8'
                                }}>+ New Tag
                        </button>
                        <button onClick={openFile}
                                style={ab}>Open…
                        </button>
                        <button onClick={loadDemo}
                                style={ab}>Load Demo
                        </button>
                    </div>
                </div>
            </div>}
            <canvas ref={canvasRef}
                    width={canvasSize.w}
                    height={canvasSize.h}
                    style={{
                        width:  canvasSize.w,
                        height: canvasSize.h,
                        flex:   1
                    }}
                    onMouseDown={handleMouseDown}
                    onMouseMove={handleMouseMove}
                    onMouseUp={handleMouseUp}
                    onMouseLeave={handleMouseUp}
                    onWheel={handleWheel}
                    onContextMenu={handleCtx}
                    onDoubleClick={handleDblClick} />

            {contextMenu && <div style={{
                position:     'absolute',
                left:         contextMenu.x,
                top:          contextMenu.y,
                background:   '#28282e',
                border:       '1px solid #3a3a40',
                borderRadius: 6,
                padding:      '4px 0',
                minWidth:     170,
                boxShadow:    '0 8px 24px rgba(0,0,0,0.5)',
                zIndex:       100,
                fontSize:     12
            }}
                                 onMouseLeave={() => setContextMenu(null)}>
                {[{
                    label:  'Edit Tag',
                    icon:   '✏️',
                    action: 'edit'
                }, {
                    label:  'Add Child Tag',
                    icon:   '↘',
                    action: 'addChild'
                }, {
                    label:  'Add Parent Tag',
                    icon:   '↗',
                    action: 'addParent'
                }, {label: 'divider'}, {
                    label:  'Add to Search',
                    icon:   '🔍',
                    action: 'search'
                }, ...lensMenuItems(contextMenu.tag), {label: 'divider'}, {
                    label:    'Delete Tag',
                    icon:     '🗑',
                    action:   'delete',
                    danger:   true,
                    disabled: isReserved(contextMenu.tag.id)
                }].map((item, i) => item.label === 'divider' ? <div key={i}
                                                                    style={{
                                                                        height:     1,
                                                                        background: '#3a3a40',
                                                                        margin:     '4px 0'
                                                                    }} /> : <div key={i}
                                                                                 title={item.disabled ? builtInTip : undefined}
                                                                                 onClick={() => !item.disabled && ctxAction(item.action, item.target || contextMenu.tag)}
                                                                                 style={{
                                                                                     padding:    '6px 12px',
                                                                                     cursor:     item.disabled ? 'not-allowed' : 'pointer',
                                                                                     opacity:    item.disabled ? 0.4 : 1,
                                                                                     color:      item.danger ? '#e05555' : '#d4d4d8',
                                                                                     display:    'flex',
                                                                                     alignItems: 'center',
                                                                                     gap:        8
                                                                                 }}
                                                                                 onMouseEnter={e => {
                                                                                     if (!item.disabled) e.currentTarget.style.background = item.danger ? '#3a1a1a' : '#3a3a40';
                                                                                 }}
                                                                                 onMouseLeave={e => e.currentTarget.style.background = 'transparent'}>
                                        <span style={{
                                            width:     16,
                                            textAlign: 'center',
                                            fontSize:  11
                                        }}>{item.icon}</span>{item.label}</div>)}
            </div>}

            {/* Sidebar */}
            <div style={{
                position:   'absolute',
                top:        0,
                right:      0,
                bottom:     0,
                zIndex:     50,
                width:      selected ? 270 : 0,
                transition: 'width 0.2s ease',
                overflow:   'hidden',
                background: '#1f1f23',
                borderLeft: selected ? '1px solid #2a2a2e' : 'none'
            }}>
                {selected && (() => {
                    const sel = selected, dN = displayNames[sel.id] || sel.name, reserved = isReserved(sel.id);
                    return <div style={{
                        padding:   14,
                        width:     270,
                        boxSizing: 'border-box',
                        overflowY: 'auto',
                        maxHeight: '100%'
                    }}>
                        <div style={{
                            display:      'flex',
                            alignItems:   'center',
                            gap:          8,
                            marginBottom: 4,
                            flexWrap:     'wrap'
                        }}>
                            <span style={{
                                fontWeight: 600,
                                fontSize:   14,
                                color:      '#eee'
                            }}>{dN}</span>
                            {sel.isCategory && <span style={badge}>Category</span>}
                            {reserved && <span style={badge}>Built-in</span>}
                        </div>
                        {dN !== sel.name && <div style={{
                            fontSize:     11,
                            color:        '#6b6b72',
                            marginBottom: 6
                        }}>Base name: <span style={{color: '#9b9ba2'}}>{sel.name}</span></div>}
                        {sel.shorthand && <div style={{
                            marginBottom: 10,
                            marginTop:    4
                        }}>
                            <div style={st}>Shorthand</div>
                            <span style={{
                                fontSize:     12,
                                color:        '#b0b0b8',
                                background:   '#28282e',
                                border:       '1px solid #3a3a40',
                                borderRadius: 3,
                                padding:      '1px 6px'
                            }}>{sel.shorthand}</span></div>}
                        {sel.aliases?.length > 0 && <div style={{marginBottom: 10}}>
                            <div style={st}>Aliases</div>
                            <div style={{
                                display:  'flex',
                                flexWrap: 'wrap',
                                gap:      4
                            }}>{sel.aliases.map((a, i) => <span key={i}
                                                                style={{
                                                                    background:   '#28282e',
                                                                    border:       '1px solid #3a3a40',
                                                                    borderRadius: 3,
                                                                    padding:      '1px 6px',
                                                                    fontSize:     11,
                                                                    color:        '#9b9ba2'
                                                                }}>{a}</span>)}</div>
                        </div>}
                        <div style={{marginBottom: 10}}>
                            <div style={st}>Parent Tags</div>
                            {parentTags.length === 0 ? <span style={{
                                fontSize:  11,
                                color:     '#5a5a62',
                                fontStyle: 'italic'
                            }}>None</span> : <div style={{
                                display:       'flex',
                                flexDirection: 'column',
                                gap:           3,
                                alignItems:    'flex-start'
                            }}>{parentTags.map(t => <div key={t.id}
                                                         style={{
                                                             display:    'flex',
                                                             alignItems: 'center',
                                                             gap:        6
                                                         }}>
                                <Chip onClick={() => setSelectedTag(t)}>{t.name}{t.shorthand ? ` (${t.shorthand})` : ''}</Chip>
                                {sel.disambiguationId === t.id && <span title="Disambiguating parent"
                                                                        style={{
                                                                            fontSize:      9,
                                                                            color:         '#6b9fd4',
                                                                            fontWeight:    700,
                                                                            letterSpacing: 0.5
                                                                        }}>DISAMB</span>}
                            </div>)}</div>}
                        </div>
                        {(() => {
                            const c = categoriesOf(sel);
                            const byName = ids => [...ids].map(id => tagsById.get(id)).filter(Boolean).sort((a, b) => a.name.toLowerCase().localeCompare(b.name.toLowerCase()));
                            return <div style={{marginBottom: 10}}>
                                <div style={st}>Shows Under</div>
                                {c.shown.size === 0 ? <span style={{
                                    fontSize:  11,
                                    color:     '#5a5a62',
                                    fontStyle: 'italic'
                                }}>No category (general tag group)</span> : <div style={{
                                    display:  'flex',
                                    flexWrap: 'wrap',
                                    gap:      4
                                }}>{byName(c.shown).map(t => <Chip key={t.id}
                                                                   title="Open category lens"
                                                                   onClick={() => setLensId(t.id)}>◆ {displayNames[t.id] || t.name}{t.id === sel.id ? ' (itself)' :
                                                                                                                                    ''}</Chip>)}</div>}
                                {c.optedOut.size > 0 && <div style={{marginTop: 6}}>
                                    <div style={{
                                        ...st,
                                        marginBottom: 3
                                    }}>Hidden From
                                    </div>
                                    <div style={{
                                        display:  'flex',
                                        flexWrap: 'wrap',
                                        gap:      4
                                    }}>{byName(c.optedOut).map(t => <span key={t.id}
                                                                          style={{
                                                                              opacity: 0.6,
                                                                              display: 'inline-flex'
                                                                          }}><Chip title="Open category lens"
                                                                                   onClick={() => setLensId(t.id)}><span style={{
                                        display:     'inline-flex',
                                        marginRight: 4
                                    }}><EyeIcon off
                                                size={11} /></span>{displayNames[t.id] || t.name}</Chip></span>)}</div>
                                </div>}
                                <div style={{
                                    fontSize:  10,
                                    color:     '#5a5a62',
                                    marginTop: 4
                                }}>Change category visibility in Edit Tag.
                                </div>
                            </div>;
                        })()}
                        <div style={{marginBottom: 14}}>
                            <div style={st}>Child Tags</div>
                            {childTags.length === 0 ? <span style={{
                                fontSize:  11,
                                color:     '#5a5a62',
                                fontStyle: 'italic'
                            }}>None</span> : <div style={{
                                display:       'flex',
                                flexDirection: 'column',
                                gap:           3,
                                alignItems:    'flex-start'
                            }}>{childTags.map(t => <Chip key={t.id}
                                                         onClick={() => setSelectedTag(t)}>{displayNames[t.id] || t.name}</Chip>)}</div>}
                        </div>
                        <div style={{
                            display:       'flex',
                            flexDirection: 'column',
                            gap:           6
                        }}>
                            <button onClick={() => setModal({
                                                                type: 'edit',
                                                                tag:  sel
                                                            })}
                                    style={ab}><span>✏️</span> Edit Tag
                            </button>
                            <button disabled={reserved}
                                    title={reserved ? builtInTip : undefined}
                                    onClick={() => !reserved && setModal({
                                                                             type: 'delete',
                                                                             tag:  sel
                                                                         })}
                                    style={{
                                        ...ab,
                                        background:  '#2d2020',
                                        borderColor: '#5a2020',
                                        color:       '#e08080',
                                        opacity:     reserved ? 0.4 : 1,
                                        cursor:      reserved ? 'not-allowed' : 'pointer'
                                    }}><span>🗑</span> Delete Tag
                            </button>
                        </div>
                        {sel.isHidden && <div style={{
                            marginTop:    12,
                            fontSize:     10,
                            color:        '#8b8b92',
                            background:   '#28282e',
                            padding:      '6px 8px',
                            borderRadius: 3,
                            lineHeight:   1.4
                        }}>Is Hidden: files with this tag are left out of searches unless "Show Hidden Entries" is on.</div>}
                    </div>;
                })()}
            </div>

            {/* Legend */}
            <div ref={legendRef}
                 style={{
                     position:       'absolute',
                     bottom:         10,
                     left:           10,
                     background:     'rgba(26,26,30,0.9)',
                     border:         '1px solid #2a2a2e',
                     borderRadius:   6,
                     padding:        '8px 12px',
                     fontSize:       10,
                     color:          '#6b6b72',
                     display:        'flex',
                     flexDirection:  'column',
                     gap:            5,
                     backdropFilter: 'blur(8px)'
                 }}>
                <div style={{
                    fontWeight:    700,
                    fontSize:      9,
                    textTransform: 'uppercase',
                    letterSpacing: 1,
                    marginBottom:  2
                }}>Legend
                </div>
                <div style={{
                    display:    'flex',
                    alignItems: 'center',
                    gap:        6
                }}>
                    <div style={{
                        width:        32,
                        height:       16,
                        borderRadius: 8,
                        background:   TAG_FILL,
                        border:       `1px solid ${TAG_BORDER}`
                    }} />
                    <span>Tag (pill)</span></div>
                <div style={{
                    display:    'flex',
                    alignItems: 'center',
                    gap:        6
                }}>
                    <div style={{
                        width:        32,
                        height:       16,
                        borderRadius: 4,
                        background:   TAG_FILL,
                        border:       `2px solid ${TAG_BORDER}`
                    }} />
                    <span>Category tag (◆, rounded rect)</span></div>
                <div style={{
                    display:    'flex',
                    alignItems: 'center',
                    gap:        6
                }}>
                    <div style={{
                        width:        32,
                        height:       16,
                        borderRadius: 8,
                        background:   TAG_FILL,
                        border:       `1.5px dashed ${TAG_BORDER_HOVER}`
                    }} />
                    <span>Hidden tag (hides its files)</span></div>
                <div style={{
                    display:    'flex',
                    alignItems: 'center',
                    gap:        6
                }}>
                    <div style={{
                        width:     20,
                        height:    0,
                        borderTop: '1.5px solid #6080b0'
                    }} />
                    <span>→ Child to parent</span></div>
                <div style={{
                    display:    'flex',
                    alignItems: 'center',
                    gap:        6
                }}>
                    <div style={{
                        width:     20,
                        height:    0,
                        borderTop: '1.5px dashed #6080b0'
                    }} />
                    <span>→ Disambiguating parent</span></div>
                {lens && <>
                    <div style={{
                        display:    'flex',
                        alignItems: 'center',
                        gap:        6
                    }}>
                        <div style={{
                            width:        32,
                            height:       16,
                            borderRadius: 8,
                            background:   TAG_FILL,
                            border:       `2px solid rgb(${LENS_RGB})`
                        }} />
                        <span>Shows under the category</span></div>
                    <div style={{
                        display:    'flex',
                        alignItems: 'center',
                        gap:        6
                    }}>
                        <div style={{
                            width:          32,
                            height:         16,
                            borderRadius:   8,
                            background:     TAG_FILL,
                            border:         `1px solid ${TAG_BORDER}`,
                            opacity:        0.6,
                            display:        'flex',
                            justifyContent: 'flex-end',
                            alignItems:     'center',
                            color:          `rgb(${LENS_RGB})`,
                            paddingRight:   2
                        }}><EyeIcon off
                                    size={10} /></div>
                        <span>Hidden from the category</span></div>
                </>}
                {searchQuery.trim() && <>
                    <div style={{
                        display:    'flex',
                        alignItems: 'center',
                        gap:        6
                    }}>
                        <div style={{
                            width:        32,
                            height:       16,
                            borderRadius: 8,
                            background:   TAG_FILL,
                            border:       `2px solid ${MATCH_BORDER}`
                        }} />
                        <span>Search match</span></div>
                    {includeChildren && <div style={{
                        display:    'flex',
                        alignItems: 'center',
                        gap:        6
                    }}>
                        <div style={{
                            width:        32,
                            height:       16,
                            borderRadius: 8,
                            background:   TAG_FILL,
                            border:       `2px solid ${INHERITED_BORDER}`
                        }} />
                        <span>Child of a match</span></div>}
                </>}
            </div>
            <div style={{
                position:       'absolute',
                bottom:         10,
                right:          selected ? 280 : 10,
                transition:     'right 0.2s ease',
                background:     'rgba(26,26,30,0.85)',
                border:         '1px solid #2a2a2e',
                borderRadius:   6,
                padding:        '6px 10px',
                fontSize:       10,
                color:          '#5a5a62',
                backdropFilter: 'blur(8px)'
            }}>
                <span style={{color: '#7a7a82'}}>Click</span> select · <span style={{color: '#7a7a82'}}>Double-click</span> edit
                                                              · <span style={{color: '#7a7a82'}}>Right-click</span> menu · <span style={{color: '#7a7a82'}}>Scroll</span> zoom
                                                              · <span style={{color: '#7a7a82'}}>Alt+drag</span> pan
            </div>
        </div>

        {modal?.type === 'create' && <TagFormModal tag={null}
                                                   allTags={tags}
                                                   edges={edges}
                                                   initialParentId={modal.preParent}
                                                   title="Create Tag"
                                                   onSave={handleCreate}
                                                   onCancel={() => setModal(null)} />}
        {modal?.type === 'edit' && modal.tag && <TagFormModal tag={tags.find(t => t.id === modal.tag.id) || modal.tag}
                                                              allTags={tags}
                                                              edges={edges}
                                                              title="Edit Tag"
                                                              onSave={handleEdit}
                                                              onCancel={() => setModal(null)} />}
        {modal?.type === 'discard' && <ConfirmModal message="Discard unsaved changes?"
                                                    detail={`You have changes that haven't been saved. To ${modal.label}, they'll be lost. Save first (File → Save) to keep them.`}
                                                    confirmLabel="Discard changes"
                                                    danger
                                                    onConfirm={() => {
                                                        const act = modal.action;
                                                        setModal(null);
                                                        act();
                                                    }}
                                                    onCancel={() => setModal(null)} />}
        {modal?.type === 'delete' && modal.tag && <ConfirmModal message={`Delete "${displayNames[modal.tag.id] || modal.tag.name}"?`}
                                                                detail="This removes the tag, its aliases and all its parent/child relationships. Files keep existing but lose this tag. Tags that used it for disambiguation go back to their base name."
                                                                confirmLabel="Delete"
                                                                danger
                                                                onConfirm={handleDelete}
                                                                onCancel={() => setModal(null)} />}
    </div>;
}

const zb = {
    background:     '#28282e',
    color:          '#8b8b92',
    border:         '1px solid #3a3a40',
    borderRadius:   3,
    width:          24,
    height:         24,
    cursor:         'pointer',
    fontSize:       14,
    display:        'flex',
    alignItems:     'center',
    justifyContent: 'center',
    lineHeight:     1
};
const st = {
    fontSize:      10,
    fontWeight:    700,
    textTransform: 'uppercase',
    letterSpacing: 0.8,
    color:         '#6b6b72',
    marginBottom:  4
};
const ab = {
    background:     '#28282e',
    color:          '#b0b0b8',
    border:         '1px solid #3a3a40',
    borderRadius:   4,
    padding:        '6px 10px',
    fontSize:       12,
    cursor:         'pointer',
    display:        "flex",
    alignItems:     "center",
    gap:            6,
    justifyContent: "center"
};
const badge = {
    fontSize:      9,
    background:    "#3a3a40",
    padding:       "1px 5px",
    borderRadius:  3,
    color:         "#8b8b92",
    textTransform: "uppercase",
    fontWeight:    700,
    letterSpacing: 0.5
};
