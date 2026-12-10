using System.Runtime.InteropServices;

using SkiaSharp;

namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>
///     Turns lines and triangles into one mesh. Skia's GPU back end strokes curves on the CPU, which at 2,000 links takes most of a frame; it hands a
///     mesh straight to the GPU. A mesh is not antialiased, so each shape has a rim one pixel wide that fades to nothing.
/// </summary>
/// <param name="pixel">The size of a device pixel, in graph units.</param>
/// <param name="reach">The area the mesh is for, in graph units: a line is left out where it is outside.</param>
internal sealed class MeshBuilder(double pixel, Rect reach)
{
    // A part this size keeps its arrays off the large object heap.
    private const int PartSize = 4000;

    // An index is 16 bits, so a part has at most 65,536 corners. This leaves room for the rows that end a line.
    private const int LargestPart = 65000;

    // A line up to this wide, in pixels, has no solid middle worth a corner of its own.
    private const double Narrow = 1.3;

    // The cosine of the turn beyond which a bend is too sharp for a mitre.
    private const double SharpTurn = 0.5;

    private readonly double                                   _half = pixel / 2;
    private readonly List<(SKVertices Vertices, bool Dashed)> _parts = [];
    private readonly List<SKPoint>                            _points = new(PartSize);
    private readonly List<SKColor>                            _colours = new(PartSize);
    private readonly List<ushort>                             _indices = new(PartSize * 5);

    // How many dashes along its line each point is, from 0.
    private readonly List<SKPoint> _dashes = new(PartSize);

    // The line being added.
    private readonly List<Point2> _line = [];

    private bool _dashed;

    /// <summary>Adds the parts of a line that are in reach.</summary>
    /// <param name="points">Points along it, close enough to look like its curve.</param>
    /// <param name="pen">The colour, width and dashes.</param>
    public void AddLine(IReadOnlyList<Point2> points, ImmutablePen pen)
    {
        _line.Clear();

        foreach (Point2 point in points)
        {
            if (_line.Count == 0 || point != _line[ ^1 ])
            {
                _line.Add(point);
            }
        }

        if (_line.Count < 2)
        {
            return;
        }

        double[] dashes = [ ..pen.DashStyle?.Dashes ?? [] ];

        Start(dashes.Length > 0);
        AddRows(pen.Thickness, dashes.Sum() * pen.Thickness, ColourOf(pen.Brush));
    }

