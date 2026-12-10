namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>The shape of a drawn link: always curved, and the same for drawing and for the layouts that clear lines.</summary>
public static class LinkGeometry
{
    internal const double BendFactor = 0.15;
    private const double MaximumBend = 60;

    /// <summary>The control point of the quadratic curve from a child to its parent. It bends left of the way the link goes, by <c>min(0.15 × length, 60)</c>.</summary>
    /// <param name="child">The child's end.</param>
    /// <param name="parent">The parent's end.</param>
    /// <returns>The control point. A link of no length does not bend.</returns>
    public static Point2 ControlPoint(Point2 child, Point2 parent)
    {
        double dx = parent.X - child.X;
        double dy = parent.Y - child.Y;
        double length = Math.Sqrt(dx * dx + dy * dy);

        if (length == 0)
        {
            length = 1;
        }

        double bend = Math.Min(length * BendFactor, MaximumBend);

        return new Point2((child.X + parent.X) / 2 - dy / length * bend, (child.Y + parent.Y) / 2 + dx / length * bend);
    }

    /// <summary>The point at <paramref name="u" /> along a link as drawn: a smooth curve through the waypoints when there are any, otherwise the single curve.</summary>
    /// <param name="child">The child's end.</param>
    /// <param name="parent">The parent's end.</param>
    /// <param name="route">The waypoints from the child's end to the parent's, without the two ends; <c>null</c> or empty for the single curve.</param>
    /// <param name="u">How far along the link, from 0 at the child to 1 at the parent.</param>
    /// <returns>The point.</returns>
    public static Point2 PointAt(Point2 child, Point2 parent, IReadOnlyList<Point2>? route, double u)
    {
        if (route is null || route.Count == 0)
        {
            Point2 control = ControlPoint(child, parent);
            double m = 1 - u;

            return new Point2(
                m * m * child.X + 2 * m * u * control.X + u * u * parent.X,
                m * m * child.Y + 2 * m * u * control.Y + u * u * parent.Y);
        }

        // A Catmull-Rom curve through the child, every waypoint and the parent, numbered 0 to n.
        int    n = route.Count + 1;
        double f = Math.Min(n - 1e-9, Math.Max(0, u * n));
        int    i = (int) Math.Floor(f);
        double t = f - i;
        double t2 = t * t;
        double t3 = t2 * t;

        Point2 p0 = Node(child, parent, route, Math.Max(0, i - 1));
        Point2 p1 = Node(child, parent, route, i);
        Point2 p2 = Node(child, parent, route, i + 1);
        Point2 p3 = Node(child, parent, route, Math.Min(n, i + 2));

        return new Point2(
            Spline(p0.X, p1.X, p2.X, p3.X, t, t2, t3),
            Spline(p0.Y, p1.Y, p2.Y, p3.Y, t, t2, t3));
    }

    private static Point2 Node(Point2 child, Point2 parent, IReadOnlyList<Point2> route, int index)
    {
        if (index == 0)
        {
            return child;
        }

        return index > route.Count ? parent : route[index - 1];
    }

    private static double Spline(double p0, double p1, double p2, double p3, double t, double t2, double t3)
    {
        return 0.5 * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3);
    }
}
