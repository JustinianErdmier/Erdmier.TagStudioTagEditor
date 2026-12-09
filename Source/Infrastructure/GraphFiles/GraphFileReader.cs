using System.Text.Json;

namespace Erdmier.TagStudioTagEditor.Infrastructure.GraphFiles;

/// <summary>Reads a graph file, repairing what can be repaired and refusing the rest (SDD §6.3).</summary>
/// <remarks>It works on a <see cref="JsonDocument" />, not on strict deserialisation, because one wrongly typed field must not refuse the whole file.</remarks>
public static class GraphFileReader
{
    private const string UnknownVersion = "unknown";

    /// <summary>Reads a graph file.</summary>
    /// <param name="stream">The file's bytes. A byte-order mark is skipped.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The graph and its repairs, or one of the <c>GraphFile.*</c> validation errors. I/O exceptions from the stream propagate.</returns>
    public static async Task<ErrorOr<OpenedGraph>> ReadAsync(Stream stream, CancellationToken cancellationToken)
    {
        JsonDocument document;

        try
        {
            document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        }
        catch (JsonException)
        {
            return GraphFileErrors.NotJson;
        }

        using (document)
        {
            try
            {
                return Read(document.RootElement);
            }
            catch (InvalidOperationException)
            {
                // Text that cannot be decoded (a lone surrogate, say) surfaces here, when a string is read.
                return GraphFileErrors.NotJson;
            }
        }
    }

    private static ErrorOr<OpenedGraph> Read(JsonElement root)
    {
        if (!TryGetProperty(root, "format", out JsonElement format) ||
            format.ValueKind != JsonValueKind.String ||
            format.GetString() != GraphFileFormat.Name)
        {
            return GraphFileErrors.WrongFormat;
        }

        if (!TryGetProperty(root, "version", out JsonElement version) ||
            version.ValueKind != JsonValueKind.Number ||
            !version.TryGetDouble(out double number) ||
            number > GraphFileFormat.Version)
        {
            string written = version.ValueKind == JsonValueKind.Number ? version.GetRawText() : UnknownVersion;

            return GraphFileErrors.NewerVersion(written);
        }

        if (!TryGetProperty(root, "tags", out JsonElement tagList) || tagList.ValueKind != JsonValueKind.Array)
        {
            return GraphFileErrors.NoTags;
        }

        List<GraphRepair> repairs = [];
        List<Tag>         tags    = [];
        HashSet<int>      ids     = [];

        foreach (JsonElement element in tagList.EnumerateArray())
        {
            if (!TryGetInteger(element, "id", out int id) || id < 0)
            {
                AddRepair(repairs, new GraphRepair(GraphRepairKind.TagWithoutId));

                continue;
            }

            if (!ids.Add(id))
            {
                return GraphFileErrors.DuplicateId(id);
            }

            string name = GetString(element, "name").Trim();

            if (name.Length == 0)
            {
                // A nameless tag is skipped, so it must not claim its ID.
                ids.Remove(id);
                AddRepair(repairs, new GraphRepair(GraphRepairKind.TagWithoutName, id.ToString(System.Globalization.CultureInfo.InvariantCulture)));

                continue;
            }

            tags.Add(ReadTag(element, id, name));
        }

        List<TagLink> links    = ReadLinks(root, ids, repairs);
        HashSet<TagLink> linkSet = [ ..links ];

        for (int index = 0; index < tags.Count; index++)
        {
            Tag tag = tags[ index ];

            if (tag.DisambiguationId is int parentId && !linkSet.Contains(new TagLink(tag.Id, parentId)))
            {
                tags[ index ] = tag with { DisambiguationId = null };
                AddRepair(repairs, new GraphRepair(GraphRepairKind.DisambiguationCleared, tag.Name));
            }
        }

        LayoutKind? layout = TryGetProperty(root, "layout", out JsonElement layoutElement) &&
                             layoutElement.ValueKind == JsonValueKind.String &&
                             LayoutKind.TryFromName(layoutElement.GetString()!, out LayoutKind kind)
                                 ? kind
                                 : null;

        TagGraph graph = TagGraph.From(tags, links);

        return new OpenedGraph(new GraphDocument(graph, layout), repairs);
    }

