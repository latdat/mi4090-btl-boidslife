namespace BoidsLife.Core.Model;

/// <summary>Thuật toán tìm lân cận có thể hoán đổi (Strategy).</summary>
public enum NeighborSearchKind
{
    SpatialHash,
    BruteForce,
}

/// <summary>
/// Toàn bộ tham số của mô phỏng. Bất biến: muốn đổi giá trị thì tạo bản mới bằng <c>with</c>.
/// Đơn vị: chiều dài px, thời gian s, vận tốc px/s, gia tốc px/s², năng lượng J.
/// </summary>
public sealed record SimParams
{
    // Không gian và thời gian
    public double WorldWidth { get; init; } = 1200;
    public double WorldHeight { get; init; } = 800;
    public int GridColumns { get; init; } = 120;
    public int GridRows { get; init; } = 80;
    public double Dt { get; init; } = 0.016;
    public int Seed { get; init; } = 42;
    public NeighborSearchKind NeighborSearch { get; init; } = NeighborSearchKind.SpatialHash;

    // Trọng số lực lái (quy tắc Reynolds + tìm thức ăn + trốn kẻ săn mồi)
    public double WeightSeparation { get; init; } = 3000;
    public double WeightAlignment { get; init; } = 3;
    public double WeightCohesion { get; init; } = 1.2;
    public double WeightSeek { get; init; } = 120;
    public double WeightFlee { get; init; } = 30000;
    public double PredatorWeightSeek { get; init; } = 260;
    public double SeparationRadius { get; init; } = 28;
    public double MaxAcceleration { get; init; } = 800;

    // Gen khởi tạo
    public double PreyMaxSpeed { get; init; } = 140;
    public double PreyVision { get; init; } = 80;
    public double PredatorMaxSpeed { get; init; } = 170;
    public double PredatorVision { get; init; } = 110;
    public double MutationRate { get; init; } = 0.1;

    // Năng lượng: dE = (E_base + alpha * |v|^2) * dt
    public double PreyBaseEnergyCost { get; init; } = 1.0;
    public double PredatorBaseEnergyCost { get; init; } = 2.5;
    public double MoveEnergyCoefficient { get; init; } = 0.00005;
    public double InitialPreyEnergy { get; init; } = 40;
    public double InitialPredatorEnergy { get; init; } = 100;
    public double GrassEnergy { get; init; } = 18;
    public double CatchEnergy { get; init; } = 40;
    public double CatchRadius { get; init; } = 8;
    public double PreyReproduceEnergy { get; init; } = 80;
    public double PredatorReproduceEnergy { get; init; } = 260;
    public int MaxAgents { get; init; } = 3000;

    // Game of Life (cỏ)
    public int LifeStepInterval { get; init; } = 20;
    public int GrassSeedPerStep { get; init; } = 5;

