using System.Text;

namespace Erdmier.TagStudioTagEditor.Infrastructure.Tests.Integration.GraphFiles;

/// <summary>Builds graph file text and reads it through <see cref="GraphFileReader" />.</summary>
internal static class GraphJson
{
    /// <summary>A file with the given tag and edge entries, each given as the text between the brackets.</summary>
    public static string File(string tags, string? edges = null, string version = "1", string? layout = null)
    {
        string edgesPart  = edges is null ? "" : $",\"edges\":[{edges}]";
        string layoutPart = layout is null ? "" : $",\"layout\":{layout}";

        return $"{{\"format\":\"tagstudio-tag-graph\",\"version\":{version}{layoutPart},\"tags\":[{tags}]{edgesPart}}}";
    }

    /// <summary>A tag entry with the given ID and name, and any extra properties.</summary>
    public static string Tag(string id, string name, string extra = "")
    {
        return $"{{\"id\":{id},\"name\":\"{name}\"{(extra.Length == 0 ? "" : "," + extra)}}}";
    }

    /// <summary>An edge entry.</summary>
    public static string Edge(string from, string to) => $"{{\"from\":{from},\"to\":{to}}}";

    /// <summary>Reads text, as UTF-8 without a byte-order mark.</summary>
    public static Task<ErrorOr<OpenedGraph>> ReadAsync(string json) => ReadAsync(new UTF8Encoding(false).GetBytes(json));

    /// <summary>Reads bytes.</summary>
    public static async Task<ErrorOr<OpenedGraph>> ReadAsync(byte[] bytes)
    {
        await using MemoryStream stream = new(bytes);

        return await GraphFileReader.ReadAsync(stream, CancellationToken.None);
    }
}