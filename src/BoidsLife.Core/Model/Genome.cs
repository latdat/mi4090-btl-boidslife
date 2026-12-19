namespace BoidsLife.Core.Model;

/// <summary>Bộ gen bất biến của một cá thể: tốc độ tối đa, tầm nhìn và 4 hệ số nhân trọng số hành vi.</summary>
public sealed class Genome
{
    public const double MinSpeed = 50;
    public const double MaxSpeedLimit = 300;
    public const double MinVision = 30;
    public const double MaxVision = 160;
    public const double MinWeight = 0.2;
    public const double MaxWeight = 3.0;
    public const int WeightCount = 4;

    public const int SeparationIndex = 0;
    public const int AlignmentIndex = 1;
    public const int CohesionIndex = 2;
    public const int SeekIndex = 3;

    private readonly double[] _weights;
    private readonly IReadOnlyList<double> _weightsView;

    public Genome(double maxSpeed, double visionRadius, IReadOnlyList<double> weights)
    {
        if (weights.Count != WeightCount)
        {
            throw new ArgumentException($"Bộ gen cần đúng {WeightCount} trọng số.", nameof(weights));
        }

        MaxSpeed = Math.Clamp(maxSpeed, MinSpeed, MaxSpeedLimit);
        VisionRadius = Math.Clamp(visionRadius, MinVision, MaxVision);
        _weights = weights.Select(w => Math.Clamp(w, MinWeight, MaxWeight)).ToArray();
        _weightsView = Array.AsReadOnly(_weights);
    }

    public double MaxSpeed { get; }

    public double VisionRadius { get; }

    /// <summary>Hệ số nhân (≈1) cho trọng số: tách đàn, đồng hướng, hướng tâm, tìm thức ăn.</summary>
    public IReadOnlyList<double> Weights => _weightsView;

    public static Genome Create(double maxSpeed, double visionRadius) =>
        new(maxSpeed, visionRadius, new[] { 1.0, 1.0, 1.0, 1.0 });

    /// <summary>Đột biến: mỗi gen nhân với (1 + u * rate), u ∈ [-1, 1]. Kết quả luôn nằm trong miền hợp lệ.</summary>
    public Genome Mutate(double rate, IRandomSource random)
    {
        double Perturb(double gene) => gene * (1 + (random.NextDouble() * 2 - 1) * rate);

        return new Genome(
            Perturb(MaxSpeed),
            Perturb(VisionRadius),
            _weights.Select(Perturb).ToArray());
    }

    /// <summary>Lai ghép đồng nhất: mỗi gen lấy ngẫu nhiên từ một trong hai bố mẹ.</summary>
    public Genome Crossover(Genome other, IRandomSource random)
    {
        double Pick(double mine, double theirs) => random.NextDouble() < 0.5 ? mine : theirs;

        return new Genome(
            Pick(MaxSpeed, other.MaxSpeed),
            Pick(VisionRadius, other.VisionRadius),
            _weights.Select((w, i) => Pick(w, other._weights[i])).ToArray());
    }
}
