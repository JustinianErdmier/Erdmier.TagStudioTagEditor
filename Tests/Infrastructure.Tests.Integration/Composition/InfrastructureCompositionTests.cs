namespace Erdmier.TagStudioTagEditor.Infrastructure.Tests.Integration.Composition;

public sealed class InfrastructureCompositionTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(),
                                                 path2: "TagStudioTagEditorTests",
                                                 Guid.NewGuid()
                                                     .ToString(format: "N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [ Fact ]
    public void ResolvesTheInfrastructureServices()
    {
        using ServiceProvider provider = Build();

        provider.GetRequiredService<IFileSystem>()
                .ShouldBeOfType<FileSystem>();

        provider.GetRequiredService<TimeProvider>()
                .ShouldBeSameAs(TimeProvider.System);

        provider.GetRequiredService<IAppDataPaths>()
                .RootDirectory.ShouldBe(_root);
    }

    [ Fact ]
    public void ResolvesTheGraphServices()
    {
        using ServiceProvider provider = Build();

        provider.GetRequiredService<IGraphStore>()
                .ShouldBeOfType<JsonGraphStore>();

        provider.GetRequiredService<IDemoGraphSource>()
                .ShouldBeOfType<EmbeddedDemoGraphSource>();
    }

    [ Fact ]
    public void LoggingWritesToTheLogDirectory()
    {
        using (ServiceProvider provider = Build())
        {
            provider.GetRequiredService<ILogger<InfrastructureCompositionTests>>()
                    .LogInformation(message: "Composition smoke test");
        }

        Directory.GetFiles(Path.Combine(_root, path2: "Logs"), searchPattern: "app-*.log")
                 .ShouldHaveSingleItem();
    }

    [ Fact ]
    public void PathsSitUnderTheRoot()
    {
        AppDataPaths paths = new(_root);

        paths.LogDirectory.ShouldBe(Path.Combine(_root, path2: "Logs"));
        paths.RecoveryDirectory.ShouldBe(Path.Combine(_root, path2: "Recovery"));
    }

    private ServiceProvider Build()
        => new ServiceCollection().AddInfrastructure(new AppDataPaths(_root))
                                  .BuildServiceProvider(new ServiceProviderOptions
                                  {
                                      ValidateOnBuild = true
                                  });
}
