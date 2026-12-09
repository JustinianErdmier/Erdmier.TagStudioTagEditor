using System.Globalization;

namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Search;

public sealed class TagSearchTests
{
    private static TagGraph Sample() => TagGraph.From(
    [
        new Tag { Id = 1, Name = "Alpha" },
        new Tag { Id = 2, Name = "Bravo", Shorthand = "Brv" },
        new Tag { Id = 3, Name = "Charlie", Aliases = [ "Chuck" ] },
        new Tag { Id = 4, Name = "Delta", DisambiguationId = 1 },
        new Tag { Id = 5, Name = "Jinx" }
    ],
    [ new TagLink(4, 1) ]);

    [ Theory ]
    [ InlineData("bravo", new[] { 2 }) ]       // name
    [ InlineData("(ALPHA)", new[] { 4 }) ]     // display name only: Delta (Alpha)
    [ InlineData("BRV", new[] { 2 }) ]         // shorthand
    [ InlineData("CHUCK", new[] { 3 }) ]       // alias
    [ InlineData("ALPH", new[] { 1, 4 }) ]     // name, and Delta's display name
    public void FindsByEachField(string query, int[] expected)
    {
        TagSearch.Find(Sample(), query, false).Matches.ShouldBe(expected, ignoreOrder: true);
    }

    [ Fact ]
    public void TagZeroCanBeFound()
    {
        TagSearch.Find(DemoGraph.Load(), "Archived", false).Matches.ShouldBe([ 0 ]);
    }

    [ Fact ]
    public void TheQueryIsTrimmed()
    {
        TagSearch.Find(Sample(), "  jinx ", false).Matches.ShouldBe([ 5 ]);
    }

    [ Theory ]
    [ InlineData("") ]
    [ InlineData("  ") ]
    public void ABlankQueryMatchesNothing(string query)
    {
        TagSearchResult result = TagSearch.Find(Sample(), query, true);

        result.Matches.ShouldBeEmpty();
        result.ChildTags.ShouldBeEmpty();
    }

    [ Fact ]
    public void ChildTagsAreListedApart()
    {
        TagGraph graph = Graphs.Of([ Graphs.Tag(1, "Match one"), Graphs.Tag(2, "Other"), Graphs.Tag(3, "Match three"), Graphs.Tag(4, "Far") ], (2, 1), (3, 2), (4, 2));

        TagSearchResult on = TagSearch.Find(graph, "match", true);

        on.Matches.ShouldBe([ 1, 3 ], ignoreOrder: true);
        on.ChildTags.ShouldBe([ 2, 4 ], ignoreOrder: true); // 4 is two links below match 1
        TagSearch.Find(graph, "match", false).ChildTags.ShouldBeEmpty();
    }

    [ Fact ]
    public void QueryIsLiteral()
    {
        TagGraph graph = DemoGraph.Load();

        TagSearch.Find(graph, "(fnaf)", false).Matches.ShouldBe([ 1006 ]);
        TagSearch.Find(graph, ".*", false).Matches.ShouldBeEmpty();
    }

    [ Fact ]
    public void SearchIgnoresTheCulture()
    {
        CultureInfo original = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

            TagGraph graph = Graphs.Of([ Graphs.Tag(1, "ICON") ]);

            TagSearch.Find(graph, "i", false).Matches.ShouldBe([ 1 ]);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }
}
