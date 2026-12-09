namespace Erdmier.TagStudioTagEditor.Application.Features.Editing.DeleteTag;

/// <summary>Deletes a tag through <see cref="TagGraph.Delete" /> and logs a refusal's code, never a tag's name.</summary>
/// <param name="logger">The log.</param>
public sealed class DeleteTagHandler(ILogger<DeleteTagHandler> logger) : ICommandHandler<DeleteTagCommand, ErrorOr<TagEdit>>
{
    /// <inheritdoc />
    public ValueTask<ErrorOr<TagEdit>> Handle(DeleteTagCommand command, CancellationToken cancellationToken)
    {
        ErrorOr<TagEdit> result = command.Graph.Delete(command.TagId);

        if (result.IsError)
        {
            logger.LogWarning("Deleting a tag failed with {Failure}", result.FirstError.ToLogText());
        }

        return ValueTask.FromResult(result);
    }
}