    /// <summary>Adds a filled triangle, which is never dashed.</summary>
    /// <param name="a">A corner.</param>
    /// <param name="b">A corner.</param>
    /// <param name="c">A corner.</param>
    /// <param name="brush">The colour.</param>
    public void AddTriangle(Point2 a, Point2 b, Point2 c, IBrush brush)
    {
        SKColor colour = ColourOf(brush);

        Start(false);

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

    // Adds the line as rows of corners across it, each joined to the one before. Its two ends fade over a pixel, as its sides do.
    private void AddRows(double width, double dashPeriod, SKColor colour)
    {
        // Fade, solid, fade for a narrow line; fade, solid, solid, fade for others. Either way the line covers its width.
        bool   narrow = width <= Narrow * pixel;
        int    corners = narrow ? 3 : 4;
        double core = narrow ? 0 : width / 2 - _half;
        double rim = narrow ? width : width / 2 + _half;

        SKColor clear = colour.WithAlpha(0);

        int    last = _line.Count - 2;
        double travelled = 0;
        bool   joins = false;
        Vector next = Direction(0, out double nextLength);

        for (int i = 0; i <= last; i++)
        {
            Point2 from = _line[ i ];
            Vector along = next;
            double length = nextLength;
            double fade = Math.Min(_half, length / 2);

            if (i < last)
            {
                next = Direction(i + 1, out nextLength);
            }

            // A line long enough to fill a part on its own.
            if (_points.Count >= LargestPart)
            {
                EndPart();

                joins = false;
            }

            if (!InReach(from, _line[ i + 1 ]))
            {
                joins = false;
            }
            else
            {
                if (i == 0)
                {
                    AddRow(-_half, along, 0);
                    AddRow(fade, along, colour.Alpha);
                }
                else if (!joins)
                {
                    AddRow(0, along, colour.Alpha);
                }

                if (i == last)
                {
                    AddRow(length - fade, along, colour.Alpha);
                    AddRow(length + _half, along, 0);
                }
                else
                {
                    // At a bend, the row stands half-way between the two pieces' directions, and is longer so that both keep their width.
                    double turn = along.X * next.X + along.Y * next.Y;

                    AddRow(length, turn > SharpTurn ? (along + next) / (1 + turn) : along, colour.Alpha);
                }
            }

            travelled += length;

            continue;

            void AddRow(double distance, Vector across, byte alpha)
            {
                double x = from.X + along.X * distance;
                double y = from.Y + along.Y * distance;

                int first = _points.Count;

                CollectionsMarshal.SetCount(_points, first + corners);
                CollectionsMarshal.SetCount(_colours, first + corners);

                Span<SKPoint> points = CollectionsMarshal.AsSpan(_points)[ first.. ];
                Span<SKColor> colours = CollectionsMarshal.AsSpan(_colours)[ first.. ];

                points[ 0 ] = new SKPoint((float) (x - across.Y * rim), (float) (y + across.X * rim));
                points[ 1 ] = new SKPoint((float) (x - across.Y * core), (float) (y + across.X * core));
                points[ ^2 ] = new SKPoint((float) (x + across.Y * core), (float) (y - across.X * core));
                points[ ^1 ] = new SKPoint((float) (x + across.Y * rim), (float) (y - across.X * rim));

                colours[ 0 ] = colours[ ^1 ] = clear;
                colours[ 1 ] = colours[ ^2 ] = colour.WithAlpha(alpha);

                if (_dashed)
                {
                    float dash = (float) ((travelled + distance) / dashPeriod);

                    // The second number only spreads the corners out: Skia leaves out a triangle that has no area in its texture.
                    for (int corner = 0; corner < corners; corner++)
                    {
                        _dashes.Add(new SKPoint(dash, corner));
                    }
                }

                if (joins)
                {
                    int count = _indices.Count;

                    CollectionsMarshal.SetCount(_indices, count + 6 * (corners - 1));

                    Span<ushort> indices = CollectionsMarshal.AsSpan(_indices)[ count.. ];

                    // Two triangles between each pair of corners in the last row and the same pair in this one.
                    for (int corner = 0; corner < corners - 1; corner++)
                    {
                        Span<ushort> pair = indices.Slice(6 * corner, 6);

                        pair[ 0 ] = checked((ushort) (first - corners + corner));
                        pair[ 1 ] = pair[ 3 ] = checked((ushort) (first - corners + corner + 1));
                        pair[ 2 ] = pair[ 5 ] = checked((ushort) (first + corner));
                        pair[ 4 ] = checked((ushort) (first + corner + 1));
                    }
                }

                joins = true;
            }
        }
    }

    private Vector Direction(int piece, out double length)
    {
        Point2 from = _line[ piece ];
        Point2 to = _line[ piece + 1 ];

        length = Distance(from, to);

        return new Vector((to.X - from.X) / length, (to.Y - from.Y) / length);
    }

    private bool InReach(Point2 a, Point2 b)
        => Math.Max(a.X, b.X) >= reach.Left && Math.Min(a.X, b.X) <= reach.Right && Math.Max(a.Y, b.Y) >= reach.Top && Math.Min(a.Y, b.Y) <= reach.Bottom;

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

    // Starts a shape, in a new part if this one is full or of the other kind.
    private void Start(bool dashed)
    {
        if (_points.Count >= PartSize || dashed != _dashed)
        {
            EndPart();
        }

        _dashed = dashed;
    }

    private void EndPart()
    {
        if (_points.Count == 0)
        {
            return;
        }

        _parts.Add((SKVertices.CreateCopy(SKVertexMode.Triangles, _points.ToArray(), _dashed ? _dashes.ToArray() : null, _colours.ToArray(), _indices.ToArray()), _dashed));
        _points.Clear();
        _dashes.Clear();
        _colours.Clear();
        _indices.Clear();
    }
}
