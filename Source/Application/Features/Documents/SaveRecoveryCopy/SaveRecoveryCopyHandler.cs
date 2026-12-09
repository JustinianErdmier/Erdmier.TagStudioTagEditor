namespace Erdmier.TagStudioTagEditor.Application.Features.Documents.SaveRecoveryCopy;

/// <summary>Saves a time-stamped copy of a graph in the recovery folder and returns its path.</summary>
/// <param name="store">The graph store.</param>
/// <param name="paths">The per-user locations.</param>
/// <param name="fileSystem">The file system, for creating the recovery folder.</param>
/// <param name="timeProvider">The clock that stamps the file name.</param>
/// <param name="logger">The log.</param>
public sealed class SaveRecoveryCopyHandler(IGraphStore store,
                                            IAppDataPaths paths,
                                            IFileSystem fileSystem,
                                            TimeProvider timeProvider,
                                            ILogger<SaveRecoveryCopyHandler> logger) : ICommandHandler<SaveRecoveryCopyCommand, ErrorOr<string>>
{
    /// <inheritdoc />
    public async ValueTask<ErrorOr<string>> Handle(SaveRecoveryCopyCommand command, CancellationToken cancellationToken)
    {
        try
        {
            fileSystem.Directory.CreateDirectory(paths.RecoveryDirectory);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Error failure = GraphFileErrors.WriteFailed(exception.Message);

            logger.LogWarning("Saving a recovery copy failed with {Code}, reason {Reason}", failure.Code, failure.ReasonOrNull());

            return failure;
        }

        string fileName = $"recovery-{timeProvider.GetUtcNow().UtcDateTime:yyyyMMddTHHmmssZ}.json";
        string path = fileSystem.Path.Combine(paths.RecoveryDirectory, fileName);

        ErrorOr<Success> saved = await store.SaveAsync(command.Document, new GraphLocation(path), cancellationToken);

        if (saved.IsError)
        {
            logger.LogWarning("Saving a recovery copy failed with {Code}, reason {Reason}", saved.FirstError.Code, saved.FirstError.ReasonOrNull());

            return saved.Errors;
        }

        logger.LogInformation("Saved a recovery copy with {TagCount} tags and {LinkCount} links", command.Document.Graph.Tags.Count, command.Document.Graph.Links.Count);

        return path;
    }
}