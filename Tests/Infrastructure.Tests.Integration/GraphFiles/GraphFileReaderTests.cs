using System.Text;

namespace Erdmier.TagStudioTagEditor.Infrastructure.Tests.Integration.GraphFiles;

public sealed class GraphFileReaderTests
{
    private const string Example = """
        {
          "format": "tagstudio-tag-graph",
          "version": 1,
          "savedAt": "2026-12-09T13:20:02.000Z",
          "layout": "Force-Directed",
          "tags": [
            { "id": 1006, "name": "Freddy", "shorthand": "FF", "aliases": ["Freddy Fazbear"],
              "isCategory": true, "isHidden": true, "disambiguationId": 1007, "exclusionIds": [4, 5] },
            { "id": 1007, "name": "Five Nights", "shorthand": "", "aliases": [], "isCategory": false, "isHidden": false, "exclusionIds": [] }
          ],
          "edges": [ { "from": 1006, "to": 1007 } ]
        }
        """;

    [ Fact ]
    public async Task ReadsEveryField()
    {
        ErrorOr<OpenedGraph> result = await GraphJson.ReadAsync(Example);

        result.IsError.ShouldBeFalse();
        OpenedGraph opened = result.Value;
        opened.Repairs.ShouldBeEmpty();
        opened.Document.Layout.ShouldBe(LayoutKind.ForceDirected);
        opened.Document.Preserved.ShouldBeNull();
        opened.Document.Graph.Links.ShouldBe([ new TagLink(1006, 1007) ]);

        Tag freddy = opened.Document.Graph.Tags[ 0 ];
        freddy.Id.ShouldBe(1006);
        freddy.Name.ShouldBe("Freddy");
        freddy.Shorthand.ShouldBe("FF");
        freddy.Aliases.ShouldBe([ "Freddy Fazbear" ]);
        freddy.IsCategory.ShouldBeTrue();
        freddy.IsHidden.ShouldBeTrue();
        freddy.DisambiguationId.ShouldBe(1007);
        freddy.ExclusionIds.ShouldBe([ 4, 5 ]);
        opened.Document.Graph.Tags[ 1 ].Name.ShouldBe("Five Nights");
    }

    [ Fact ]
    public async Task OrderIsKept()
    {
        string json = GraphJson.File($"{GraphJson.Tag("5", "E")},{GraphJson.Tag("3", "C")},{GraphJson.Tag("9", "I")}",
                                     $"{GraphJson.Edge("9", "3")},{GraphJson.Edge("5", "3")}");

        OpenedGraph opened = (await GraphJson.ReadAsync(json)).Value;

        opened.Document.Graph.Tags.Select(tag => tag.Id).ShouldBe([ 5, 3, 9 ]);
        opened.Document.Graph.Links.ShouldBe([ new TagLink(9, 3), new TagLink(5, 3) ]);
    }

    [ Theory ]
    [ InlineData("", "GraphFile.NotJson") ]
    [ InlineData("{", "GraphFile.NotJson") ]
    [ InlineData("{\"format\":\"tagstudio-tag-graph\",}", "GraphFile.NotJson") ]
    [ InlineData("[]", "GraphFile.WrongFormat") ]
    [ InlineData("null", "GraphFile.WrongFormat") ]
    [ InlineData("{}", "GraphFile.WrongFormat") ]
    [ InlineData("{\"format\":\"other\",\"version\":1,\"tags\":[]}", "GraphFile.WrongFormat") ]
    [ InlineData("{\"format\":\"tagstudio-tag-graph\",\"version\":2,\"tags\":[]}", "GraphFile.NewerVersion") ]
    [ InlineData("{\"format\":\"tagstudio-tag-graph\",\"version\":\"1\",\"tags\":[]}", "GraphFile.NewerVersion") ]
    [ InlineData("{\"format\":\"tagstudio-tag-graph\",\"tags\":[]}", "GraphFile.NewerVersion") ]
    [ InlineData("{\"format\":\"other\",\"version\":2}", "GraphFile.WrongFormat") ]
    [ InlineData("{\"format\":\"tagstudio-tag-graph\",\"version\":2}", "GraphFile.NewerVersion") ]
    [ InlineData("{\"format\":\"tagstudio-tag-graph\",\"version\":1}", "GraphFile.NoTags") ]
    [ InlineData("{\"format\":\"tagstudio-tag-graph\",\"version\":1,\"tags\":{}}", "GraphFile.NoTags") ]
    public async Task RefusalsHaveTheirCodes(string json, string code)
    {
        ErrorOr<OpenedGraph> result = await GraphJson.ReadAsync(json);

        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe(code);
        result.FirstError.Type.ShouldBe(ErrorType.Validation);
    }

    [ Fact ]
    public async Task TwoTagsWithTheSameIdAreRefused()
    {
        ErrorOr<OpenedGraph> result = await GraphJson.ReadAsync(GraphJson.File($"{GraphJson.Tag("7", "A")},{GraphJson.Tag("7", "B")}"));

        result.FirstError.Code.ShouldBe("GraphFile.DuplicateId");
    }