    private static Tag ReadTag(JsonElement element, int id, string name)
    {
        return new Tag
        {
            Id               = id,
            Name             = name,
            Shorthand        = GetString(element, "shorthand"),
            Aliases          = GetList(element, "aliases", item => item.ValueKind == JsonValueKind.String ? item.GetString() : null)
                              .Where(alias => !string.IsNullOrWhiteSpace(alias))
                              .ToArray()!,
            IsCategory       = GetFlag(element, "isCategory"),
            IsHidden         = GetFlag(element, "isHidden"),
            DisambiguationId = TryGetInteger(element, "disambiguationId", out int parentId) ? parentId : null,
            ExclusionIds     = GetList(element, "exclusionIds", item => TryGetInteger(item, out int value) ? value : (int?) null)
                              .OfType<int>()
                              .ToArray()
        };
    }

    private static List<TagLink> ReadLinks(JsonElement root, HashSet<int> ids, List<GraphRepair> repairs)
    {
        List<TagLink>    links = [];
        HashSet<TagLink> seen  = [];

        if (!TryGetProperty(root, "edges", out JsonElement edges) || edges.ValueKind != JsonValueKind.Array)
        {
            return links;
        }

        foreach (JsonElement edge in edges.EnumerateArray())
        {
            if (!TryGetInteger(edge, "from", out int child) ||
                !TryGetInteger(edge, "to", out int parent) ||
                !ids.Contains(child) ||
                !ids.Contains(parent))
            {
                AddRepair(repairs, new GraphRepair(GraphRepairKind.LinkToMissingTag));

                continue;
            }

            if (child == parent)
            {
                AddRepair(repairs, new GraphRepair(GraphRepairKind.SelfLink));

                continue;
            }

            TagLink link = new(child, parent);

            if (seen.Add(link))
            {
                links.Add(link);
            }
        }

        return links;
    }

    private static void AddRepair(List<GraphRepair> repairs, GraphRepair repair)
    {
        if (!repairs.Contains(repair))
        {
            repairs.Add(repair);
        }
    }

    // TryGetProperty throws on anything but an object.
    private static bool TryGetProperty(JsonElement element, string name, out JsonElement value)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            return element.TryGetProperty(name, out value);
        }

        value = default;

        return false;
    }

    private static string GetString(JsonElement element, string name)
    {
        return TryGetProperty(element, name, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : "";
    }

    private static bool GetFlag(JsonElement element, string name)
    {
        return TryGetProperty(element, name, out JsonElement value) && value.ValueKind == JsonValueKind.True;
    }

    private static List<T> GetList<T>(JsonElement element, string name, Func<JsonElement, T?> read)
    {
        if (!TryGetProperty(element, name, out JsonElement list) || list.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return list.EnumerateArray().Select(read).Where(item => item is not null).Select(item => item!).ToList();
    }

    private static bool TryGetInteger(JsonElement element, string name, out int value)
    {
        if (TryGetProperty(element, name, out JsonElement property))
        {
            return TryGetInteger(property, out value);
        }

        value = 0;

        return false;
    }

    // An integer is any JSON number with a whole value in int's range, whatever its notation (1006.0 and 1e3 included).
    private static bool TryGetInteger(JsonElement element, out int value)
    {
        value = 0;

        if (element.ValueKind != JsonValueKind.Number ||
            !element.TryGetDecimal(out decimal number) ||
            number != decimal.Truncate(number) ||
            number < int.MinValue ||
            number > int.MaxValue)
        {
            return false;
        }

        value = (int) number;

        return true;
    }
}