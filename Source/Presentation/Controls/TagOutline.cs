namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>The outline of a tag on the canvas: a rounded rectangle.</summary>
internal static class TagOutline
{
    /// <summary>A category's corner radius.</summary>
    public const double CategoryCorner = 5;

    /// <summary>A tag's corner radius.</summary>
    /// <param name="tag">The tag.</param>
    /// <param name="size">Its size.</param>
    /// <returns>5 for a category, otherwise half the height.</returns>
    public static double CornerOf(Tag tag, NodeSize size) => tag.IsCategory ? CategoryCorner : size.Height / 2;

    /// <summary>Whether a point is inside a tag's outline.</summary>
    /// <param name="point">The point.</param>
    /// <param name="centre">The tag's centre.</param>
    /// <param name="size">The tag's size.</param>
    /// <param name="corner">The corner radius.</param>
    /// <param name="margin">How far to grow the outline on every side; its corners grow with it, up to the half-sizes.</param>
    /// <returns><c>true</c> when the point is inside or on the outline.</returns>
    public static bool Contains(Point2 point, Point2 centre, NodeSize size, double corner, double margin)
    {
        double halfWidth = size.Width / 2 + margin;
        double halfHeight = size.Height / 2 + margin;
        double dx = Math.Abs(point.X - centre.X);
        double dy = Math.Abs(point.Y - centre.Y);

        if (dx > halfWidth || dy > halfHeight)
        {
            return false;
        }

        double radius = Math.Min(corner + margin, Math.Min(halfWidth, halfHeight));

        if (dx <= halfWidth - radius || dy <= halfHeight - radius)
        {
            return true;
        }

        double ex = dx - (halfWidth - radius);
        double ey = dy - (halfHeight - radius);

        return ex * ex + ey * ey <= radius * radius;
    }
}
