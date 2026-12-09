using System.Text.Json.Serialization;

namespace Erdmier.TagStudioTagEditor.Infrastructure.GraphFiles;

/// <summary>The source-generated serialisation metadata for a graph file. <see cref="GraphFileWriter" /> supplies the options.</summary>
[ JsonSerializable(typeof(GraphFileContent)) ]
internal sealed partial class GraphFileJsonContext : JsonSerializerContext;
