namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>A link as the canvas draws it: its curve for the scene, and the shapes of its line and arrowhead for the zoom they were last built at. It belongs to the UI thread.</summary>
internal sealed class DrawnLink
{
    private const double ArrowLength = 11;
    private const double ArrowHalfAngle = 0.42;

    // How far the line runs into the arrowhead, so that the head covers the line's end.
    private const double ArrowOverlap = 0.3;

    private const int StepsPerSpan = 28;

    private readonly IReadOnlyList<Point2>? _route;

    private double _zoom = double.NaN;
    private bool   _hasArrow;

    /// <summary>Works out a link's curve, or finds there is nothing to draw.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="link">The link.</param>
    public DrawnLink(GraphScene scene, TagLink link)
    {
        Link = link;
        Path = LinkPath.Create(scene, link);
        IsDisambiguating = scene.Graph.ById.TryGetValue(link.ChildId, out Tag? child) && child.DisambiguationId == link.ParentId;

        if (Path is null)
        {
            return;
        }

        scene.Routes.TryGetValue(link, out _route);

        Bounds = BoundsOf(Path, scene.Positions[ link.ChildId ], scene.Positions[ link.ParentId ], _route);
    }

    /// <summary>The link.</summary>
    public TagLink Link { get; }

    /// <summary>The link's curve, or <c>null</c> when nothing is drawn.</summary>
    public LinkPath? Path { get; }

    /// <summary>Whether the link is the child's disambiguating one, and so dashed.</summary>
    public bool IsDisambiguating { get; }

    /// <summary>A box that holds the whole link, in graph coordinates.</summary>
    public Rect Bounds { get; }

    /// <summary>The line, once <see cref="Prepare" /> has built it; <c>null</c> when it is too short to show.</summary>
    public StreamGeometry? Line { get; private set; }

    /// <summary>The arrowhead, once <see cref="Prepare" /> has built it; <c>null</c> when the link has none.</summary>
    public StreamGeometry? Arrow { get; private set; }

    /// <summary>Builds the shapes, unless they are already built for this zoom and arrowhead.</summary>
    /// <param name="zoom">The zoom: the arrowhead is 11 px on the screen, so <c>11 / zoom</c> in graph units.</param>
    /// <param name="withArrow">Whether the link has an arrowhead.</param>
    public void Prepare(double zoom, bool withArrow)
    {
        if (Path is null || (zoom == _zoom && withArrow == _hasArrow))
        {
            return;
        }

        _zoom = zoom;
        _hasArrow = withArrow;

        double length = ArrowLength / zoom;
        double end = Path.End;
        double baseU = withArrow ? Path.ArrowBase(length) : end;
        double lineEnd = withArrow ? baseU + (end - baseU) * ArrowOverlap : end;

        Line = lineEnd > Path.Start ? BuildLine(Path.Start, lineEnd) : null;
        Arrow = withArrow ? BuildArrow(baseU, end, length) : null;
    }

    // An unrouted link is a quadratic curve, which stays inside the hull of its three points. A routed link's spline can swing far past its waypoints, so its box is taken
    // from the points the line is drawn through.
    private static Rect BoundsOf(LinkPath path, Point2 child, Point2 parent, IReadOnlyList<Point2>? route)
    {
        if (route is not { Count: > 0 })
        {
            Point2 control = LinkGeometry.ControlPoint(child, parent);

            return Hull(child, control, parent);
        }

        int steps = StepsPerSpan * (route.Count + 1);

        double left = double.MaxValue;
        double top = double.MaxValue;
        double right = double.MinValue;
        double bottom = double.MinValue;

        for (int i = 0; i <= steps; i++)
        {
            Point2 point = path.PointAt((double) i / steps);

            left = Math.Min(left, point.X);
            top = Math.Min(top, point.Y);
            right = Math.Max(right, point.X);
            bottom = Math.Max(bottom, point.Y);
        }

        return new Rect(left, top, right - left, bottom - top);
    }

    private static Rect Hull(Point2 a, Point2 b, Point2 c)
    {
        double left = Math.Min(a.X, Math.Min(b.X, c.X));
        double top = Math.Min(a.Y, Math.Min(b.Y, c.Y));

        return new Rect(left, top, Math.Max(a.X, Math.Max(b.X, c.X)) - left, Math.Max(a.Y, Math.Max(b.Y, c.Y)) - top);
    }

    private StreamGeometry BuildLine(double from, double to)
    {
        StreamGeometry geometry = new();

        using StreamGeometryContext context = geometry.Open();

        Point2 start = Path!.PointAt(from);

        context.BeginFigure(new Point(start.X, start.Y), false);

        if (_route is { Count: > 0 })
        {
            int steps = StepsPerSpan * (_route.Count + 1);

            for (int i = 1; i <= steps; i++)
            {
                Point2 point = Path.PointAt(from + (to - from) * i / steps);

                context.LineTo(new Point(point.X, point.Y));
            }
        }
        else
        {
            // A link with no route is one quadratic curve, so the part of it between two parameters is another: its control point lies on the tangent at the first.
            Point2 child = Path.PointAt(0);
            Point2 parent = Path.PointAt(1);
            Point2 control = LinkGeometry.ControlPoint(child, parent);
            Point2 end = Path.PointAt(to);

            double reach = to - from;
            double dx = (1 - from) * (control.X - child.X) + from * (parent.X - control.X);
            double dy = (1 - from) * (control.Y - child.Y) + from * (parent.Y - control.Y);

            context.QuadraticBezierTo(new Point(start.X + reach * dx, start.Y + reach * dy), new Point(end.X, end.Y));
        }

        context.EndFigure(false);

        return geometry;
    }

    private StreamGeometry BuildArrow(double baseU, double end, double length)
    {
        Point2 tip = Path!.PointAt(end);
        Point2 back = Path.PointAt(baseU);

        double angle = Math.Atan2(tip.Y - back.Y, tip.X - back.X);

        StreamGeometry geometry = new();

        using StreamGeometryContext context = geometry.Open();

        context.BeginFigure(new Point(tip.X, tip.Y), true);
        context.LineTo(new Point(tip.X - length * Math.Cos(angle - ArrowHalfAngle), tip.Y - length * Math.Sin(angle - ArrowHalfAngle)));
        context.LineTo(new Point(tip.X - length * Math.Cos(angle + ArrowHalfAngle), tip.Y - length * Math.Sin(angle + ArrowHalfAngle)));
        context.EndFigure(true);

        return geometry;
    }
}
