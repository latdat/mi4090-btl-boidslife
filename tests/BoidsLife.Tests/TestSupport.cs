using BoidsLife.Core.Model;
using BoidsLife.Core.Solver;

namespace BoidsLife.Tests;

/// <summary>Stub: nguồn ngẫu nhiên luôn trả về một giá trị cố định.</summary>
internal sealed class FixedRandom : IRandomSource
{
    private readonly double _value;

    public FixedRandom(double value)
    {
        _value = value;
    }

    public double NextDouble() => _value;

    public int NextInt(int maxExclusive) => 0;
}

/// <summary>Spy: ghi lại mọi snapshot mà engine gửi tới.</summary>
internal sealed class SpyObserver : ISimulationObserver
{
    public List<SimSnapshot> Received { get; } = new();

    public void OnSimulationTick(SimSnapshot snapshot) => Received.Add(snapshot);
}

internal static class TestWorlds
{
    public const double Tolerance = 1e-9;

    /// <summary>Thế giới trống, không cỏ, không sinh cỏ mới: chỉ còn các tác tử do test thêm vào.</summary>
    public static World Empty(SimParams? parameters = null)
    {
        SimParams baseParams = parameters ?? new SimParams();
        return new World(baseParams with { GrassSeedPerStep = 0 });
    }
}
