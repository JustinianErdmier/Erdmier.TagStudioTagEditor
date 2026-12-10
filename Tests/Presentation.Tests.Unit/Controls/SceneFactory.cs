namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Controls;

/// <summary>Builds small scenes for the geometry tests.</summary>
internal static class SceneFactory
{
    public static readonly NodeSize Size = new(100, 30);

    /// <summary>A scene of tags that all have <see cref="Size" />; a tag in <paramref name="categories" /> is a category, and a tag with no entry in <paramref name="positions" /> has none.</summary>
    public static GraphScene Create(
        Dictionary<int, Point2> positions,
        IEnumerable<TagLink>? links = null,
        IEnumerable<int>? categories = null,
        IEnumerable<int>? tagIds = null,
        Dictionary<TagLink, IReadOnlyList<Point2>>? routes = null)
    {
        HashSet<int> categorySet = [ ..categories ?? [] ];
        int[]        ids = [ ..tagIds ?? positions.Keys ];

        TagGraph graph = TagGraph.From(ids.Select(id => new Tag { Id = id, Name = $"Tag {id}", IsCategory = categorySet.Contains(id) }), links ?? []);

        return new GraphScene(
            graph,
            ids.ToDictionary(id => id, id => $"Tag {id}"),
            ids.ToDictionary(id => id, _ => Size),
            positions,
            routes ?? []);
    }
}
