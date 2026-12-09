using System.Text.Json;

namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Categories;

public sealed class CategoryParityTests
{
    [ Fact ]
    public void MatchesTagStudioOnEveryGraph()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "category-parity.json");

        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement        root = document.RootElement;

        root.GetProperty("tagStudioVersion").GetString().ShouldBe("9.6.4");

        JsonElement[] graphs = root.GetProperty("graphs").EnumerateArray().ToArray();

        graphs.Length.ShouldBe(300);

        List<string> mismatches = [];

        for (int index = 0; index < graphs.Length; index++)
        {
            JsonElement fixture = graphs[index];

            Tag[] tags = fixture.GetProperty("tags").EnumerateArray().Select(element => Graphs.Tag(
                element.GetProperty("id").GetInt32(),
                category: element.GetProperty("isCategory").GetBoolean(),
                excludes: element.GetProperty("exclusionIds").EnumerateArray().Select(id => id.GetInt32()).ToArray())).ToArray();

            TagLink[] links = fixture.GetProperty("links").EnumerateArray()
                .Select(link => new TagLink(link.GetProperty("childId").GetInt32(), link.GetProperty("parentId").GetInt32()))
                .ToArray();

            TagGraph graph = TagGraph.From(tags, links);

            int[] expectedIds = fixture.GetProperty("expected").EnumerateArray().Select(element => element.GetProperty("id").GetInt32()).OrderBy(id => id).ToArray();

            expectedIds.ShouldBe(tags.Select(tag => tag.Id).OrderBy(id => id).ToArray(), $"graph {index} has missing or extra expected answers");

            foreach (JsonElement expected in fixture.GetProperty("expected").EnumerateArray())
            {
                int           id = expected.GetProperty("id").GetInt32();
                int[]         shown = expected.GetProperty("shown").EnumerateArray().Select(value => value.GetInt32()).OrderBy(value => value).ToArray();
                bool          uncategorised = expected.GetProperty("uncategorised").GetBoolean();
                TagCategories actual = graph.CategoriesOf(id);
                int[]         actualShown = actual.Shown.OrderBy(value => value).ToArray();

                if (!actualShown.SequenceEqual(shown) || actual.Uncategorised != uncategorised)
                {
                    mismatches.Add(
                        $"graph {index}, tag {id}: expected shown [{string.Join(",", shown)}] uncategorised {uncategorised}; "
                        + $"got [{string.Join(",", actualShown)}] uncategorised {actual.Uncategorised}");
                }
            }
        }

        mismatches.ShouldBeEmpty();
    }
}
