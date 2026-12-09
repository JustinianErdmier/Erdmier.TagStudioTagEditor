// Generates layout-baseline.json: how many lines the prototype's Force-Directed and Hierarchical layouts leave running through tags, on 50 random graphs.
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
