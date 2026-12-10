namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>A link as the canvas draws it: its curve for the scene, and its line and arrowhead for the zoom they were last worked out at. It belongs to the UI thread.</summary>
internal sealed class DrawnLink
{
    private const double ArrowLength = 11;
    private const double ArrowHalfAngle = 0.42;

    // How far the line runs into the arrowhead, so that the head covers the line's end.
    private const double ArrowOverlap = 0.3;

    private const int StepsPerSpan = 28;

    // How far the line may stray from the curve, in screen pixels.
    private const double Tolerance = 0.2;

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

    /// <summary>Points along the line, once <see cref="Prepare" /> has worked it out; empty when it is too short to show.</summary>
    public IReadOnlyList<Point2> Line { get; private set; } = [];

    /// <summary>The arrowhead's tip and its other two corners, once <see cref="Prepare" /> has worked it out; empty when the link has none.</summary>
    public IReadOnlyList<Point2> Arrow { get; private set; } = [];

    /// <summary>Works out the shapes, unless they are already worked out for this zoom and arrowhead.</summary>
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

        Line = lineEnd > Path.Start ? BuildLine(Path.Start, lineEnd, Tolerance / zoom) : [];
        Arrow = withArrow ? BuildArrow(baseU, end, length) : [];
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

    private IReadOnlyList<Point2> BuildLine(double from, double to, double tolerance)
    {
        bool routed = _route is { Count: > 0 };

        // A link with no route is one quadratic curve, and n steps bring the line n² times nearer to it. How near one step is, its middle tells.
        int steps = routed
            ? StepsPerSpan * (_route!.Count + 1)
            : Math.Max(1, (int) Math.Ceiling(Math.Sqrt(Stray(Path!.PointAt((from + to) / 2), Path.PointAt(from), Path.PointAt(to)) / tolerance)));

        Point2[] points = new Point2[ steps + 1 ];

        for (int i = 0; i <= steps; i++)
        {
            points[ i ] = Path!.PointAt(from + (to - from) * i / steps);
        }

        return routed ? Simplified(points, tolerance) : points;
    }

    // A spline runs nearly straight between most waypoints, where it needs few points.
    private static List<Point2> Simplified(Point2[] points, double tolerance)
    {
        List<Point2> result = [ points[ 0 ] ];

        int kept = 0;

        for (int i = 2; i < points.Length; i++)
        {
            Point2 start = points[ kept ];
            Point2 end = points[ i ];

            if (points[ (kept + 1)..i ].Any(point => Stray(point, start, end) > tolerance))
            {
                kept = i - 1;
                result.Add(points[ kept ]);
            }
        }

        result.Add(points[ ^1 ]);

        return result;
    }

    // How far a point lies from the straight line through two others.
    private static double Stray(Point2 point, Point2 a, Point2 b)
    {
        double dx = b.X - a.X;
        double dy = b.Y - a.Y;
        double length = Math.Sqrt(dx * dx + dy * dy);

        return length == 0 ? 0 : Math.Abs(dx * (point.Y - a.Y) - dy * (point.X - a.X)) / length;
    }

    private Point2[] BuildArrow(double baseU, double end, double length)
    {
        Point2 tip = Path!.PointAt(end);
        Point2 back = Path.PointAt(baseU);

        double angle = Math.Atan2(tip.Y - back.Y, tip.X - back.X);

        return
        [
            tip,
            new Point2(tip.X - length * Math.Cos(angle - ArrowHalfAngle), tip.Y - length * Math.Sin(angle - ArrowHalfAngle)),
            new Point2(tip.X - length * Math.Cos(angle + ArrowHalfAngle), tip.Y - length * Math.Sin(angle + ArrowHalfAngle))
        ];
    }
}