    /// <summary>Kiểm tra miền giá trị; ném <see cref="InvalidParameterException"/> nếu sai.</summary>
    public void Validate()
    {
        RequireFinite(nameof(WorldWidth), WorldWidth);
        RequireFinite(nameof(WorldHeight), WorldHeight);
        RequireFinite(nameof(Dt), Dt);
        RequireFinite(nameof(WeightSeparation), WeightSeparation);
        RequireFinite(nameof(WeightAlignment), WeightAlignment);
        RequireFinite(nameof(WeightCohesion), WeightCohesion);
        RequireFinite(nameof(WeightSeek), WeightSeek);
        RequireFinite(nameof(WeightFlee), WeightFlee);
        RequireFinite(nameof(PredatorWeightSeek), PredatorWeightSeek);
        RequireFinite(nameof(SeparationRadius), SeparationRadius);
        RequireFinite(nameof(MaxAcceleration), MaxAcceleration);
        RequireFinite(nameof(PreyMaxSpeed), PreyMaxSpeed);
        RequireFinite(nameof(PreyVision), PreyVision);
        RequireFinite(nameof(PredatorMaxSpeed), PredatorMaxSpeed);
        RequireFinite(nameof(PredatorVision), PredatorVision);
        RequireFinite(nameof(MutationRate), MutationRate);
        RequireFinite(nameof(PreyBaseEnergyCost), PreyBaseEnergyCost);
        RequireFinite(nameof(PredatorBaseEnergyCost), PredatorBaseEnergyCost);
        RequireFinite(nameof(MoveEnergyCoefficient), MoveEnergyCoefficient);
        RequireFinite(nameof(InitialPreyEnergy), InitialPreyEnergy);
        RequireFinite(nameof(InitialPredatorEnergy), InitialPredatorEnergy);
        RequireFinite(nameof(GrassEnergy), GrassEnergy);
        RequireFinite(nameof(CatchEnergy), CatchEnergy);
        RequireFinite(nameof(CatchRadius), CatchRadius);
        RequireFinite(nameof(PreyReproduceEnergy), PreyReproduceEnergy);
        RequireFinite(nameof(PredatorReproduceEnergy), PredatorReproduceEnergy);

        Require(WorldWidth > 0, nameof(WorldWidth), "phải dương.");
        Require(WorldHeight > 0, nameof(WorldHeight), "phải dương.");
        Require(GridColumns > 0, nameof(GridColumns), "phải dương.");
        Require(GridRows > 0, nameof(GridRows), "phải dương.");
        Require(Dt > 0 && Dt <= 0.1, nameof(Dt), "phải thuộc (0, 0.1] giây.");
        Require(PreyMaxSpeed is >= Genome.MinSpeed and <= Genome.MaxSpeedLimit, nameof(PreyMaxSpeed), "phải thuộc [50, 300] px/s.");
        Require(PredatorMaxSpeed is >= Genome.MinSpeed and <= Genome.MaxSpeedLimit, nameof(PredatorMaxSpeed), "phải thuộc [50, 300] px/s.");
        Require(PreyVision is >= Genome.MinVision and <= Genome.MaxVision, nameof(PreyVision), "phải thuộc [30, 160] px.");
        Require(PredatorVision is >= Genome.MinVision and <= Genome.MaxVision, nameof(PredatorVision), "phải thuộc [30, 160] px.");
        Require(MutationRate is >= 0 and <= 1, nameof(MutationRate), "phải thuộc [0, 1].");
        Require(MaxAcceleration > 0, nameof(MaxAcceleration), "phải dương.");
        Require(SeparationRadius > 0, nameof(SeparationRadius), "phải dương.");
        Require(WeightSeparation >= 0 && WeightAlignment >= 0 && WeightCohesion >= 0 && WeightSeek >= 0 && WeightFlee >= 0 && PredatorWeightSeek >= 0,
            "Weight*", "các trọng số không được âm.");
        Require(MaxAgents > 0, nameof(MaxAgents), "phải dương.");
        Require(LifeStepInterval > 0, nameof(LifeStepInterval), "phải dương.");
        Require(GrassSeedPerStep >= 0, nameof(GrassSeedPerStep), "không được âm.");
        RequireNotNegative(nameof(PreyBaseEnergyCost), PreyBaseEnergyCost);
        RequireNotNegative(nameof(PredatorBaseEnergyCost), PredatorBaseEnergyCost);
        RequireNotNegative(nameof(MoveEnergyCoefficient), MoveEnergyCoefficient);
        RequireNotNegative(nameof(CatchRadius), CatchRadius);
        RequireEnergyAmount(nameof(InitialPreyEnergy), InitialPreyEnergy);
        RequireEnergyAmount(nameof(InitialPredatorEnergy), InitialPredatorEnergy);
        RequireEnergyAmount(nameof(GrassEnergy), GrassEnergy);
        RequireEnergyAmount(nameof(CatchEnergy), CatchEnergy);
        Require(PreyReproduceEnergy > 0, nameof(PreyReproduceEnergy), "phải dương.");
        Require(PredatorReproduceEnergy > 0, nameof(PredatorReproduceEnergy), "phải dương.");
        Require(Enum.IsDefined(NeighborSearch), nameof(NeighborSearch), "không phải thuật toán tìm lân cận đã biết.");
    }

    private static void RequireNotNegative(string name, double value) => Require(value >= 0, name, "không được âm.");

    // Upper bound so that adding energy gains can never overflow to Infinity.
    private static void RequireEnergyAmount(string name, double value) =>
        Require(value is >= 0 and <= 1e300, name, "phải thuộc [0, 1e300].");

    private static void Require(bool condition, string name, string message)
    {
        if (!condition)
        {
            throw new InvalidParameterException(name, message);
        }
    }

    private static void RequireFinite(string name, double value)
    {
        if (!double.IsFinite(value))
        {
            throw new InvalidParameterException(name, "phải là số hữu hạn.");
        }
    }
}
