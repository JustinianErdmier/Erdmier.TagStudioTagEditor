namespace Erdmier.TagStudioTagEditor.Infrastructure.Tests.Integration.Composition;

public sealed class MediatorTests : IDisposable
{
    private readonly TemporaryFolder _root = new();

    public void Dispose() => _root.Dispose();

    [ Fact ]
    public async Task SaveThenOpenRestoresTheGraph()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        GraphLocation location = new(_root.Combine("graph.json"));
        TagGraph saved;
        int createdId;

        using (ServiceProvider provider = Build())
        {
            IMediator mediator = provider.GetRequiredService<IMediator>();

            GraphDocument demo = (await mediator.Send(new LoadDemoGraphQuery(), cancellationToken)).Value;
            TagEdit deleted = (await mediator.Send(new DeleteTagCommand(demo.Graph, TagId: 1027), cancellationToken)).Value;
            TagEdit created = (await mediator.Send(new CreateTagCommand(deleted.Graph, new TagDraft { Name = "Fresh", Aliases = [ "New" ], ParentIds = [ 1001 ], ExcludesItself = true }), cancellationToken)).Value;

            createdId = created.TagId;

            TagEdit updated = (await mediator.Send(new UpdateTagCommand(created.Graph, createdId, new TagDraft { Name = "Fresher", Aliases = [ "New", "Newer" ], ParentIds = [ 1001 ], ExcludesItself = true }), cancellationToken)).Value;

            saved = updated.Graph;

            (await mediator.Send(new SaveGraphCommand(demo with { Graph = saved }, location), cancellationToken)).IsError.ShouldBeFalse();
        }

