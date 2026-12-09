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

    [ Fact ]
    public void FindsByEachField()
    {
        TagGraph graph = Sample();

        TagSearch.Find(graph, "ALPH", false).Matches.ShouldBe([ 1, 4 ], ignoreOrder: true); // name, and Delta's display name "Delta (Alpha)"
        TagSearch.Find(graph, "(ALPHA)", false).Matches.ShouldBe([ 4 ]);                    // display name only
        TagSearch.Find(graph, "BRV", false).Matches.ShouldBe([ 2 ]);                        // shorthand
        TagSearch.Find(graph, "CHUCK", false).Matches.ShouldBe([ 3 ]);                      // alias
        TagSearch.Find(graph, "bravo", false).Matches.ShouldBe([ 2 ]);                      // name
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
        TagGraph graph = Graphs.Of([ Graphs.Tag(1, "Match one"), Graphs.Tag(2, "Other"), Graphs.Tag(3, "Match three") ], (2, 1), (3, 2));

        TagSearchResult on = TagSearch.Find(graph, "match", true);

        on.Matches.ShouldBe([ 1, 3 ], ignoreOrder: true);
        on.ChildTags.ShouldBe([ 2 ]);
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