    [ Fact ]
    public async Task RefusalsCarryTheirParameters()
    {
        ErrorOr<OpenedGraph> two     = await GraphJson.ReadAsync(GraphJson.File("", version: "2"));
        ErrorOr<OpenedGraph> text    = await GraphJson.ReadAsync(GraphJson.File("", version: "\"1\""));
        ErrorOr<OpenedGraph> missing = await GraphJson.ReadAsync("{\"format\":\"tagstudio-tag-graph\",\"tags\":[]}");
        ErrorOr<OpenedGraph> dup     = await GraphJson.ReadAsync(GraphJson.File($"{GraphJson.Tag("7", "A")},{GraphJson.Tag("7", "B")}"));

        two.FirstError.Metadata![ GraphFileErrors.VersionKey ].ShouldBe("2");
        text.FirstError.Metadata![ GraphFileErrors.VersionKey ].ShouldBe("unknown");
        missing.FirstError.Metadata![ GraphFileErrors.VersionKey ].ShouldBe("unknown");
        dup.FirstError.Metadata![ GraphFileErrors.IdKey ].ShouldBe(7);
    }

    [ Theory ]
    [ InlineData("0") ]
    [ InlineData("1.0") ]
    public async Task OlderVersionsOpen(string version)
    {
        ErrorOr<OpenedGraph> result = await GraphJson.ReadAsync(GraphJson.File(GraphJson.Tag("1", "A"), version: version));

        result.IsError.ShouldBeFalse();
    }

    [ Theory ]
    [ InlineData("\"Spiral\"") ]
    [ InlineData("3") ]
    [ InlineData(null) ]
    public async Task AnUnknownLayoutIsNull(string? layout)
    {
        OpenedGraph opened = (await GraphJson.ReadAsync(GraphJson.File(GraphJson.Tag("1", "A"), layout: layout))).Value;

        opened.Document.Layout.ShouldBeNull();
    }

    [ Fact ]
    public async Task UnknownPropertiesAreIgnored()
    {
        string json = "{\"format\":\"tagstudio-tag-graph\",\"version\":1,\"positions\":{\"1\":[1,2]},\"tags\":[" +
                      GraphJson.Tag("1", "A", "\"entryCount\":4") + "]}";

        ErrorOr<OpenedGraph> result = await GraphJson.ReadAsync(json);

        result.IsError.ShouldBeFalse();
        result.Value.Repairs.ShouldBeEmpty();
        result.Value.Document.Graph.Tags.Count.ShouldBe(1);
    }

    [ Fact ]
    public async Task AByteOrderMarkIsAccepted()
    {
        byte[] bytes = [ .. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(GraphJson.File(GraphJson.Tag("1", "A"))) ];

        ErrorOr<OpenedGraph> result = await GraphJson.ReadAsync(bytes);

        result.IsError.ShouldBeFalse();
    }

    [ Fact ]
    public async Task UndecodableTextIsRefused()
    {
        byte[] prefix = Encoding.UTF8.GetBytes("{\"format\":\"tagstudio-tag-graph\",\"version\":1,\"tags\":[{\"id\":1,\"name\":\"");
        byte[] suffix = Encoding.UTF8.GetBytes("\"}]}");

        ErrorOr<OpenedGraph> badByte  = await GraphJson.ReadAsync([ .. prefix, 0xFF, .. suffix ]);
        ErrorOr<OpenedGraph> surrogate = await GraphJson.ReadAsync(GraphJson.File(GraphJson.Tag("1", "\\ud800")));

        badByte.FirstError.ShouldBe(GraphFileErrors.NotJson);
        surrogate.FirstError.ShouldBe(GraphFileErrors.NotJson);
    }

    [ Fact ]
    public async Task IntegersInAnyNotationAreRead()
    {
        string tags = GraphJson.Tag("1006.0", "A", "\"exclusionIds\":[1e3],\"disambiguationId\":1e3") + "," + GraphJson.Tag("1e3", "B");
        string json = GraphJson.File(tags, GraphJson.Edge("1006.0", "1e3"));

        OpenedGraph opened = (await GraphJson.ReadAsync(json)).Value;

        opened.Repairs.ShouldBeEmpty();
        opened.Document.Graph.Tags.Select(tag => tag.Id).ShouldBe([ 1006, 1000 ]);
        opened.Document.Graph.Links.ShouldBe([ new TagLink(1006, 1000) ]);
        opened.Document.Graph.Tags[ 0 ].ExclusionIds.ShouldBe([ 1000 ]);
        opened.Document.Graph.Tags[ 0 ].DisambiguationId.ShouldBe(1000);
    }

    [ Fact ]
    public async Task AFileWithNoTagsOpens()
    {
        ErrorOr<OpenedGraph> result = await GraphJson.ReadAsync(GraphJson.File(""));

        result.IsError.ShouldBeFalse();
        result.Value.Document.Graph.Tags.ShouldBeEmpty();
        result.Value.Document.Graph.Links.ShouldBeEmpty();
    }
}