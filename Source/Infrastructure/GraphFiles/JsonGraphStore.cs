namespace Erdmier.TagStudioTagEditor.Infrastructure.GraphFiles;

/// <summary>Reads and writes graphs as JSON graph files (SDD §6.2). Saving is atomic: a temporary file in the same folder, then a move over the target.</summary>
/// <param name="fileSystem">The file system.</param>
/// <param name="timeProvider">The clock that stamps <c>savedAt</c>.</param>
public sealed class JsonGraphStore(IFileSystem fileSystem, TimeProvider timeProvider) : IGraphStore
{
    /// <inheritdoc />
    public GraphStoreDescription Describe() => new("json", "*.json", "tag-graph.json");

    /// <inheritdoc />
    public async Task<ErrorOr<OpenedGraph>> LoadAsync(GraphLocation location, CancellationToken cancellationToken)
    {
        try
        {
            await using Stream stream = fileSystem.File.OpenRead(location.Path);

            return await GraphFileReader.ReadAsync(stream, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return GraphFileErrors.ReadFailed(exception.Message);
        }
    }

    /// <inheritdoc />
    public async Task<ErrorOr<Success>> SaveAsync(GraphDocument document, GraphLocation location, CancellationToken cancellationToken)
    {
        byte[] bytes    = GraphFileWriter.Write(document, timeProvider.GetUtcNow());
        string tempPath = $"{location.Path}.{Guid.NewGuid():N}.tmp";

        try
        {
            // The bytes are flushed to disk before the move: without that, a power cut after the move can leave the target empty and the old file gone.
            await using (FileSystemStream stream = fileSystem.FileStream.New(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await stream.WriteAsync(bytes, cancellationToken);

                stream.Flush(flushToDisk: true);
            }

            fileSystem.File.Move(tempPath, location.Path, overwrite: true);

            return Result.Success;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The reason is shown to the user, so it must not name the temporary file.
            return GraphFileErrors.WriteFailed(exception.Message.Replace(tempPath, location.Path, StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            DeleteQuietly(tempPath);
        }
    }

    private void DeleteQuietly(string path)
    {
        try
        {
            if (fileSystem.File.Exists(path))
            {
                fileSystem.File.Delete(path);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The target is what matters; a stray temporary file is harmless.
        }
    }
}
