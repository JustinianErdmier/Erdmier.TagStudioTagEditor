using SkiaSharp;

namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>
///     Turns lines and triangles into one mesh. Skia's GPU back end strokes curves on the CPU, which at 2,000 links takes most of a frame; it hands a
///     mesh straight to the GPU. A mesh is not antialiased, so each shape has a rim one pixel wide that fades to nothing.
/// </summary>
/// <param name="pixel">The size of a device pixel, in graph units.</param>
internal sealed class MeshBuilder(double pixel)
{
    // An index is 16 bits, so a part has at most 65,536 corners; this size also keeps its arrays off the large object heap.
    private const int PartSize = 4000;

    // Fade, solid, solid, fade.
    private const int CornersAcross = 4;

    private readonly double           _half = pixel / 2;
    private readonly List<SKVertices> _parts = [];
    private readonly List<SKPoint>    _points = new(PartSize);
    private readonly List<SKColor>    _colours = new(PartSize);
    private readonly List<ushort>     _indices = new(PartSize * 5);

    // The line being added, and how far along it each of its points is.
    private readonly List<Point2> _line = [];
    private readonly List<double> _distances = [];

    /// <summary>Adds a line.</summary>
    /// <param name="points">Points along it, close enough to look like its curve.</param>
    /// <param name="pen">The colour, width and dashes.</param>
    public void AddLine(IReadOnlyList<Point2> points, ImmutablePen pen)
    {
        _line.Clear();
        _distances.Clear();

        foreach (Point2 point in points)
        {
            Keep(point);
        }

        if (_line.Count < 2)
        {
            return;
        }

        SKColor colour = ColourOf(pen.Brush);
        double  length = _distances[ ^1 ];

        if (pen.DashStyle?.Dashes is not { Count: 2 } dashes)
        {
            AddPiece(0, length, pen.Thickness, colour);

            return;
        }

        double on = dashes[ 0 ] * pen.Thickness;
        double period = on + dashes[ 1 ] * pen.Thickness;

        for (double from = 0; from < length; from += period)
        {
            AddPiece(from, Math.Min(from + on, length), pen.Thickness, colour);
        }
    }

    /// <summary>Adds a filled triangle.</summary>
    /// <param name="a">A corner.</param>
    /// <param name="b">A corner.</param>
    /// <param name="c">A corner.</param>
    /// <param name="brush">The colour.</param>
    public void AddTriangle(Point2 a, Point2 b, Point2 c, IBrush brush)
    {
        SKColor colour = ColourOf(brush);

        EndFullPart();

        int first = _points.Count;

        AddCorner(a, b, c, colour);
        AddCorner(b, c, a, colour);
        AddCorner(c, a, b, colour);

        // The even corners are the solid ones, half a pixel in; each odd one is the same corner half a pixel out.
        AddIndices(first, first + 2, first + 4);

        for (int i = 0; i < 6; i += 2)
        {
            int next = (i + 2) % 6;

            AddIndices(first + i, first + i + 1, first + next);
            AddIndices(first + i + 1, first + next + 1, first + next);
        }
    }

    /// <summary>Ends the mesh, and the builder with it.</summary>
    /// <returns>The mesh, in the order its shapes were added.</returns>
    public Mesh Build()
    {
        EndPart();

        return new Mesh(_parts);
    }

    private static SKColor ColourOf(IBrush? brush)
        => brush is ISolidColorBrush { Color: var colour } ? new SKColor(colour.R, colour.G, colour.B, colour.A) : SKColors.Transparent;

