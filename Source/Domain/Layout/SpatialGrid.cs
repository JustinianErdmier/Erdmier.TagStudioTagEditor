using System.Runtime.InteropServices;

namespace Erdmier.TagStudioTagEditor.Domain.Layout;

/// <summary>
/// A uniform grid over axis-aligned boxes, each with an index of 0 or more (§8.8), for finding the boxes near a point or region. It only narrows which boxes are
/// looked at: the caller makes the exact test. Boxes that merely share an edge touch. Nothing here depends on the order of a dictionary: cells are found by key and
/// indexes are compared, never enumerated. Not thread-safe.
/// </summary>
/// <param name="cellSize">The side of a cell, in pixels; above 0.</param>
public sealed class SpatialGrid(double cellSize)
{
    private readonly double _inverseCellSize = 1 / cellSize;
    private readonly Dictionary<long, int> _cellOf = [];
    private readonly List<int[]>           _cellItems = [];
    private readonly List<int>             _cellCounts = [];

    private double[] _left = new double[16];
    private double[] _top = new double[16];
    private double[] _right = new double[16];
    private double[] _bottom = new double[16];
    private int[]    _firstColumn = new int[16];
    private int[]    _lastColumn = new int[16];
    private int[]    _firstRow = new int[16];
    private int[]    _lastRow = new int[16];
    private bool[]   _present = new bool[16];

    /// <summary>Adds a box, or moves the box that already has this index.</summary>
    /// <param name="index">The box's index; 0 or more.</param>
    /// <param name="left">The left edge.</param>
    /// <param name="top">The top edge.</param>
    /// <param name="right">The right edge.</param>
    /// <param name="bottom">The bottom edge.</param>
    public void Set(int index, double left, double top, double right, double bottom)
    {
        EnsureCapacity(index);

        int firstColumn = CellOf(left);
        int lastColumn = CellOf(right);
        int firstRow = CellOf(top);
        int lastRow = CellOf(bottom);

        _left[index] = left;
        _top[index] = top;
        _right[index] = right;
        _bottom[index] = bottom;

        if (_present[index])
        {
            if (_firstColumn[index] == firstColumn && _lastColumn[index] == lastColumn && _firstRow[index] == firstRow && _lastRow[index] == lastRow)
            {
                return;
            }

            Remove(index);
        }

        _present[index] = true;
        _firstColumn[index] = firstColumn;
        _lastColumn[index] = lastColumn;
        _firstRow[index] = firstRow;
        _lastRow[index] = lastRow;

        for (int column = firstColumn; column <= lastColumn; column++)
        {
            for (int row = firstRow; row <= lastRow; row++)
            {
                Add(column, row, index);
            }
        }
    }

    /// <summary>Adds to a list every box that touches a region, in ascending index order and each once.</summary>
    /// <param name="left">The region's left edge.</param>
    /// <param name="top">The region's top edge.</param>
    /// <param name="right">The region's right edge.</param>
    /// <param name="bottom">The region's bottom edge.</param>
    /// <param name="after">Only indexes above this one count; -1 for all.</param>
    /// <param name="found">The list to fill. It is cleared first.</param>
    public void Collect(double left, double top, double right, double bottom, int after, List<int> found)
    {
        found.Clear();

        int lastColumn = CellOf(right);
        int lastRow = CellOf(bottom);

        for (int column = CellOf(left); column <= lastColumn; column++)
        {
            for (int row = CellOf(top); row <= lastRow; row++)
            {
                if (!_cellOf.TryGetValue(Key(column, row), out int cell))
                {
                    continue;
                }

                int[] items = _cellItems[cell];
                int   count = _cellCounts[cell];

                for (int slot = 0; slot < count; slot++)
                {
                    int index = items[slot];

                    if (index > after && _left[index] <= right && _right[index] >= left && _top[index] <= bottom && _bottom[index] >= top)
                    {
                        found.Add(index);
                    }
                }
            }
        }

        // Plain integers, so the order of equal values cannot show; this is not a keyed sort.
        CollectionsMarshal.AsSpan(found).Sort();

        int kept = 0;

        for (int slot = 0; slot < found.Count; slot++)
        {
            if (slot == 0 || found[slot] != found[slot - 1])
            {
                found[kept++] = found[slot];
            }
        }

        found.RemoveRange(kept, found.Count - kept);
    }

    private int CellOf(double coordinate) => (int) Math.Floor(coordinate * _inverseCellSize);

    private static long Key(int column, int row) => ((long) column << 32) | (uint) row;

    private void EnsureCapacity(int index)
    {
        if (index < _present.Length)
        {
            return;
        }

        int size = Math.Max(index + 1, _present.Length * 2);

        Array.Resize(ref _left, size);
        Array.Resize(ref _top, size);
        Array.Resize(ref _right, size);
        Array.Resize(ref _bottom, size);
        Array.Resize(ref _firstColumn, size);
        Array.Resize(ref _lastColumn, size);
        Array.Resize(ref _firstRow, size);
        Array.Resize(ref _lastRow, size);
        Array.Resize(ref _present, size);
    }

    private void Add(int column, int row, int index)
    {
        long key = Key(column, row);

        if (!_cellOf.TryGetValue(key, out int cell))
        {
            cell = _cellItems.Count;

            _cellOf[key] = cell;
            _cellItems.Add(new int[4]);
            _cellCounts.Add(0);
        }

        int[] items = _cellItems[cell];
        int   count = _cellCounts[cell];

        if (count == items.Length)
        {
            Array.Resize(ref items, count * 2);

            _cellItems[cell] = items;
        }

        items[count] = index;
        _cellCounts[cell] = count + 1;
    }

    private void Remove(int index)
    {
        for (int column = _firstColumn[index]; column <= _lastColumn[index]; column++)
        {
            for (int row = _firstRow[index]; row <= _lastRow[index]; row++)
            {
                int   cell = _cellOf[Key(column, row)];
                int[] items = _cellItems[cell];
                int   count = _cellCounts[cell];

                for (int slot = 0; slot < count; slot++)
                {
                    if (items[slot] == index)
                    {
                        items[slot] = items[count - 1];

                        break;
                    }
                }

                _cellCounts[cell] = count - 1;
            }
        }
    }
}
