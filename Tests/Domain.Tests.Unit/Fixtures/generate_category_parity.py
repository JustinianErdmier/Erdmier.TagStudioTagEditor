"""Generates category-parity.json: TagStudio's own answers to random tag graphs.

It downloads TagStudio 9.6.4's field_containers.py (GPL-3.0, never saved here), checks its SHA-256, extracts only the get_tag_categories function with ast, and
runs that function over 300 random graphs. The C# port (TagCategoriser) must match every answer. Re-run it only when the pinned TagStudio release changes.

Usage: python generate_category_parity.py <output.json>

Standard library only. Output is UTF-8 with LF endings and is identical on every run.
"""

import ast
import hashlib
import json
import random
import sys
import urllib.request

VERSION = "9.6.4"
URL = ("https://raw.githubusercontent.com/TagStudioDev/TagStudio/v" + VERSION +
       "/src/tagstudio/qt/mixed/field_containers.py")
SHA256 = "8A1F8B4D0DAB644188BDCC117477C988F7B4FEF76463A9093073693193F7364B"
FUNCTION = "get_tag_categories"

SEED = 20261209
GRAPH_COUNT = 300
FIRST_ID = 1000
MIN_TAGS, MAX_TAGS = 3, 14
CATEGORY_RATE = 0.35
LINK_RATE = 0.18
EXCLUSION_RATE = 0.20


class Tag:
    """Stand-in for TagStudio's Tag: hashed and compared by ID."""

    def __init__(self, tag_id, is_category, exclusion_ids):
        self.id = tag_id
        self.is_category = is_category
        self.exclusion_ids = exclusion_ids
        self.parent_tags = set()

    def __hash__(self):
        return hash(self.id)

    def __eq__(self, other):
        return isinstance(other, Tag) and self.id == other.id


class Library:
    """Stand-in for the TagStudio library: only get_tag_hierarchy."""

    def __init__(self, tags):
        self._tags = tags

    def get_tag_hierarchy(self, ids):
        """Returns {id: tag} for the given tags and all their ancestors, in ID order."""
        found = {}
        pending = list(ids)
        while pending:
            tag = self._tags[pending.pop()]
            if tag.id in found:
                continue
            found[tag.id] = tag
            pending.extend(parent.id for parent in tag.parent_tags)
        return {tag_id: found[tag_id] for tag_id in sorted(found)}


class Container:
    """Stand-in for self: the function reads only self.lib."""

    def __init__(self, lib):
        self.lib = lib


def load_function():
    """Downloads the pinned file, checks its hash and compiles only get_tag_categories."""
    with urllib.request.urlopen(URL) as response:
        source = response.read()

    actual = hashlib.sha256(source).hexdigest().upper()
    if actual != SHA256:
        sys.exit("field_containers.py has changed: expected SHA-256 " + SHA256 + ", got " + actual + ".")

    tree = ast.parse(source.decode("utf-8"))
    functions = [node for node in ast.walk(tree) if isinstance(node, ast.FunctionDef) and node.name == FUNCTION]
    if len(functions) != 1:
        sys.exit("Expected exactly one " + FUNCTION + " in field_containers.py, found " + str(len(functions)) + ".")

    functions[0].decorator_list = []
    module = ast.Module(body=[functions[0]], type_ignores=[])
    namespace = {"Tag": Tag}
    exec(compile(ast.fix_missing_locations(module), "field_containers.py", "exec"), namespace)
    return namespace[FUNCTION]


def make_graph(rng, get_tag_categories):
    """Builds one random graph and records TagStudio's answer for it."""
    count = rng.randint(MIN_TAGS, MAX_TAGS)
    ids = [FIRST_ID + index for index in range(count)]
    categories = [tag_id for tag_id in ids if rng.random() < CATEGORY_RATE]

    links = [(child, parent) for child in ids for parent in ids if child != parent and rng.random() < LINK_RATE]
    exclusions = {tag_id: [category for category in categories if rng.random() < EXCLUSION_RATE] for tag_id in ids}

    tags = {tag_id: Tag(tag_id, tag_id in categories, set(exclusions[tag_id])) for tag_id in ids}
    for child, parent in links:
        tags[child].parent_tags.add(tags[parent])

    result = get_tag_categories(Container(Library(tags)), set(tags.values()))

    expected = []
    for tag_id in ids:
        shown = sorted(category.id for category, members in result.items() if category is not None and tags[tag_id] in members)
        uncategorised = None in result and tags[tag_id] in result[None]
        expected.append({"id": tag_id, "shown": shown, "uncategorised": uncategorised})

    return {
        "tags": [{"id": tag_id, "isCategory": tag_id in categories, "exclusionIds": exclusions[tag_id]} for tag_id in ids],
        "links": [{"childId": child, "parentId": parent} for child, parent in links],
        "expected": expected,
    }


def main():
    if len(sys.argv) != 2:
        sys.exit("Usage: python generate_category_parity.py <output.json>")

    get_tag_categories = load_function()
    rng = random.Random(SEED)
    graphs = [make_graph(rng, get_tag_categories) for _ in range(GRAPH_COUNT)]

    lines = [json.dumps(graph, separators=(",", ":")) for graph in graphs]
    text = '{\n"tagStudioVersion": "' + VERSION + '",\n"graphs": [\n' + ",\n".join(lines) + "\n]\n}\n"

    with open(sys.argv[1], "w", encoding="utf-8", newline="\n") as output:
        output.write(text)


main()
