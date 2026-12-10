namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>A link as the canvas draws it: its curve for the scene, and its line and arrowhead for the zoom they were last worked out at. It belongs to the UI thread.</summary>
internal sealed class DrawnLink
{
    private const double ArrowLength = 11;
    private const double ArrowHalfAngle = 0.42;

    // How far the line runs into the arrowhead, so that the head covers the line's end.
    private const double ArrowOverlap = 0.3;

    private const int StepsPerSpan = 28;

    // However large a span is on the screen, this many steps leave no corner that shows.
    private const int MaximumSteps = 28;

    // How far the line may stray from the curve, in screen pixels.
    private const double Tolerance = 0.3;

    private readonly IReadOnlyList<Point2>? _route;
    private readonly List<Point2>           _line = [];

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
    public IReadOnlyList<Point2> Line => _line;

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

        _line.Clear();

        if (lineEnd > Path.Start)
        {
            BuildLine(Path.Start, lineEnd, Tolerance / zoom);
        }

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

    // Each span, between one waypoint and the next, is a curve of its own.
    private void BuildLine(double from, double to, double tolerance)
    {
        int spans = (_route?.Count ?? 0) + 1;

        _line.Add(Path!.PointAt(from));

        for (int span = 0; span < spans; span++)
        {
            double start = Math.Max(from, (double) span / spans);
            double end = Math.Min(to, (span + 1.0) / spans);

            if (end > start)
            {
                AddSpan(start, end, tolerance);
            }
        }
    }

    // Adds the points of a span after its first. A span is at most a cubic, so four points along it give all the others (Newton's forward differences), sooner than
    // working each one out from the route.
    private void AddSpan(double from, double to, double tolerance)
    {
        Point2 a = Path!.PointAt(from);
        Point2 b = Path.PointAt(from + (to - from) / 3);
        Point2 c = Path.PointAt(from + (to - from) * 2 / 3);
        Point2 d = Path.PointAt(to);

        Point2 first = Minus(b, a);
        Point2 second = Minus(Minus(c, b), first);
        Point2 third = Minus(Minus(Minus(d, c), Minus(c, b)), second);

        // A straight step strays from a curve by at most an eighth of the curve's second derivative, and n steps by n² times less. A cubic's is greatest at one of its ends.
        double bend = 9 * Math.Max(Length(Minus(second, third)), Length(new Point2(second.X + 2 * third.X, second.Y + 2 * third.Y)));
        int    steps = Math.Clamp((int) Math.Ceiling(Math.Sqrt(bend / (8 * tolerance))), 1, MaximumSteps);

        for (int i = 1; i <= steps; i++)
        {
            double t = 3.0 * i / steps;
            double t2 = t * (t - 1) / 2;
            double t3 = t2 * (t - 2) / 3;

            _line.Add(new Point2(a.X + t * first.X + t2 * second.X + t3 * third.X, a.Y + t * first.Y + t2 * second.Y + t3 * third.Y));
        }

        return;

        static double Length(Point2 vector) => Math.Sqrt(vector.X * vector.X + vector.Y * vector.Y);
        static Point2 Minus(Point2 left, Point2 right) => new(left.X - right.X, left.Y - right.Y);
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
