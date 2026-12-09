using System.Text.Json;

namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Common;

/// <summary>Loads the prototype's demo graph with a minimal reader, for tests only; milestone 3 writes the real one.</summary>
public static class DemoGraph
{
    /// <summary>Reads <c>Fixtures/demo-tag-graph.json</c>, linked into the test output from the design folder.</summary>
    public static TagGraph Load()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "demo-tag-graph.json");

        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement        root = document.RootElement;

        Tag[] tags = root.GetProperty("tags").EnumerateArray().Select(element => new Tag
        {
            Id = element.GetProperty("id").GetInt32(),
            Name = element.GetProperty("name").GetString()!,
            Shorthand = element.GetProperty("shorthand").GetString()!,
            Aliases = element.GetProperty("aliases").EnumerateArray().Select(alias => alias.GetString()!).ToArray(),
            IsCategory = element.GetProperty("isCategory").GetBoolean(),
            IsHidden = element.GetProperty("isHidden").GetBoolean(),
            DisambiguationId = element.GetProperty("disambiguationId").ValueKind == JsonValueKind.Null ? null : element.GetProperty("disambiguationId").GetInt32(),
            ExclusionIds = element.GetProperty("exclusionIds").EnumerateArray().Select(id => id.GetInt32()).ToArray()
        }).ToArray();

        TagLink[] links = root.GetProperty("edges").EnumerateArray()
            .Select(edge => new TagLink(edge.GetProperty("from").GetInt32(), edge.GetProperty("to").GetInt32()))
            .ToArray();

        return TagGraph.From(tags, links);
    }
}
