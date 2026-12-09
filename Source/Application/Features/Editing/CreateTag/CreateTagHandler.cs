namespace Erdmier.TagStudioTagEditor.Application.Features.Editing.CreateTag;

/// <summary>Adds a tag through <see cref="TagGraph.Create" /> and logs a refusal's code, never a tag's name.</summary>
/// <param name="logger">The log.</param>
public sealed class CreateTagHandler(ILogger<CreateTagHandler> logger) : ICommandHandler<CreateTagCommand, ErrorOr<TagEdit>>
{
    /// <inheritdoc />
    public ValueTask<ErrorOr<TagEdit>> Handle(CreateTagCommand command, CancellationToken cancellationToken)
    {
        ErrorOr<TagEdit> result = command.Graph.Create(command.Draft);

        if (result.IsError)
        {
            logger.LogWarning("Creating a tag failed with {Failure}", result.FirstError.ToLogText());
        }

        return ValueTask.FromResult(result);
    }
}
