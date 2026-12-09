using System.Runtime.Intrinsics;

namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>The weights of a link's two ends and its control point at four of the seven points that its six segments join.</summary>
/// <param name="Child">(1 - u)(1 - u) at each point, where u is how far along the link it is.</param>
/// <param name="Control">2(1 - u)u.</param>
/// <param name="Parent">u times u.</param>
internal readonly record struct CurveWeights(Vector256<double> Child, Vector256<double> Control, Vector256<double> Parent)
{
    private const int PointsAtOnce = 4;
    private const int Segments = 6;

    /// <summary>The weights from a point on; the last point stands in for those after it, whose segments have no length.</summary>
    /// <param name="point">The first point, from 0 to 6 less the points at once.</param>
    /// <returns>The weights at that point and the three after it.</returns>
    public static CurveWeights From(int point)
    {
        double[] u = Enumerable.Range(point, PointsAtOnce).Select(index => (double) Math.Min(index, Segments) / Segments).ToArray();

        return new CurveWeights(
            Vector256.Create(u.Select(v => (1 - v) * (1 - v)).ToArray()),
            Vector256.Create(u.Select(v => 2 * (1 - v) * v).ToArray()),
            Vector256.Create(u.Select(v => v * v).ToArray()));
    }

    /// <summary>One coordinate of the points: the prototype's m * m * a + 2 * m * u * c + u * u * b, in that order.</summary>
    /// <param name="child">The child's end.</param>
    /// <param name="control">The control point.</param>
    /// <param name="parent">The parent's end.</param>
    /// <returns>The coordinate at each of the four points.</returns>
    public Vector256<double> Along(double child, double control, double parent) =>
        Child * Vector256.Create(child) + Control * Vector256.Create(control) + Parent * Vector256.Create(parent);
}
