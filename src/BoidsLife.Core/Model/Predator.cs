
namespace BoidsLife.Core.Model;

/// <summary>Kẻ săn mồi: đuổi con mồi gần nhất, tránh dồn cục với đồng loại, bắt mồi để lấy năng lượng.</summary>
public sealed class Predator : AutonomousAgent
{
    private const double PredatorMass = 1.2;
    private const double PredatorSeparationWeight = 1500;

    public Predator(int id, Vector2D position, Vector2D velocity, double energy, Genome genes)
        : base(id, position, velocity, energy, genes, PredatorMass)
    {
        AddBehavior(new SeekFood(), (_, p) => p.PredatorWeightSeek);
        AddBehavior(new Separation(), (_, _) => PredatorSeparationWeight);
    }

    public override AgentKind Kind => AgentKind.Predator;

    public override void Update(double dt, World world)
    {
        Move(dt, world);
        HuntPrey(world);
    }

    public override Vector2D? FindFoodTarget(World world)
    {
        AutonomousAgent? prey = world.FindNearest(Position, Genes.VisionRadius, AgentKind.Prey, this);
        return prey?.Position;
    }

    /// <summary>Bắt con mồi gần nhất trong bán kính bắt; mỗi bước tối đa một con.</summary>
    public void HuntPrey(World world)
    {
        AutonomousAgent? prey = world.FindNearest(Position, world.Params.CatchRadius, AgentKind.Prey, this);
        if (prey is null)
        {
            return;
        }

        prey.Kill();
        GainEnergy(world.Params.CatchEnergy);
    }

    protected override double BaseEnergyCost(SimParams parameters) => parameters.PredatorBaseEnergyCost;

    protected override double ReproduceThreshold(SimParams parameters) => parameters.PredatorReproduceEnergy;

    protected override AutonomousAgent CreateOffspring(int id, Vector2D position, Vector2D velocity, Genome genes, double energy) =>
        new Predator(id, position, velocity, energy, genes);
}
