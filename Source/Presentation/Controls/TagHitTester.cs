namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>Finds the tag under a point, through a grid so that a click does not look at every tag. It belongs to the UI thread.</summary>
internal sealed class TagHitTester
{
    private const double CellSize = 128;

    private readonly GraphScene    _scene;
    private readonly SpatialGrid   _grid = new(CellSize);
    private readonly List<int>     _found = [];

    /// <summary>Indexes the tags of a scene.</summary>
    /// <param name="scene">The scene.</param>
    public TagHitTester(GraphScene scene)
    {
        _scene = scene;

        for (int index = 0; index < scene.Graph.Tags.Count; index++)
        {
            int id = scene.Graph.Tags[index].Id;

            if (scene.Positions.TryGetValue(id, out Point2 centre) && scene.Sizes.TryGetValue(id, out NodeSize size))
            {
                _grid.Set(index, centre.X - size.Width / 2, centre.Y - size.Height / 2, centre.X + size.Width / 2, centre.Y + size.Height / 2);
            }
        }
    }

    /// <summary>Finds the tag at a point.</summary>
    /// <param name="graphPoint">The point, in graph coordinates.</param>
    /// <returns>The ID of the last tag, in <see cref="TagGraph.Tags" /> order, whose outline holds the point; <c>null</c> when there is none.</returns>
    public int? TagAt(Point2 graphPoint)
    {
        _grid.Collect(graphPoint.X, graphPoint.Y, graphPoint.X, graphPoint.Y, -1, _found);

        for (int slot = _found.Count - 1; slot >= 0; slot--)
        {
            Tag tag = _scene.Graph.Tags[_found[slot]];

            if (TagOutline.Contains(graphPoint, _scene.Positions[tag.Id], _scene.Sizes[tag.Id], TagOutline.CornerOf(tag, _scene.Sizes[tag.Id]), 0))
            {
                return tag.Id;
            }
        }

        return null;
    }
}
