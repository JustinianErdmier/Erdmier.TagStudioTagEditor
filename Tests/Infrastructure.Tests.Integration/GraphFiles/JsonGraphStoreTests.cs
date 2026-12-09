namespace Erdmier.TagStudioTagEditor.Infrastructure.Tests.Integration.GraphFiles;

public sealed class JsonGraphStoreTests : IDisposable
{
    private static readonly DateTimeOffset SavedAt = new(2026, 12, 9, 13, 20, 2, 500, TimeSpan.FromHours(2));

    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [ Fact ]
    public async Task WritesTheDocumentedFormat()
    {
        TagGraph graph = TagGraph.From([
                                           new Tag
                                           {
                                               Id = 1006, Name = "Freddy", Shorthand = "FF", Aliases = [ "Freddy Fazbear" ], IsCategory = true, DisambiguationId = 1007,
                                               ExclusionIds = [ 4, 5 ]
                                           },
                                           new Tag { Id = 1007, Name = "Five Nights" }
                                       ],
                                       [ new TagLink(1006, 1007) ]);
        GraphLocation location = new(_folder.Combine("graph.json"));

        ErrorOr<Success> result = await Store().SaveAsync(new GraphDocument(graph, LayoutKind.ForceDirected), location, CancellationToken.None);

        result.IsError.ShouldBeFalse();

        const string expected = """
            {
              "format": "tagstudio-tag-graph",
              "version": 1,
              "savedAt": "2026-12-09T11:20:02.500Z",
              "layout": "Force-Directed",
              "tags": [
                {
                  "id": 1006,
                  "name": "Freddy",
                  "shorthand": "FF",
                  "aliases": [
                    "Freddy Fazbear"
                  ],
                  "isCategory": true,
                  "isHidden": false,
                  "disambiguationId": 1007,
                  "exclusionIds": [
                    4,
                    5
                  ]
                },
                {
                  "id": 1007,
                  "name": "Five Nights",
                  "shorthand": "",
                  "aliases": [],
                  "isCategory": false,
                  "isHidden": false,
                  "disambiguationId": null,
                  "exclusionIds": []
                }
              ],
              "edges": [
                {
                  "from": 1006,
                  "to": 1007
                }
              ]
            }
            """;

        byte[] bytes = await File.ReadAllBytesAsync(location.Path, TestContext.Current.CancellationToken);

        bytes.Take(3).ShouldNotBe([ 0xEF, 0xBB, 0xBF ]);
        Encoding.UTF8.GetString(bytes).ShouldBe(expected.ReplaceLineEndings("\n"));
    }

    [ Fact ]
    public async Task ARoundTripKeepsEveryField()
    {
        Tag tag = new()
        {
            Id               = 1006,
            Name             = "Frédy \"the\" bear",
            Shorthand        = "FF",
            Aliases          = [ "Fréd's 😀", "line\nbreak" ],
            IsCategory       = true,
            IsHidden         = true,
            DisambiguationId = 1007,
            ExclusionIds     = [ 4, 5 ]
        };
        TagGraph graph = TagGraph.From([ tag, new Tag { Id = 1007, Name = "Five Nights" } ], [ new TagLink(1006, 1007) ]);
        GraphLocation location = new(_folder.Combine("graph.json"));

        (await Store().SaveAsync(new GraphDocument(graph, LayoutKind.Circular), location, CancellationToken.None)).IsError.ShouldBeFalse();

        ErrorOr<OpenedGraph> loaded = await Store().LoadAsync(location, CancellationToken.None);

        loaded.IsError.ShouldBeFalse();
        // Relaxed escaping keeps é and ' literal in the file; the emoji is not asserted, as its escaping is not part of the contract.
        string text = await File.ReadAllTextAsync(location.Path, TestContext.Current.CancellationToken);

        text.ShouldContain("é");
        text.ShouldContain("'");

        loaded.Value.Repairs.ShouldBeEmpty();
        loaded.Value.Document.Layout.ShouldBe(LayoutKind.Circular);
        loaded.Value.Document.Graph.Links.ShouldBe(graph.Links);

        Tag read = loaded.Value.Document.Graph.ById[ 1006 ];
        read.Name.ShouldBe(tag.Name);
        read.Shorthand.ShouldBe("FF");
        read.Aliases.ShouldBe(tag.Aliases);
        read.IsCategory.ShouldBeTrue();
        read.IsHidden.ShouldBeTrue();
        read.DisambiguationId.ShouldBe(1007);
        read.ExclusionIds.ShouldBe([ 4, 5 ]);
    }

