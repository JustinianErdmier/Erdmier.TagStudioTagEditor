namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>What the canvas draws for one scene, in draw order. It is built once per scene, and panning, zooming and highlighting leave it alone.</summary>
internal sealed class SceneDrawing
{
    /// <summary>Works out every tag and link the scene shows.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="palette">The brushes the labels are made with.</param>
    public SceneDrawing(GraphScene scene, GraphPalette palette)
    {
        List<DrawnTag> tags = [];
        List<DrawnLink> links = [];

        foreach (Tag tag in scene.Graph.Tags)
        {
            if (scene.Positions.TryGetValue(tag.Id, out Point2 centre) && scene.Sizes.TryGetValue(tag.Id, out NodeSize size))
            {
                tags.Add(new DrawnTag(tag, scene.Names.TryGetValue(tag.Id, out string? name) ? name : tag.Name, centre, size, palette));
            }
        }

        foreach (TagLink link in scene.Graph.Links)
        {
            DrawnLink drawn = new(scene, link);

            if (drawn.Path is not null)
            {
                links.Add(drawn);
            }
        }

        Tags = tags;
        Links = links;
    }

    /// <summary>The tags that have a position and a size, in the graph's order: the last is drawn on top.</summary>
    public IReadOnlyList<DrawnTag> Tags { get; }

    /// <summary>The links that have a curve to draw.</summary>
    public IReadOnlyList<DrawnLink> Links { get; }
}
