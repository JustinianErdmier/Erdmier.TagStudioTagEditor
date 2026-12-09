namespace Erdmier.TagStudioTagEditor.Tests.Architecture.Messaging;

public sealed class MessageResponseTests
{
    private static readonly Type[] MessageInterfaces =
    [
        typeof(IRequest<>),
        typeof(ICommand<>),
        typeof(IQuery<>)
    ];

    private static readonly Type[] ResponselessInterfaces =
    [
        typeof(IRequest),
        typeof(ICommand)
    ];

    [ Fact ]
    public void EveryMessageReturnsAnErrorOrResponse()
    {
        List<string> offenders =
            [];

        foreach (Type type in SolutionAssemblies.Application.GetTypes()
                                                .Where(t => !t.IsAbstract && !t.IsInterface))
        {
            Type[] interfaces = type.GetInterfaces();

            if (interfaces.Any(i => ResponselessInterfaces.Contains(i)))
            {
                offenders.Add($"{type.FullName}: implements a response-less message interface; return ErrorOr<Success> instead");
            }

            foreach (Type i in interfaces.Where(i => i.IsGenericType && MessageInterfaces.Contains(i.GetGenericTypeDefinition())))
            {
                Type response = i.GetGenericArguments()[0];

                if (!typeof(IErrorOr).IsAssignableFrom(response))
                {
                    offenders.Add($"{type.FullName}: {i.Name} response {response.Name} is not an IErrorOr, so ValidationBehaviour would never run for it");
                }
            }
        }

        offenders.ShouldBeEmpty();
    }
}
