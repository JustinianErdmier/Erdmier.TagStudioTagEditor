namespace Erdmier.TagStudioTagEditor.Application.Tests.Unit.Features.Documents;

public sealed class SaveRecoveryCopyHandlerTests
{
    private const string RecoveryDirectory = @"C:\Data\Recovery";

    private const StringComparison Comparison = StringComparison.OrdinalIgnoreCase;

    private static readonly GraphDocument Document = SampleDocuments.ThreeTagsOneLink;

    private readonly IGraphStore _store = Substitute.For<IGraphStore>();
    private readonly IAppDataPaths _paths = Substitute.For<IAppDataPaths>();
    private readonly RecordingLogger<SaveRecoveryCopyHandler> _logger = new();
    private readonly TimeProvider _time = new FixedTimeProvider(new DateTimeOffset(year: 2026, month: 12, day: 9, hour: 13, minute: 20, second: 2, TimeSpan.FromHours(2)));

    public SaveRecoveryCopyHandlerTests() => _paths.RecoveryDirectory.Returns(RecoveryDirectory);

    private SaveRecoveryCopyHandler CreateHandler(IFileSystem fileSystem) => new(_store, _paths, fileSystem, _time, _logger);

    [ Fact ]
    public async Task SavesToTheRecoveryFolder()
    {
        MockFileSystem fileSystem = new();
        string expected = @"C:\Data\Recovery\recovery-20261209T112002Z.json";

        _store.SaveAsync(Document, Arg.Is<GraphLocation>(location => location.Path == expected), TestContext.Current.CancellationToken).Returns(Result.Success);

        ErrorOr<string> result = await CreateHandler(fileSystem).Handle(new SaveRecoveryCopyCommand(Document), TestContext.Current.CancellationToken);

        result.IsError.ShouldBeFalse();
        result.Value.ShouldBe(expected);
        fileSystem.Directory.Exists(RecoveryDirectory).ShouldBeTrue();
        _logger.Entries.ShouldContain(entry => entry.Level == LogLevel.Information && entry.Text.Contains("3 tags") && entry.Text.Contains("1 links"));
    }

    [ Fact ]
    public async Task AStoreErrorPassesThroughUnchangedAndIsLoggedAsAWarning()
    {
        Error error = GraphFileErrors.WriteFailed(reason: "disk full");

        _store.SaveAsync(Document, Arg.Any<GraphLocation>(), TestContext.Current.CancellationToken).Returns(error);

        ErrorOr<string> result = await CreateHandler(new MockFileSystem()).Handle(new SaveRecoveryCopyCommand(Document), TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.FirstError.ShouldBe(error);
        _logger.Entries.ShouldContain(entry => entry.Level == LogLevel.Warning && entry.Text.Contains("GraphFile.WriteFailed") && entry.Text.Contains("disk full"));
    }

    [ Fact ]
    public async Task TheCancellationTokenIsPassedOn()
    {
        using CancellationTokenSource source = new();

        _store.SaveAsync(Document, Arg.Any<GraphLocation>(), source.Token).Returns(Result.Success);

        await CreateHandler(new MockFileSystem()).Handle(new SaveRecoveryCopyCommand(Document), source.Token);

        await _store.Received(requiredNumberOfCalls: 1).SaveAsync(Document, Arg.Any<GraphLocation>(), source.Token);
    }

    [ Fact ]
    public async Task AStoreErrorWithoutAReasonLeavesTheReasonOut()
    {
        _store.SaveAsync(Document, Arg.Any<GraphLocation>(), TestContext.Current.CancellationToken).Returns(GraphFileErrors.NotJson);

        await CreateHandler(new MockFileSystem()).Handle(new SaveRecoveryCopyCommand(Document), TestContext.Current.CancellationToken);

        _logger.Entries.ShouldContain(entry => entry.Level == LogLevel.Warning && entry.Text.Contains("GraphFile.NotJson") && !entry.Text.Contains("reason", Comparison) && !entry.Text.Contains("null"));
    }

    [ Fact ]
    public async Task TheFileNameIsTheSameInEveryCulture()
    {
        CultureInfo original = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("th-TH");

            _store.SaveAsync(Document, Arg.Any<GraphLocation>(), TestContext.Current.CancellationToken).Returns(Result.Success);

            ErrorOr<string> result = await CreateHandler(new MockFileSystem()).Handle(new SaveRecoveryCopyCommand(Document), TestContext.Current.CancellationToken);

            result.Value.ShouldBe(@"C:\Data\Recovery\recovery-20261209T112002Z.json");
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [ Theory ]
    [ InlineData(typeof(IOException)) ]
    [ InlineData(typeof(UnauthorizedAccessException)) ]
    public async Task AFolderThatCannotBeMadeFails(Type exceptionType)
    {
        IFileSystem fileSystem = Substitute.For<IFileSystem>();
        IDirectory directory = Substitute.For<IDirectory>();

        fileSystem.Directory.Returns(directory);
        directory.CreateDirectory(RecoveryDirectory).Returns(_ => throw (Exception) Activator.CreateInstance(exceptionType, "no room")!);

        ErrorOr<string> result = await CreateHandler(fileSystem).Handle(new SaveRecoveryCopyCommand(Document), TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("GraphFile.WriteFailed");
        result.FirstError.Metadata![ GraphFileErrors.ReasonKey ].ShouldBe("no room");
        await _store.DidNotReceiveWithAnyArgs().SaveAsync(default!, default!, TestContext.Current.CancellationToken);
        _logger.Entries.ShouldContain(entry => entry.Level == LogLevel.Warning && entry.Text.Contains("GraphFile.WriteFailed") && entry.Text.Contains("no room"));
    }
}
