
namespace BoidsLife.Core.Model;

public enum AgentKind
{
    Prey,
    Predator,
}

/// <summary>
/// Tác tử tự trị. Hành vi lái là danh sách các cặp (chiến lược, trọng số) — Strategy Pattern:
/// thêm hành vi mới chỉ cần thêm lớp <see cref="ISteeringBehavior"/>, không sửa lớp này (OCP).
/// </summary>
public abstract class AutonomousAgent
{
    private readonly List<(ISteeringBehavior Behavior, Func<AutonomousAgent, SimParams, double> WeightOf)> _behaviors = new();

    protected AutonomousAgent(int id, Vector2D position, Vector2D velocity, double energy, Genome genes, double mass)
    {
        Id = id;
        Position = position;
        Velocity = velocity;
        Energy = energy;
        Genes = genes;
        Mass = mass;
    }

    public int Id { get; }

    public abstract AgentKind Kind { get; }

    public Vector2D Position { get; private set; }

    public Vector2D Velocity { get; private set; }

    public double Energy { get; private set; }

    public Genome Genes { get; }

    public double Mass { get; }

    public bool IsDead { get; private set; }

    public void AddBehavior(ISteeringBehavior behavior, Func<AutonomousAgent, SimParams, double> weightOf) =>
        _behaviors.Add((behavior, weightOf));

    /// <summary>a = (Σ w_k * F_k) / m, bị chặn bởi gia tốc tối đa.</summary>
    public Vector2D CalculateSteering(World world)
    {
        Vector2D total = Vector2D.Zero;
        foreach ((ISteeringBehavior behavior, Func<AutonomousAgent, SimParams, double> weightOf) in _behaviors)
        {
            total += behavior.CalculateForce(this, world) * weightOf(this, world.Params);
        }

        return (total / Mass).ClampLength(world.Params.MaxAcceleration);
    }

    public abstract void Update(double dt, World world);

    /// <summary>Tâm mục tiêu thức ăn gần nhất trong tầm nhìn (ô cỏ với con mồi, con mồi với kẻ săn mồi).</summary>
    public abstract Vector2D? FindFoodTarget(World world);

    public bool CanReproduce(SimParams parameters) => !IsDead && Energy >= ReproduceThreshold(parameters);

    /// <summary>Sinh con: cha/mẹ mất một nửa năng lượng, con nhận nửa còn lại.</summary>
    public AutonomousAgent Reproduce(int childId, Vector2D childPosition, Genome childGenes)
    {
        Energy /= 2;
        return CreateOffspring(childId, childPosition, Velocity, childGenes, Energy);
    }

    public void ConsumeEnergy(double amount)
    {
        Energy -= amount;
        if (Energy <= 0)
        {
            Kill();
        }
    }

    public void GainEnergy(double amount) => Energy += amount;

    public void Kill() => IsDead = true;

    protected abstract double BaseEnergyCost(SimParams parameters);

    protected abstract double ReproduceThreshold(SimParams parameters);

    protected abstract AutonomousAgent CreateOffspring(int id, Vector2D position, Vector2D velocity, Genome genes, double energy);

    /// <summary>Tích phân Euler nửa ẩn, bọc biên xuyến và trừ năng lượng: dE = (E_base + α|v|²)·dt.</summary>
    protected void Move(double dt, World world)
    {
        SimParams parameters = world.Params;
        try
        {
            Velocity = (Velocity + CalculateSteering(world) * dt).ClampLength(Genes.MaxSpeed);
            Position = world.Space.Wrap(Position + Velocity * dt);
        }
        catch (InvalidParameterException exception)
        {
            // Vector2D rejects NaN/Infinity; add which agent and tick failed.
            throw new SimulationException($"Tác tử Id={Id} có vận tốc hoặc vị trí không hữu hạn sau tích phân tại tick {world.Tick}.", exception);
        }

        ConsumeEnergy((BaseEnergyCost(parameters) + parameters.MoveEnergyCoefficient * Velocity.LengthSquared) * dt);
    }
}