    [ Fact ]
    public async Task TheDemoFileSurvivesARoundTrip()
    {
        string original = ReadDemoText();
        string path     = _folder.Combine("demo.json");

        await File.WriteAllTextAsync(path, original, TestContext.Current.CancellationToken);

        ErrorOr<OpenedGraph> loaded = await Store().LoadAsync(new GraphLocation(path), CancellationToken.None);

        loaded.IsError.ShouldBeFalse();

        string saved = _folder.Combine("saved.json");

        (await Store().SaveAsync(loaded.Value.Document, new GraphLocation(saved), CancellationToken.None)).IsError.ShouldBeFalse();

        using JsonDocument before = JsonDocument.Parse(original);
        using JsonDocument after  = JsonDocument.Parse(await File.ReadAllTextAsync(saved, TestContext.Current.CancellationToken));

        foreach (string property in new[] { "tags", "edges", "layout" })
        {
            JsonElement.DeepEquals(before.RootElement.GetProperty(property), after.RootElement.GetProperty(property)).ShouldBeTrue(property);
        }
    }

    [ Fact ]
    public async Task OldPropertiesAreNotWrittenBack()
    {
        string path = _folder.Combine("old.json");
        string json = GraphJson.File(GraphJson.Tag("1", "A") + "," + GraphJson.Tag("2", "B"), GraphJson.Edge("1", "2"))
                               .Replace("\"version\":1", "\"version\":1,\"positions\":{\"1\":{\"x\":1,\"y\":2}},\"entryCount\":7");

        await File.WriteAllTextAsync(path, json, TestContext.Current.CancellationToken);

        ErrorOr<OpenedGraph> loaded = await Store().LoadAsync(new GraphLocation(path), CancellationToken.None);

        loaded.IsError.ShouldBeFalse();

        string saved = _folder.Combine("saved.json");

        await Store().SaveAsync(loaded.Value.Document, new GraphLocation(saved), CancellationToken.None);

        string text = await File.ReadAllTextAsync(saved, TestContext.Current.CancellationToken);

        text.ShouldNotContain("positions");
        text.ShouldNotContain("entryCount");
    }

    [ Fact ]
    public async Task ANullLayoutRoundTrips()
    {
        GraphLocation location = new(_folder.Combine("graph.json"));

        await Store().SaveAsync(new GraphDocument(TagGraph.From([ new Tag { Id = 1, Name = "A" } ], []), null), location, CancellationToken.None);

        (await File.ReadAllTextAsync(location.Path, TestContext.Current.CancellationToken)).ShouldNotContain("layout");

        ErrorOr<OpenedGraph> loaded = await Store().LoadAsync(location, CancellationToken.None);

        loaded.IsError.ShouldBeFalse();
        loaded.Value.Document.Layout.ShouldBeNull();
    }

    [ Fact ]
    public async Task SavingReplacesTheFile()
    {
        GraphLocation location = new(_folder.Combine("graph.json"));

        await File.WriteAllTextAsync(location.Path, new string('x', 100_000), TestContext.Current.CancellationToken);

        (await Store().SaveAsync(new GraphDocument(TagGraph.Empty, null), location, CancellationToken.None)).IsError.ShouldBeFalse();

        (await File.ReadAllTextAsync(location.Path, TestContext.Current.CancellationToken)).ShouldNotContain("xxx");
        Directory.GetFileSystemEntries(_folder.Path).ShouldBe([ location.Path ]);
    }

