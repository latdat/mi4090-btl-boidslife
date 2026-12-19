
namespace BoidsLife.Core.Model;

/// <summary>Con mồi: bay theo bầy (Reynolds), ăn cỏ Game of Life, trốn kẻ săn mồi.</summary>
public sealed class Boid : AutonomousAgent
{
    private const double PreyMass = 1.0;

    public Boid(int id, Vector2D position, Vector2D velocity, double energy, Genome genes)
        : base(id, position, velocity, energy, genes, PreyMass)
    {
        AddBehavior(new Separation(), (a, p) => p.WeightSeparation * a.Genes.Weights[Genome.SeparationIndex]);
        AddBehavior(new Alignment(), (a, p) => p.WeightAlignment * a.Genes.Weights[Genome.AlignmentIndex]);
        AddBehavior(new Cohesion(), (a, p) => p.WeightCohesion * a.Genes.Weights[Genome.CohesionIndex]);
        AddBehavior(new SeekFood(), (a, p) => p.WeightSeek * a.Genes.Weights[Genome.SeekIndex]);
        AddBehavior(new FleePredator(), (_, p) => p.WeightFlee);
    }

    public override AgentKind Kind => AgentKind.Prey;

    public override void Update(double dt, World world)
    {
        Move(dt, world);
        ForageFood(world);
    }

    public override Vector2D? FindFoodTarget(World world) => world.Grid.FindNearestAlive(Position, Genes.VisionRadius);

    /// <summary>Ăn ô cỏ đang đứng lên: ô chuyển sang chết, con mồi nhận năng lượng.</summary>
    public void ForageFood(World world)
    {
        if (world.Grid.TryConsumeAt(Position))
        {
            GainEnergy(world.Params.GrassEnergy);
        }
    }

    protected override double BaseEnergyCost(SimParams parameters) => parameters.PreyBaseEnergyCost;

    protected override double ReproduceThreshold(SimParams parameters) => parameters.PreyReproduceEnergy;

    protected override AutonomousAgent CreateOffspring(int id, Vector2D position, Vector2D velocity, Genome genes, double energy) =>
        new Boid(id, position, velocity, energy, genes);
}
