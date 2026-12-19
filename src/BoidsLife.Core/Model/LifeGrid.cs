namespace BoidsLife.Core.Model;

/// <summary>Một ô của lưới Conway. Bất biến: mỗi bước sinh ra ô mới.</summary>
public readonly struct GridCell
{
    public GridCell(bool isAlive)
    {
        IsAlive = isAlive;
    }

    public bool IsAlive { get; }

    /// <summary>Luật Conway: sống sót khi có 2 hoặc 3 lân cận sống; ô chết sinh mới khi có đúng 3.</summary>
    public GridCell StepConway(int aliveNeighbors) =>
        new(IsAlive ? aliveNeighbors is 2 or 3 : aliveNeighbors == 3);
}

/// <summary>Lưới Game of Life trên mặt xuyến (lân cận Moore, 8 ô). Đóng vai trò lớp cỏ của hệ sinh thái.</summary>
public sealed class LifeGrid
{
    private const int SeedClusterSize = 3;

    private readonly TorusSpace _space;
    private GridCell[,] _cells;

    public LifeGrid(int columns, int rows, TorusSpace space)
    {
        if (columns <= 0 || rows <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(columns), "Số cột và số hàng phải dương.");
        }

        Columns = columns;
        Rows = rows;
        _space = space;
        CellWidth = space.Width / columns;
        CellHeight = space.Height / rows;
        _cells = new GridCell[columns, rows];
    }

    public int Columns { get; }

    public int Rows { get; }

    public double CellWidth { get; }

    public double CellHeight { get; }

    public int AliveCount
    {
        get
        {
            int count = 0;
            foreach (GridCell cell in _cells)
            {
                if (cell.IsAlive)
                {
                    count++;
                }
            }

            return count;
        }
    }

    public bool IsAlive(int column, int row) => _cells[Mod(column, Columns), Mod(row, Rows)].IsAlive;

    public void SetAlive(int column, int row, bool alive) => _cells[Mod(column, Columns), Mod(row, Rows)] = new GridCell(alive);

    public void Clear() => _cells = new GridCell[Columns, Rows];

    public void Randomize(double density, IRandomSource random)
    {
        for (int c = 0; c < Columns; c++)
        {
            for (int r = 0; r < Rows; r++)
            {
                _cells[c, r] = new GridCell(random.NextDouble() < density);
            }
        }
    }

    /// <summary>
    /// Gieo <paramref name="count"/> cụm hạt giống (mảng 3x3, mỗi ô sống với xác suất 1/2) tại vị trí ngẫu nhiên.
    /// Cụm nhỏ mới có thể phát triển theo luật Conway; ô lẻ riêng rẽ sẽ chết ngay.
    /// </summary>
    public void Seed(IRandomSource random, int count)
    {
        for (int i = 0; i < count; i++)
        {
            int column = random.NextInt(Columns);
            int row = random.NextInt(Rows);
            for (int dc = 0; dc < SeedClusterSize; dc++)
            {
                for (int dr = 0; dr < SeedClusterSize; dr++)
                {
                    if (random.NextDouble() < 0.5)
                    {
                        SetAlive(column + dc, row + dr, true);
                    }
                }
            }
        }
    }

    public int CountAliveNeighbors(int column, int row)
    {
        int count = 0;
        for (int dc = -1; dc <= 1; dc++)
        {
            for (int dr = -1; dr <= 1; dr++)
            {
                if ((dc != 0 || dr != 0) && IsAlive(column + dc, row + dr))
                {
                    count++;
                }
            }
        }

        return count;
    }

    /// <summary>Tính thế hệ kế tiếp (cập nhật đồng thời toàn lưới).</summary>
    public void Step()
    {
        var next = new GridCell[Columns, Rows];
        for (int c = 0; c < Columns; c++)
        {
            for (int r = 0; r < Rows; r++)
            {
                next[c, r] = _cells[c, r].StepConway(CountAliveNeighbors(c, r));
            }
        }

        _cells = next;
    }

    public (int Column, int Row) CellIndexAt(Vector2D position)
    {
        Vector2D wrapped = _space.Wrap(position);
        return (Math.Min((int)(wrapped.X / CellWidth), Columns - 1), Math.Min((int)(wrapped.Y / CellHeight), Rows - 1));
    }

    public Vector2D CellCenter(int column, int row) => new((column + 0.5) * CellWidth, (row + 0.5) * CellHeight);

    /// <summary>Ăn cỏ tại vị trí: trả về true nếu ô đang sống (và chuyển nó sang chết).</summary>
    public bool TryConsumeAt(Vector2D position)
    {
        (int column, int row) = CellIndexAt(position);
        if (!_cells[column, row].IsAlive)
        {
            return false;
        }

        _cells[column, row] = new GridCell(false);
        return true;
    }

    /// <summary>Tâm ô cỏ sống gần nhất trong bán kính, hoặc null nếu không có.</summary>
    public Vector2D? FindNearestAlive(Vector2D position, double radius)
    {
        (int column, int row) = CellIndexAt(position);
        int spanColumns = (int)Math.Ceiling(radius / CellWidth);
        int spanRows = (int)Math.Ceiling(radius / CellHeight);
        double bestDistanceSquared = radius * radius;
        Vector2D? best = null;

        for (int dc = -spanColumns; dc <= spanColumns; dc++)
        {
            for (int dr = -spanRows; dr <= spanRows; dr++)
            {
                if (!IsAlive(column + dc, row + dr))
                {
                    continue;
                }

                Vector2D center = CellCenter(Mod(column + dc, Columns), Mod(row + dr, Rows));
                double distanceSquared = _space.MinImageDelta(position, center).LengthSquared;
                if (distanceSquared < bestDistanceSquared)
                {
                    bestDistanceSquared = distanceSquared;
                    best = center;
                }
            }
        }

        return best;
    }

    /// <summary>Bản sao phẳng (theo thứ tự cột trước, hàng sau) để gửi cho View.</summary>
    public bool[] ToFlatArray()
    {
        var flat = new bool[Columns * Rows];
        for (int c = 0; c < Columns; c++)
        {
            for (int r = 0; r < Rows; r++)
            {
                flat[c * Rows + r] = _cells[c, r].IsAlive;
            }
        }

        return flat;
    }

    private static int Mod(int value, int size) => ((value % size) + size) % size;
}