    [ Theory ]
    [ InlineData("readonly") ]
    [ InlineData("locked") ]
    public async Task AFailedSaveKeepsTheOldFile(string how)
    {
        GraphLocation location = new(_folder.Combine("graph.json"));

        await File.WriteAllTextAsync(location.Path, "old content", TestContext.Current.CancellationToken);

        FileStream? held = null;

        if (how == "readonly")
        {
            File.SetAttributes(location.Path, FileAttributes.ReadOnly);
        }
        else
        {
            held = new FileStream(location.Path, FileMode.Open, FileAccess.Read, FileShare.None);
        }

        ErrorOr<Success> result;

        try
        {
            result = await Store().SaveAsync(new GraphDocument(TagGraph.Empty, null), location, CancellationToken.None);
        }
        finally
        {
            held?.Dispose();
        }

        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("GraphFile.WriteFailed");
        ((string) result.FirstError.Metadata![ GraphFileErrors.ReasonKey ]).ShouldNotBeNullOrWhiteSpace();
        (await File.ReadAllTextAsync(location.Path, TestContext.Current.CancellationToken)).ShouldBe("old content");
        Directory.GetFiles(_folder.Path, "*.tmp").ShouldBeEmpty();
    }

    [ Fact ]
    public async Task SavingToAMissingFolderFails()
    {
        GraphLocation location = new(_folder.Combine(Path.Combine("missing", "graph.json")));

        ErrorOr<Success> result = await Store().SaveAsync(new GraphDocument(TagGraph.Empty, null), location, CancellationToken.None);

        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("GraphFile.WriteFailed");
        ((string) result.FirstError.Metadata![ GraphFileErrors.ReasonKey ]).ShouldNotContain(".tmp");
    }

    [ Fact ]
    public async Task ACancelledSaveKeepsTheOldFile()
    {
        GraphLocation location = new(_folder.Combine("graph.json"));

        await File.WriteAllTextAsync(location.Path, "old content", TestContext.Current.CancellationToken);

        using CancellationTokenSource source = new();

        await source.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(async () => await Store().SaveAsync(new GraphDocument(TagGraph.Empty, null), location, source.Token));

        (await File.ReadAllTextAsync(location.Path, TestContext.Current.CancellationToken)).ShouldBe("old content");
        Directory.GetFiles(_folder.Path, "*.tmp").ShouldBeEmpty();
    }

    [ Fact ]
    public async Task UnreadableFilesFail()
    {
        string missing = _folder.Combine("missing.json");
        string folder  = _folder.Combine("folder.json");
        string locked  = _folder.Combine("locked.json");

        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(locked, GraphJson.File(""), TestContext.Current.CancellationToken);

        await AssertReadFailedAsync(missing);
        await AssertReadFailedAsync(folder);

        await using FileStream held = new(locked, FileMode.Open, FileAccess.Read, FileShare.None);

        await AssertReadFailedAsync(locked);
    }

    [ Fact ]
    public void DescribesItself()
    {
        Store().Describe().ShouldBe(new GraphStoreDescription("json", "*.json", "tag-graph.json"));
    }

    [ Fact ]
    public async Task SavingIgnoresTheCulture()
    {
        CultureInfo original = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("ar-SA");

            GraphLocation location = new(_folder.Combine("graph.json"));

            (await Store().SaveAsync(new GraphDocument(TagGraph.Empty, null), location, CancellationToken.None)).IsError.ShouldBeFalse();

            (await File.ReadAllTextAsync(location.Path, TestContext.Current.CancellationToken)).ShouldContain("\"savedAt\": \"2026-12-09T11:20:02.500Z\"");
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    private static string ReadDemoText()
    {
        using Stream stream = typeof(EmbeddedDemoGraphSource).Assembly.GetManifestResourceStream("demo-tag-graph.json")!;
        using StreamReader reader = new(stream, Encoding.UTF8);

        return reader.ReadToEnd();
    }

    private static JsonGraphStore Store() => new(new FileSystem(), new FixedTimeProvider(SavedAt));

    private static async Task AssertReadFailedAsync(string path)
    {
        ErrorOr<OpenedGraph> result = await Store().LoadAsync(new GraphLocation(path), CancellationToken.None);

        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("GraphFile.ReadFailed");
        ((string) result.FirstError.Metadata![ GraphFileErrors.ReasonKey ]).ShouldNotBeNullOrWhiteSpace();
    }
}
