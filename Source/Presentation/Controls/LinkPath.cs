namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>A link's drawn curve, worked out once for a layout: it runs from the child's outline to the parent's, and its tip stops 1 px outside the parent.</summary>
internal sealed class LinkPath
{
    private const double OutlineMargin = 1;
    private const int    Scan = 60;
    private const int    Refinements = 20;
    private const double ArrowStep = 0.004;

    private readonly Point2                 _child;
    private readonly Point2                 _parent;
    private readonly IReadOnlyList<Point2>? _route;

    private LinkPath(Point2 child, Point2 parent, IReadOnlyList<Point2>? route, double start, double end)
    {
        _child = child;
        _parent = parent;
        _route = route;
        Start = start;
        End = end;
    }

    /// <summary>Where the curve leaves the child's outline, as a <c>u</c> of <see cref="LinkGeometry.PointAt" />.</summary>
    public double Start { get; }

    /// <summary>Where the curve meets the parent's outline, as a <c>u</c>: the arrow's tip.</summary>
    public double End { get; }

    /// <summary>Works out a link's curve.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="link">The link.</param>
    /// <returns>The path, or <c>null</c> when there is nothing to draw: an end with no position or size, ends under 1 px apart, or tags that overlap.</returns>
    public static LinkPath? Create(GraphScene scene, TagLink link)
    {
        if (!scene.Positions.TryGetValue(link.ChildId, out Point2 child) || !scene.Positions.TryGetValue(link.ParentId, out Point2 parent)
         || !scene.Sizes.TryGetValue(link.ChildId, out NodeSize childSize) || !scene.Sizes.TryGetValue(link.ParentId, out NodeSize parentSize)
         || !scene.Graph.ById.TryGetValue(link.ChildId, out Tag? childTag) || !scene.Graph.ById.TryGetValue(link.ParentId, out Tag? parentTag))
        {
            return null;
        }

        if (Math.Sqrt((parent.X - child.X) * (parent.X - child.X) + (parent.Y - child.Y) * (parent.Y - child.Y)) < 1)
        {
            return null;
        }

        scene.Routes.TryGetValue(link, out IReadOnlyList<Point2>? route);

        double childCorner = TagOutline.CornerOf(childTag, childSize);
        double parentCorner = TagOutline.CornerOf(parentTag, parentSize);

        Point2 At(double u) => LinkGeometry.PointAt(child, parent, route, u);

        double start = Crossing(At, point => TagOutline.Contains(point, child, childSize, childCorner, OutlineMargin), false);
        double end = Crossing(At, point => !TagOutline.Contains(point, parent, parentSize, parentCorner, OutlineMargin), true);

        return end <= start ? null : new LinkPath(child, parent, route, start, end);
    }

    /// <summary>The point at <paramref name="u" /> along the whole link.</summary>
    /// <param name="u">How far along, from 0 at the child to 1 at the parent.</param>
    /// <returns>The point.</returns>
    public Point2 PointAt(double u) => LinkGeometry.PointAt(_child, _parent, _route, u);

    /// <summary>Walks back from the tip to where the curve is a given distance from it.</summary>
    /// <param name="length">The straight-line distance from the tip.</param>
    /// <returns>The <c>u</c>, or <see cref="Start" /> when the curve never gets that far from the tip.</returns>
    public double ArrowBase(double length)
    {
        Point2 tip = PointAt(End);

        double near = End;

        for (double u = End; u > Start;)
        {
            // The last step is the partial one that ends on the start.
            u = Math.Max(Start, u - ArrowStep);

            if (DistanceFrom(tip, PointAt(u)) >= length)
            {
                // The coarse step overshoots by up to a step: bisect between the last point that was too near and this one.
                double far = u;

                for (int i = 0; i < Refinements; i++)
                {
                    double middle = (far + near) / 2;

                    if (DistanceFrom(tip, PointAt(middle)) >= length)
                    {
                        far = middle;
                    }
                    else
                    {
                        near = middle;
                    }
                }

                return far;
            }

            near = u;
        }

        return Start;
    }

    private static double DistanceFrom(Point2 a, Point2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    // Finds where the test flips along the curve. Forward: the last u from 0 where the test holds (leaving a shape). From the end: the last u from 1 where it fails
    // (entering a shape). A scan of 60 steps brackets it, and 20 halvings pin it down.
    private static double Crossing(Func<double, Point2> at, Func<Point2, bool> test, bool fromEnd)
    {
        double low = 0;
        double high = 1;
        double a;
        double b;

        if (!fromEnd)
        {
            if (!test(at(low)))
            {
                return low;
            }

            double previous = low;

            for (int i = 1; ; i++)
            {
                double t = low + (high - low) * i / Scan;

                if (!test(at(t)))
                {
                    a = previous;
                    b = t;

                    break;
                }

                if (i == Scan)
                {
                    return high;
                }

                previous = t;
            }
        }
        else
        {
            if (test(at(high)))
            {
                return high;
            }

            double previous = high;

            for (int i = 1; ; i++)
            {
                double t = high - (high - low) * i / Scan;

                if (test(at(t)))
                {
                    a = t;
                    b = previous;

                    break;
                }

                if (i == Scan)
                {
                    return low;
                }

                previous = t;
            }
        }

        for (int k = 0; k < Refinements; k++)
        {
            double middle = (a + b) / 2;

            if (test(at(middle)) == test(at(a)))
            {
                a = middle;
            }
            else
            {
                b = middle;
            }
        }

        return fromEnd ? a : b;
    }
}