    private static double Distance(Point2 a, Point2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    private static Point2 Between(Point2 a, Point2 b, double share) => new(a.X + (b.X - a.X) * share, a.Y + (b.Y - a.Y) * share);

    // Adds a point of the line, unless it is the same as the last.
    private void Keep(Point2 point)
    {
        double step = _line.Count == 0 ? 0 : Distance(_line[ ^1 ], point);

        if (_line.Count == 0 || step > 0)
        {
            _distances.Add(_line.Count == 0 ? 0 : _distances[ ^1 ] + step);
            _line.Add(point);
        }
    }

    // Adds the part of the line between two distances along it. Its two ends fade over a pixel, as its sides do.
    private void AddPiece(double from, double to, double width, SKColor colour)
    {
        EndFullPart();

        double fade = Math.Min(_half, (to - from) / 2);
        int    i = 0;

        Cut(from - _half, 0, joins: false);
        Cut(from + fade, colour.Alpha, joins: true);

        while (i < _line.Count - 2 && _distances[ i + 1 ] < to - fade)
        {
            if (_distances[ i + 1 ] > from + fade)
            {
                Cut(_distances[ i + 1 ], colour.Alpha, joins: true);
            }

            i++;
        }

        Cut(to - fade, colour.Alpha, joins: true);
        Cut(to + _half, 0, joins: true);

        return;

        // One row of corners across the line, joined to the row before.
        void Cut(double distance, byte alpha, bool joins)
        {
            while (i < _line.Count - 2 && _distances[ i + 1 ] < distance)
            {
                i++;
            }

            // At a bend, the row stands half-way between the two pieces' directions.
            bool   bend = i < _line.Count - 2 && _distances[ i + 1 ] == distance;
            Point2 before = _line[ i ];
            Point2 after = _line[ i + 1 ];
            Point2 at = Between(before, after, (distance - _distances[ i ]) / (_distances[ i + 1 ] - _distances[ i ]));

            double dx = (after.X - before.X) / (_distances[ i + 1 ] - _distances[ i ]);
            double dy = (after.Y - before.Y) / (_distances[ i + 1 ] - _distances[ i ]);

            if (bend)
            {
                double reach = _distances[ i + 2 ] - _distances[ i + 1 ];

                dx += (_line[ i + 2 ].X - after.X) / reach;
                dy += (_line[ i + 2 ].Y - after.Y) / reach;

                double length = Math.Sqrt(dx * dx + dy * dy);

                (dx, dy) = length == 0 ? (0, 0) : (dx / length, dy / length);
            }

            SKColor solid = colour.WithAlpha(alpha);
            SKColor clear = colour.WithAlpha(0);

            double core = Math.Max(0, width / 2 - _half);
            double rim = width / 2 + _half;
            int    first = _points.Count;

            AddPoint(at.X - dy * rim, at.Y + dx * rim, clear);
            AddPoint(at.X - dy * core, at.Y + dx * core, solid);
            AddPoint(at.X + dy * core, at.Y - dx * core, solid);
            AddPoint(at.X + dy * rim, at.Y - dx * rim, clear);

            for (int corner = first; joins && corner < first + CornersAcross - 1; corner++)
            {
                AddIndices(corner - CornersAcross, corner - CornersAcross + 1, corner);
                AddIndices(corner - CornersAcross + 1, corner + 1, corner);
            }
        }
    }

    // Moves a corner in and out along the line that halves it, so that both its edges move by half a pixel.
    private void AddCorner(Point2 corner, Point2 next, Point2 previous, SKColor colour)
    {
        double toNext = Distance(corner, next);
        double toPrevious = Distance(corner, previous);

        if (toNext == 0 || toPrevious == 0)
        {
            AddPoint(corner.X, corner.Y, colour);
            AddPoint(corner.X, corner.Y, colour);

            return;
        }

        double ax = (next.X - corner.X) / toNext;
        double ay = (next.Y - corner.Y) / toNext;
        double bx = (previous.X - corner.X) / toPrevious;
        double by = (previous.Y - corner.Y) / toPrevious;

        // The sum of the two directions points inwards; over the sine of the angle between them, it moves each edge by one.
        double sine = Math.Abs(ax * by - ay * bx);
        double dx = sine == 0 ? 0 : (ax + bx) / sine * _half;
        double dy = sine == 0 ? 0 : (ay + by) / sine * _half;

        AddPoint(corner.X + dx, corner.Y + dy, colour);
        AddPoint(corner.X - dx, corner.Y - dy, colour.WithAlpha(0));
    }

    private void AddPoint(double x, double y, SKColor colour)
    {
        _points.Add(new SKPoint((float) x, (float) y));
        _colours.Add(colour);
    }

    private void AddIndices(int a, int b, int c)
    {
        _indices.Add((ushort) a);
        _indices.Add((ushort) b);
        _indices.Add((ushort) c);
    }

    private void EndFullPart()
    {
        if (_points.Count >= PartSize)
        {
            EndPart();
        }
    }

    private void EndPart()
    {
        if (_points.Count == 0)
        {
            return;
        }

        _parts.Add(SKVertices.CreateCopy(SKVertexMode.Triangles, _points.ToArray(), null, _colours.ToArray(), _indices.ToArray()));
        _points.Clear();
        _colours.Clear();
        _indices.Clear();
    }
}
