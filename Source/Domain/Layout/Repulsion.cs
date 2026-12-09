using System.Numerics;
using System.Runtime.Intrinsics;

namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>
/// The repulsion step: every tag that is free to move is pushed away by each tag within reach of it. Positions are fixed while it runs, and each tag sums the tags that push it in
/// index order, as the all-pairs version does. Four tags at a time are rejected with vector comparisons that never reject one that is within reach, because a distance is at least
/// the difference of either coordinate; the exact distance, in scalar code, decides. The floating-point expressions keep the prototype's operator order; do not tidy them.
/// </summary>
internal sealed class Repulsion
{
    private const int Lanes = 4;

    private readonly int      _count;
    private readonly double[] _x;
    private readonly double[] _y;
    private readonly double[] _vx;
    private readonly double[] _vy;
    private readonly bool[]   _anchored;
    private readonly double   _spring;
    private readonly double   _reach;

    /// <summary>Sets the step up on the arrays of a run.</summary>
    /// <param name="x">The centres' X, by tag; shared with the run.</param>
    /// <param name="y">The centres' Y, by tag; shared with the run.</param>
    /// <param name="vx">The velocities' X, by tag; shared with the run, and set by <see cref="Run" />.</param>
    /// <param name="vy">The velocities' Y, by tag; shared with the run, and set by <see cref="Run" />.</param>
    /// <param name="anchored">Whether each tag is held where it was, and so feels no repulsion.</param>
    /// <param name="spring">The length links settle at.</param>
    /// <param name="reach">How far a tag's push reaches.</param>
    public Repulsion(double[] x, double[] y, double[] vx, double[] vy, bool[] anchored, double spring, double reach)
    {
        _count = x.Length;
        _x = x;
        _y = y;
        _vx = vx;
        _vy = vy;
        _anchored = anchored;
        _spring = spring;
        _reach = reach;
    }

    /// <summary>Sets every tag's velocity to the sum of the pushes on it.</summary>
    public void Run()
    {
        Vector256<double> reach = Vector256.Create(_reach);

        for (int i = 0; i < _count; i++)
        {
            _vx[i] = 0;
            _vy[i] = 0;

            if (_anchored[i])
            {
                continue;
            }

            Vector256<double> centreX = Vector256.Create(_x[i]);
            Vector256<double> centreY = Vector256.Create(_y[i]);

            for (int j = 0; j < _count; j += Lanes)
            {
                if (j + Lanes <= _count)
                {
                    Vector256<double> near = Vector256.LessThanOrEqual(Vector256.Abs(centreX - Vector256.Create(_x.AsSpan(j, Lanes))), reach)
                                           & Vector256.LessThanOrEqual(Vector256.Abs(centreY - Vector256.Create(_y.AsSpan(j, Lanes))), reach);
                    uint              mask = near.ExtractMostSignificantBits();

                    while (mask != 0)
                    {
                        Push(i, j + BitOperations.TrailingZeroCount(mask));

                        mask &= mask - 1;
                    }
                }
                else
                {
                    for (int tail = j; tail < _count; tail++)
                    {
                        Push(i, tail);
                    }
                }
            }
        }
    }

    // The push of tag j on tag i, if j is within reach.
    private void Push(int i, int j)
    {
        if (i == j)
        {
            return;
        }

        double dx = _x[i] - _x[j];
        double dy = _y[i] - _y[j];
        double d = Math.Max(Math.Sqrt(dx * dx + dy * dy), 1);

        if (d > _reach)
        {
            return;
        }

        double f = _spring * _spring / d * (1 - d / _reach);

        _vx[i] += dx / d * f;
        _vy[i] += dy / d * f;
    }
}
