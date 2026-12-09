using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Erdmier.TagStudioTagEditor.Infrastructure.GraphFiles;

/// <summary>Writes a graph file: UTF-8 without a byte-order mark, indented by two spaces, with <c>\n</c> line ends (SDD §6.2).</summary>
public static class GraphFileWriter
{
    private const string SavedAtFormat = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";

    // Relaxed escaping keeps é and ' readable, as the prototype writes them.
    private static readonly GraphFileJsonContext Context = new(new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented        = true,
        NewLine              = "\n",
        Encoder              = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    });

    /// <summary>Writes a graph file.</summary>
    /// <param name="document">The graph to write. Its <see cref="GraphDocument.Preserved" /> is not used.</param>
    /// <param name="savedAt">The save time; written in UTC.</param>
    /// <returns>The file's bytes.</returns>
    public static byte[] Write(GraphDocument document, DateTimeOffset savedAt)
    {
        GraphFileContent content = new(GraphFileFormat.Name,
                                       GraphFileFormat.Version,
                                       savedAt.UtcDateTime.ToString(SavedAtFormat, CultureInfo.InvariantCulture),
                                       document.Layout?.Name,
                                       document.Graph.Tags
                                               .Select(tag => new GraphFileTag(tag.Id,
                                                                               tag.Name,
                                                                               tag.Shorthand,
                                                                               tag.Aliases,
                                                                               tag.IsCategory,
                                                                               tag.IsHidden,
                                                                               tag.DisambiguationId,
                                                                               tag.ExclusionIds))
                                               .ToArray(),
                                       document.Graph.Links
                                               .Select(link => new GraphFileLink(link.ChildId, link.ParentId))
                                               .ToArray());

        return JsonSerializer.SerializeToUtf8Bytes(content, Context.GraphFileContent);
    }
}