        using (ServiceProvider provider = Build())
        {
            ErrorOr<OpenedGraph> opened = await provider.GetRequiredService<IMediator>().Send(new OpenGraphCommand(location), cancellationToken);

            opened.IsError.ShouldBeFalse();

            TagGraph reopened = opened.Value.Document.Graph;

            reopened.ById.ContainsKey(1027).ShouldBeFalse();
            reopened.ById.ContainsKey(createdId).ShouldBeTrue();
            reopened.Tags.Count.ShouldBe(saved.Tags.Count);
            reopened.Links.ShouldBe(saved.Links);

            for (int index = 0; index < saved.Tags.Count; index++)
            {
                AssertSameFields(reopened.Tags[ index ], saved.Tags[ index ]);
            }
        }
    }

    [ Fact ]
    public async Task ARefusedFileIsAnErrorValue()
    {
        string path = _root.Combine("wrong.json");

        await File.WriteAllTextAsync(path, "{}", TestContext.Current.CancellationToken);

        using ServiceProvider provider = Build();

        ErrorOr<OpenedGraph> opened = await provider.GetRequiredService<IMediator>().Send(new OpenGraphCommand(new GraphLocation(path)), TestContext.Current.CancellationToken);

        opened.IsError.ShouldBeTrue();
        opened.FirstError.ShouldBe(GraphFileErrors.WrongFormat);
    }

    [ Fact ]
    public async Task ARecoveryCopyOpensLikeAnyGraph()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        using ServiceProvider provider = Build();

        IMediator mediator = provider.GetRequiredService<IMediator>();
        GraphDocument demo = (await mediator.Send(new LoadDemoGraphQuery(), cancellationToken)).Value;

        ErrorOr<string> path = await mediator.Send(new SaveRecoveryCopyCommand(demo), cancellationToken);

        path.IsError.ShouldBeFalse();
        path.Value.ShouldStartWith(Path.Combine(_root.Path, "Recovery"));

        ErrorOr<OpenedGraph> opened = await mediator.Send(new OpenGraphCommand(new GraphLocation(path.Value)), cancellationToken);

        opened.IsError.ShouldBeFalse();
        opened.Value.Document.Graph.Tags.Count.ShouldBe(demo.Graph.Tags.Count);
        opened.Value.Document.Graph.Links.ShouldBe(demo.Graph.Links);

        for (int index = 0; index < demo.Graph.Tags.Count; index++)
        {
            AssertSameFields(opened.Value.Document.Graph.Tags[ index ], demo.Graph.Tags[ index ]);
        }
    }

    [ Fact ]
    public async Task LogsHoldNoTagNames()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        string source = _root.Combine("source.json");

        // Zanzibar's disambiguation names a tag that is not one of its parents, so opening repairs it and the repair's subject is the tag's name.
        string json = "{\"format\":\"tagstudio-tag-graph\",\"version\":1,\"tags\":[{\"id\":1000,\"name\":\"Zanzibar\",\"disambiguationId\":1001},{\"id\":1001,\"name\":\"Other\"}]}";

        await File.WriteAllTextAsync(source, json, cancellationToken);

        using (ServiceProvider provider = Build())
        {
            IMediator mediator = provider.GetRequiredService<IMediator>();

            OpenedGraph opened = (await mediator.Send(new OpenGraphCommand(new GraphLocation(source)), cancellationToken)).Value;

            opened.Repairs.ShouldContain(new GraphRepair(GraphRepairKind.DisambiguationCleared, "Zanzibar"));

            (await mediator.Send(new SaveGraphCommand(opened.Document, new GraphLocation(_root.Combine("saved.json"))), cancellationToken)).IsError.ShouldBeFalse();
            (await mediator.Send(new CreateTagCommand(opened.Document.Graph, new TagDraft { Name = "Zanzibar", ParentIds = [ 4242 ] }), cancellationToken)).IsError.ShouldBeTrue();
        }

        string[] logs = Directory.GetFiles(Path.Combine(_root.Path, "Logs"));
        string[] texts = [ .. logs.Select(File.ReadAllText) ];

        texts.ShouldNotBeEmpty();
        texts.ShouldAllBe(text => text.Length > 0);
        texts.ShouldAllBe(text => !text.Contains("Zanzibar", StringComparison.OrdinalIgnoreCase));
        texts.ShouldContain(text => text.Contains("DisambiguationCleared"));
        texts.ShouldContain(text => text.Contains("Tag.NotFound"));
    }

    [ Fact ]
    public async Task ArrangesTheDemo()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        using ServiceProvider provider = Build();

        IMediator mediator = provider.GetRequiredService<IMediator>();
        TagGraph graph = (await mediator.Send(new LoadDemoGraphQuery(), cancellationToken)).Value.Graph;

        Dictionary<int, NodeSize> sizes = graph.Tags.ToDictionary(tag => tag.Id, tag => new NodeSize(Math.Max(50, graph.DisplayName(tag).Length * 6.2 + 32), 30));

        ErrorOr<LayoutResult> result = await mediator.Send(new ArrangeGraphQuery(new LayoutRequest(graph, sizes, CanvasWidth: 1280, CanvasHeight: 700, LayoutKind.Hierarchical)),
                                                           cancellationToken);

        result.IsError.ShouldBeFalse();
        result.Value.Positions.Count.ShouldBe(28);
    }

    [ Fact ]
    public void HandlersRunInTheBackground()
    {
        bool? onThreadPool = null;
        int engineThread = 0;
        int callerThread = 0;
        ErrorOr<LayoutResult> result = default;

        ILayoutEngine engine = Substitute.For<ILayoutEngine>();

        engine.Run(default!, TestContext.Current.CancellationToken).ReturnsForAnyArgs(_ =>
        {
            onThreadPool = Thread.CurrentThread.IsThreadPoolThread;
            engineThread = Environment.CurrentManagedThreadId;

            return new LayoutResult(new Dictionary<int, Point2>(), new Dictionary<TagLink, IReadOnlyList<Point2>>());
        });

        using ServiceProvider provider = new ServiceCollection().AddInfrastructure(new AppDataPaths(_root.Path))
                                                                .AddApplication()
                                                                .AddSingleton(engine)
                                                                .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });

        IMediator mediator = provider.GetRequiredService<IMediator>();
        LayoutRequest request = new(TagGraph.Empty, new Dictionary<int, NodeSize>(), CanvasWidth: 1280, CanvasHeight: 700, LayoutKind.Circular);

        ExceptionDispatchInfo? failure = null;

        Thread caller = new(() =>
        {
            try
            {
                callerThread = Environment.CurrentManagedThreadId;
                result = mediator.Send(new ArrangeGraphQuery(request), CancellationToken.None).AsTask().GetAwaiter().GetResult();
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
        });

        caller.Start();
        caller.Join();
        failure?.Throw();

        result.IsError.ShouldBeFalse();
        onThreadPool.ShouldBe(true);
        engineThread.ShouldNotBe(callerThread);
    }

    [ Fact ]
    public void TheBackgroundBehaviourIsOutermostSoValidatorsRunOnAPoolThreadToo()
    {
        bool? validatorOnPool = null;
        int validatorThread = 0;
        int callerThread = 0;
        ErrorOr<LayoutResult> result = default;

        IValidator<ArrangeGraphQuery> validator = Substitute.For<IValidator<ArrangeGraphQuery>>();

        validator.ValidateAsync(default!, CancellationToken.None).ReturnsForAnyArgs(_ =>
        {
            validatorOnPool = Thread.CurrentThread.IsThreadPoolThread;
            validatorThread = Environment.CurrentManagedThreadId;

            return Task.FromResult(new FluentValidation.Results.ValidationResult());
        });

        ILayoutEngine engine = Substitute.For<ILayoutEngine>();

        engine.Run(default!, CancellationToken.None).ReturnsForAnyArgs(new LayoutResult(new Dictionary<int, Point2>(), new Dictionary<TagLink, IReadOnlyList<Point2>>()));

        using ServiceProvider provider = new ServiceCollection().AddInfrastructure(new AppDataPaths(_root.Path))
                                                                .AddApplication()
                                                                .AddSingleton(engine)
                                                                .AddSingleton(validator)
                                                                .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });

        IMediator mediator = provider.GetRequiredService<IMediator>();
        LayoutRequest request = new(TagGraph.Empty, new Dictionary<int, NodeSize>(), CanvasWidth: 1280, CanvasHeight: 700, LayoutKind.Circular);
        ExceptionDispatchInfo? failure = null;

        Thread caller = new(() =>
        {
            try
            {
                callerThread = Environment.CurrentManagedThreadId;
                result = mediator.Send(new ArrangeGraphQuery(request), CancellationToken.None).AsTask().GetAwaiter().GetResult();
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
        });

        caller.Start();
        caller.Join();
        failure?.Throw();

        result.IsError.ShouldBeFalse();
        validatorOnPool.ShouldBe(true);
        validatorThread.ShouldNotBe(callerThread);
    }

    private static void AssertSameFields(Tag actual, Tag expected)
    {
        actual.Id.ShouldBe(expected.Id);
        actual.Name.ShouldBe(expected.Name);
        actual.Shorthand.ShouldBe(expected.Shorthand);
        actual.Aliases.ShouldBe(expected.Aliases);
        actual.IsCategory.ShouldBe(expected.IsCategory);
        actual.IsHidden.ShouldBe(expected.IsHidden);
        actual.DisambiguationId.ShouldBe(expected.DisambiguationId);
        actual.ExclusionIds.ShouldBe(expected.ExclusionIds);
    }

    private ServiceProvider Build() =>
        new ServiceCollection().AddInfrastructure(new AppDataPaths(_root.Path))
                               .AddApplication()
                               .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
}
