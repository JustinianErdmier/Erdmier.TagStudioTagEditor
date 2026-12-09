// Generates layout-baseline.json: how many lines the prototype's Force-Directed and Hierarchical layouts leave running through tags, on 50 random graphs; and
// hierarchical-baseline.json: where the prototype's Hierarchical layout puts everything on six small graphs.
// Run with `node generate_layout_baseline.mjs` (no dependencies). The prototype is read from the design folder, and only the sections between its comment markers are
// used: its code is never copied into this repository. Every run gives identical bytes. Re-run it only when the prototype's layouts or the recipe change.

import { readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const prototypePath = join(here, '..', '..', '..', 'Docs', 'UserInterfaceDesign', 'Prototype', 'TagGraphApp.jsx');
const outputPath = join(here, 'layout-baseline.json');

const CANVAS_WIDTH = 1280;
const CANVAS_HEIGHT = 700;
const SEED_COUNT = 50;
const CATEGORY_RATE = 0.35;
const LINK_RATE = 0.18;
const EXCLUSION_RATE = 0.20;

const source = readFileSync(prototypePath, 'utf8').replace(/\r\n/g, '\n');

// The text from one comment marker up to the next.
function section(from, to) {
    const start = source.indexOf(from);
    const end = source.indexOf(to, start);

    if (start < 0 || end < 0) {
        throw new Error(`Cannot find the prototype section ${from} to ${to}.`);
    }

    return source.slice(start, end).replace(/^export /gm, '');
}

const code = section('// ─── Tag logic ───', '// ─── Graph file') + '\n' + section('// ─── Layouts ───', '// ─── Toasts ───');

// What the prototype's own page supplies to those sections: the gaps, and a label width estimated at 6.2 px a character.
const TAG_GAP = 24;
const LINKED_GAP = 60;
const getNodeDims = displayName => ({ w: Math.max(50, displayName.length * 6.2 + 32), h: 30 });

const prototype = new Function('TAG_GAP', 'LINKED_GAP', 'getNodeDims',
    `${code}\nreturn { forceLayout, hierLayout, edgePathAt, getTagCategories, parentsMap, getDisplayName };`)(TAG_GAP, LINKED_GAP, getNodeDims);

function mulberry32(seed) {
    let a = seed;

    return () => {
        a |= 0;
        a = (a + 0x6D2B79F5) | 0;
        let t = Math.imul(a ^ (a >>> 15), 1 | a);
        t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
        return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
    };
}

// §12.2's recipe: 3-14 tags; 35% categories; any ordered pair (child, parent) linked with 18%; each tag excluding each category with 20%.
function makeGraph(seed) {
    const random = mulberry32(seed);
    const count = 3 + Math.floor(random() * 12);
    const tags = [];

    for (let i = 0; i < count; i++) {
        tags.push({ id: 1000 + i, name: `Tag ${i}`, isCategory: random() < CATEGORY_RATE, exclusionIds: [] });
    }

    const links = [];

    for (const child of tags) {
        for (const parent of tags) {
            if (child !== parent && random() < LINK_RATE) {
                links.push({ childId: child.id, parentId: parent.id });
            }
        }
    }

    for (const tag of tags) {
        for (const category of tags.filter(candidate => candidate.isCategory)) {
            if (random() < EXCLUSION_RATE) {
                tag.exclusionIds.push(category.id);
            }
        }
    }

    return { seed, tags, links };
}

// A link and a tag that is not one of its ends, where any point at u = 1/100 ... 99/100 of the drawn curve is strictly inside the tag's rectangle.
function countLinesThroughTags(graph, result) {
    let count = 0;

    for (const link of graph.links) {
        const a = result.positions[link.childId];
        const b = result.positions[link.parentId];
        const via = result.routes ? result.routes[`${link.childId}>${link.parentId}`] : undefined;
        const at = prototype.edgePathAt(a, b, via, true);

        for (const tag of graph.tags) {
            if (tag.id === link.childId || tag.id === link.parentId) {
                continue;
            }

            const centre = result.positions[tag.id];
            const size = result.dims[tag.id];

            for (let i = 1; i < 100; i++) {
                const q = at(i / 100);

                if (Math.abs(q.x - centre.x) < size.w / 2 && Math.abs(q.y - centre.y) < size.h / 2) {
                    count++;
                    break;
                }
            }
        }
    }

    return count;
}

function measure(graph) {
    const tags = graph.tags;
    const edges = graph.links.map(link => ({ from: link.childId, to: link.parentId }));
    const displayNames = Object.fromEntries(tags.map(tag => [tag.id, prototype.getDisplayName(tag, tags)]));
    const tagsById = new Map(tags.map(tag => [tag.id, tag]));
    const parents = prototype.parentsMap(edges);
    // Each tag's category IDs are sorted ascending, as the C# port sums them: the order of the sum changes the last digit of a force, and these layouts amplify it.
    const groups = new Map(tags.map(tag => [tag.id, [...prototype.getTagCategories(tag, tagsById, parents).shown].sort((a, b) => a - b)]));

    const force = prototype.forceLayout(tags, edges, CANVAS_WIDTH, CANVAS_HEIGHT, displayNames, { groups, avoidLines: true, curved: true });
    const hierarchical = prototype.hierLayout(tags, edges, CANVAS_WIDTH, CANVAS_HEIGHT, displayNames, { curved: true });

    return {
        forceDirectedLinesThroughTags: countLinesThroughTags(graph, force),
        hierarchicalLinesThroughTags: countLinesThroughTags(graph, hierarchical)
    };
}

const graphs = [];

for (let seed = 1; seed <= SEED_COUNT; seed++) {
    const graph = makeGraph(seed);
    graphs.push({ ...graph, ...measure(graph) });
}

const lines = [];

lines.push('{');
lines.push(`  "canvas": { "width": ${CANVAS_WIDTH}, "height": ${CANVAS_HEIGHT} },`);
lines.push('  "graphs": [');

graphs.forEach((graph, index) => {
    lines.push('    {');
    lines.push(`      "seed": ${graph.seed},`);
    lines.push('      "tags": [');
    lines.push(graph.tags.map(tag => `        ${JSON.stringify(tag)}`).join(',\n'));
    lines.push('      ],');
    lines.push('      "links": [');
    lines.push(graph.links.map(link => `        ${JSON.stringify(link)}`).join(',\n'));
    lines.push('      ],');
    lines.push(`      "forceDirectedLinesThroughTags": ${graph.forceDirectedLinesThroughTags},`);
    lines.push(`      "hierarchicalLinesThroughTags": ${graph.hierarchicalLinesThroughTags}`);
    lines.push(index === graphs.length - 1 ? '    }' : '    },');
});

lines.push('  ]');
lines.push('}');

// A graph with no links leaves a blank line from the empty join; drop it.
writeFileSync(outputPath, lines.filter(line => line !== '').join('\n') + '\n', { encoding: 'utf8' });

const total = key => graphs.reduce((sum, graph) => sum + graph[key], 0);

console.log(`Wrote ${graphs.length} graphs to ${outputPath}.`);
console.log(`Force-Directed: ${total('forceDirectedLinesThroughTags')} lines through tags, on ${graphs.filter(graph => graph.forceDirectedLinesThroughTags > 0).length} graphs.`);
console.log(`Hierarchical: ${total('hierarchicalLinesThroughTags')} lines through tags.`);

// ─── hierarchical-baseline.json ───
// Where the prototype's Hierarchical layout puts every tag, and the waypoints of every routed link, on a few small loop-free graphs. The C# layout must agree within 0.01 px.
// A tag's width is stored, so sizes do not depend on names: here a tag's "display name" is its width, and the stub below reads it back.

const hierarchicalOutputPath = join(here, 'hierarchical-baseline.json');
const HIERARCHICAL_SEEDS = [6, 7, 11, 13, 41, 44];

const widthPrototype = new Function('TAG_GAP', 'LINKED_GAP', 'getNodeDims', `${code}\nreturn { hierLayout };`)(TAG_GAP, LINKED_GAP, name => ({ w: Number(name), h: 30 }));

// 8-25 tags in one or two unlinked families; each tag after the first of its family links to one or two tags earlier in the family (so there are no loops), anywhere
// above it, which gives long links; some tags are very wide. The tags are then put in a shuffled order, with IDs that do not follow it.
function makeHierarchicalGraph(seed) {
    const random = mulberry32(seed);
    const count = 8 + Math.floor(random() * 18);
    const families = random() < 0.5 ? 2 : 1;
    const widths = [];
    const links = [];

    for (let i = 0; i < count; i++) {
        widths.push(random() < 0.15 ? 200 + Math.floor(random() * 120) : 50 + Math.floor(random() * 70));
    }

    for (let i = families; i < count; i++) {
        const earlier = [];

        for (let j = i % families; j < i; j += families) {
            earlier.push(j);
        }

        const parents = new Set([earlier[Math.floor(random() * earlier.length)]]);

        if (random() < 0.5) {
            parents.add(earlier[Math.floor(random() * earlier.length)]);
        }

        for (const parent of parents) {
            links.push({ childId: 1000 + i, parentId: 1000 + parent });
        }
    }

    const tags = widths.map((width, i) => ({ id: 1000 + i, width }));

    for (let i = tags.length - 1; i > 0; i--) {
        const j = Math.floor(random() * (i + 1));

        [tags[i], tags[j]] = [tags[j], tags[i]];
    }

    return { seed, tags, links };
}

function placeHierarchically(graph) {
    const tags = graph.tags.map(tag => ({ id: tag.id, name: String(tag.width) }));
    const edges = graph.links.map(link => ({ from: link.childId, to: link.parentId }));
    const names = Object.fromEntries(graph.tags.map(tag => [tag.id, String(tag.width)]));
    const result = widthPrototype.hierLayout(tags, edges, CANVAS_WIDTH, CANVAS_HEIGHT, names, { curved: true });

    return {
        positions: graph.tags.map(tag => ({ id: tag.id, ...result.positions[tag.id] })),
        routes: graph.links
            .filter(link => result.routes[`${link.childId}>${link.parentId}`])
            .map(link => ({ childId: link.childId, parentId: link.parentId, points: result.routes[`${link.childId}>${link.parentId}`] }))
    };
}

const hierarchicalLines = ['{', `  "canvas": { "width": ${CANVAS_WIDTH}, "height": ${CANVAS_HEIGHT} },`, '  "graphs": ['];

HIERARCHICAL_SEEDS.forEach((seed, index) => {
    const graph = makeHierarchicalGraph(seed);
    const placed = placeHierarchically(graph);

    hierarchicalLines.push('    {');
    hierarchicalLines.push(`      "seed": ${seed},`);
    hierarchicalLines.push('      "tags": [');
    hierarchicalLines.push(graph.tags.map(tag => `        ${JSON.stringify(tag)}`).join(',\n'));
    hierarchicalLines.push('      ],');
    hierarchicalLines.push('      "links": [');
    hierarchicalLines.push(graph.links.map(link => `        ${JSON.stringify(link)}`).join(',\n'));
    hierarchicalLines.push('      ],');
    hierarchicalLines.push('      "positions": [');
    hierarchicalLines.push(placed.positions.map(position => `        ${JSON.stringify(position)}`).join(',\n'));
    hierarchicalLines.push('      ],');
    hierarchicalLines.push('      "routes": [');
    hierarchicalLines.push(placed.routes.map(route => `        ${JSON.stringify(route)}`).join(',\n'));
    hierarchicalLines.push('      ]');
    hierarchicalLines.push(index === HIERARCHICAL_SEEDS.length - 1 ? '    }' : '    },');
});

hierarchicalLines.push('  ]', '}');

writeFileSync(hierarchicalOutputPath, hierarchicalLines.filter(line => line !== '').join('\n') + '\n', { encoding: 'utf8' });

console.log(`Wrote ${HIERARCHICAL_SEEDS.length} hierarchical graphs to ${hierarchicalOutputPath}.`);
