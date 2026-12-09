namespace Erdmier.TagStudioTagEditor.Application.Features.Editing.UpdateTag;

/// <summary>Changes a tag through <see cref="TagGraph.Update" /> and logs a refusal's code, never a tag's name.</summary>
/// <param name="logger">The log.</param>
public sealed class UpdateTagHandler(ILogger<UpdateTagHandler> logger) : ICommandHandler<UpdateTagCommand, ErrorOr<TagEdit>>
{
    /// <inheritdoc />
    public ValueTask<ErrorOr<TagEdit>> Handle(UpdateTagCommand command, CancellationToken cancellationToken)
    {
        ErrorOr<TagEdit> result = command.Graph.Update(command.TagId, command.Draft);

        if (result.IsError)
        {
            logger.LogWarning("Updating a tag failed with {Failure}", result.FirstError.ToLogText());
        }

        return ValueTask.FromResult(result);
    }
}
