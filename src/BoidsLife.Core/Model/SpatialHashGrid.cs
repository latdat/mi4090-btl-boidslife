
namespace BoidsLife.Core.Model;

/// <summary>Phân hoạch không gian bằng lưới băm: mỗi truy vấn chỉ duyệt các ô lân cận, kỳ vọng O(1) khi mật độ đều.</summary>
public sealed class SpatialHashGrid : INeighborSearch, IIncrementalNeighborSearch
{
    private readonly TorusSpace _space;
    private readonly int _columns;
    private readonly int _rows;
    private readonly double _bucketWidth;
    private readonly double _bucketHeight;
    private readonly List<AutonomousAgent>[] _buckets;
    private readonly Dictionary<AutonomousAgent, int> _agentBuckets = new();

    public SpatialHashGrid(TorusSpace space, double bucketSize)
    {
        if (bucketSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bucketSize), "Kích thước ô băm phải dương.");
        }

        _space = space;
        _columns = Math.Max(1, (int)(space.Width / bucketSize));
        _rows = Math.Max(1, (int)(space.Height / bucketSize));
        _bucketWidth = space.Width / _columns;
        _bucketHeight = space.Height / _rows;
        _buckets = new List<AutonomousAgent>[_columns * _rows];
        for (int i = 0; i < _buckets.Length; i++)
        {
            _buckets[i] = new List<AutonomousAgent>();
        }
    }

    public void Rebuild(IReadOnlyList<AutonomousAgent> agents)
    {
        _agentBuckets.Clear();
        foreach (List<AutonomousAgent> bucket in _buckets)
        {
            bucket.Clear();
        }

        foreach (AutonomousAgent agent in agents)
        {
            AddToBucket(agent);
        }
    }

    public void Update(AutonomousAgent agent)
    {
        int newBucket = GetBucketIndex(agent.Position);
        if (_agentBuckets.TryGetValue(agent, out int oldBucket))
        {
            if (oldBucket == newBucket)
            {
                return;
            }

            _buckets[oldBucket].Remove(agent);
        }

        _buckets[newBucket].Add(agent);
        _agentBuckets[agent] = newBucket;
    }

    public void Query(Vector2D center, double radius, List<AutonomousAgent> results)
    {
        double radiusSquared = radius * radius;
        Vector2D position = _space.Wrap(center);
        int firstColumn = (int)Math.Floor((position.X - radius) / _bucketWidth);
        int lastColumn = (int)Math.Floor((position.X + radius) / _bucketWidth);
        int firstRow = (int)Math.Floor((position.Y - radius) / _bucketHeight);
        int lastRow = (int)Math.Floor((position.Y + radius) / _bucketHeight);

        // Nếu vùng tìm phủ hết một chiều thì chỉ duyệt mỗi ô một lần (tránh trùng do bọc biên).
        if (lastColumn - firstColumn + 1 >= _columns)
        {
            (firstColumn, lastColumn) = (0, _columns - 1);
        }

        if (lastRow - firstRow + 1 >= _rows)
        {
            (firstRow, lastRow) = (0, _rows - 1);
        }

        for (int c = firstColumn; c <= lastColumn; c++)
        {
            for (int r = firstRow; r <= lastRow; r++)
            {
                foreach (AutonomousAgent agent in _buckets[Mod(c, _columns) * _rows + Mod(r, _rows)])
                {
                    if (_space.MinImageDelta(center, agent.Position).LengthSquared <= radiusSquared)
                    {
                        results.Add(agent);
                    }
                }
            }
        }
    }

    private static int Mod(int value, int size) => ((value % size) + size) % size;

    private void AddToBucket(AutonomousAgent agent)
    {
        int bucket = GetBucketIndex(agent.Position);
        _buckets[bucket].Add(agent);
        _agentBuckets[agent] = bucket;
    }

    private int GetBucketIndex(Vector2D position)
    {
        Vector2D wrapped = _space.Wrap(position);
        int column = Math.Min((int)(wrapped.X / _bucketWidth), _columns - 1);
        int row = Math.Min((int)(wrapped.Y / _bucketHeight), _rows - 1);
        return column * _rows + row;
    }
}
