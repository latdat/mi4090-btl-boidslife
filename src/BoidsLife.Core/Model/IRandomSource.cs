namespace BoidsLife.Core.Model;

/// <summary>Nguồn ngẫu nhiên có thể thay thế (cố định Seed khi chạy, giả lập khi kiểm thử).</summary>
public interface IRandomSource
{
    /// <summary>Số thực trong [0, 1).</summary>
    double NextDouble();

    /// <summary>Số nguyên trong [0, maxExclusive).</summary>
    int NextInt(int maxExclusive);
}

/// <summary>Bộ sinh ngẫu nhiên tái lập được: cùng Seed cho cùng dãy số.</summary>
public sealed class SeededRandom : IRandomSource
{
    private readonly Random _random;

    public SeededRandom(int seed)
    {
        _random = new Random(seed);
    }

    public double NextDouble() => _random.NextDouble();

    public int NextInt(int maxExclusive) => _random.Next(maxExclusive);
}
