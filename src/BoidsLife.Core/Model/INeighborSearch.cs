
namespace BoidsLife.Core.Model;

/// <summary>Chiến lược tìm các tác tử nằm trong một bán kính (có tính biên xuyến).</summary>
public interface INeighborSearch
{
    /// <summary>Dựng lại chỉ mục theo vị trí hiện tại của các tác tử.</summary>
    void Rebuild(IReadOnlyList<AutonomousAgent> agents);

    /// <summary>Thêm vào <paramref name="results"/> mọi tác tử có khoảng cách ≤ radius tới center.</summary>
    void Query(Vector2D center, double radius, List<AutonomousAgent> results);

    /// <summary>Báo một tác tử vừa di chuyển trong tick tuần tự. Mặc định không làm gì vì BruteForce đọc vị trí trực tiếp.</summary>
    void Update(AutonomousAgent agent)
    {
    }
}

/// <summary>Chọn chiến lược tìm lân cận từ tham số mô phỏng.</summary>
public static class NeighborSearchFactory
{
    public static INeighborSearch Create(TorusSpace space, NeighborSearchKind kind) =>
        kind == NeighborSearchKind.BruteForce
            ? new BruteForceNeighborSearch(space)
            : new SpatialHashGrid(space, bucketSize: 80);
}

/// <summary>Duyệt toàn bộ, độ phức tạp O(N) mỗi truy vấn: dùng làm chuẩn đối chứng.</summary>
public sealed class BruteForceNeighborSearch : INeighborSearch
{
    private readonly TorusSpace _space;
    private IReadOnlyList<AutonomousAgent> _agents = Array.Empty<AutonomousAgent>();

    public BruteForceNeighborSearch(TorusSpace space)
    {
        _space = space;
    }

    public void Rebuild(IReadOnlyList<AutonomousAgent> agents) => _agents = agents;

    public void Query(Vector2D center, double radius, List<AutonomousAgent> results)
    {
        double radiusSquared = radius * radius;
        foreach (AutonomousAgent agent in _agents)
        {
            if (_space.MinImageDelta(center, agent.Position).LengthSquared <= radiusSquared)
            {
                results.Add(agent);
            }
        }
    }
}
