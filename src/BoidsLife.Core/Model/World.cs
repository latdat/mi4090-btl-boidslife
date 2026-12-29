
namespace BoidsLife.Core.Model;

/// <summary>
/// Môi trường mô phỏng: sở hữu toàn bộ tác tử, lưới cỏ Game of Life, chỉ mục lân cận và nguồn ngẫu nhiên.
/// Hoàn toàn độc lập với giao diện.
/// </summary>
public sealed class World
{
    private const double BirthScatterRadius = 6;

    private readonly List<AutonomousAgent> _agents = new();
    private readonly IReadOnlyList<AutonomousAgent> _agentsView;
    private INeighborSearch _search;
    private int _nextId = 1;

    public World(SimParams parameters)
        : this(parameters, new SeededRandom(parameters.Seed), CreateSearch(parameters))
    {
    }

    public World(SimParams parameters, IRandomSource random)
        : this(parameters, random, CreateSearch(parameters))
    {
    }

    public World(SimParams parameters, IRandomSource random, INeighborSearch search)
    {
        parameters.Validate();
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(search);
        _agentsView = _agents.AsReadOnly();
        Params = parameters;
        Random = random;
        Space = new TorusSpace(parameters.WorldWidth, parameters.WorldHeight);
        Grid = new LifeGrid(parameters.GridColumns, parameters.GridRows, Space);
        _search = search;
    }

    public SimParams Params { get; private set; }

    public TorusSpace Space { get; }

    public LifeGrid Grid { get; }

    public IRandomSource Random { get; }

    public int Tick { get; private set; }

    public double Time => Tick * Params.Dt;

    public IReadOnlyList<AutonomousAgent> Agents => _agentsView;

    public int Count(AgentKind kind) => _agents.Count(a => a.Kind == kind && !a.IsDead);

    /// <summary>Cập nhật tham số động lực học và thuật toán tìm lân cận khi đang chạy. Kích thước thế giới, lưới và Seed cần Reset.</summary>
    public void ApplyParams(SimParams updated)
    {
        updated.Validate();
        bool structural = updated.WorldWidth != Params.WorldWidth || updated.WorldHeight != Params.WorldHeight
            || updated.GridColumns != Params.GridColumns || updated.GridRows != Params.GridRows
            || updated.Seed != Params.Seed;
        if (structural)
        {
            throw new InvalidParameterException("Structure", "kích thước thế giới, lưới và Seed chỉ đổi được sau khi Reset.");
        }

        if (updated.NeighborSearch != Params.NeighborSearch)
        {
            INeighborSearch search = NeighborSearchFactory.Create(Space, updated.NeighborSearch);
            search.Rebuild(_agents);
            _search = search;
        }

        Params = updated;
    }

    /// <summary>Dựng lại chỉ mục lân cận sau khi thêm tác tử hoặc đổi vị trí ngoài vòng lặp mô phỏng.</summary>
    public void RefreshIndex() => _search.Rebuild(_agents);

    public AutonomousAgent AddPrey(Vector2D position, Vector2D velocity) =>
        AddAgent(new Boid(_nextId++, Space.Wrap(position), velocity, Params.InitialPreyEnergy,
            Genome.Create(Params.PreyMaxSpeed, Params.PreyVision)));

    public AutonomousAgent AddPredator(Vector2D position, Vector2D velocity) =>
        AddAgent(new Predator(_nextId++, Space.Wrap(position), velocity, Params.InitialPredatorEnergy,
            Genome.Create(Params.PredatorMaxSpeed, Params.PredatorVision)));

    /// <summary>Danh sách tác tử còn sống trong bán kính (kèm bộ lọc loài và loại trừ một tác tử).</summary>
    public List<AutonomousAgent> GetNeighbors(Vector2D center, double radius, AgentKind? kind = null, AutonomousAgent? exclude = null)
    {
        var found = new List<AutonomousAgent>();
        _search.Query(center, radius, found);
        found.RemoveAll(a => a.IsDead || ReferenceEquals(a, exclude) || (kind.HasValue && a.Kind != kind.Value));
        return found;
    }

    public AutonomousAgent? FindNearest(Vector2D center, double radius, AgentKind kind, AutonomousAgent? exclude = null)
    {
        AutonomousAgent? best = null;
        double bestDistanceSquared = double.MaxValue;
        foreach (AutonomousAgent candidate in GetNeighbors(center, radius, kind, exclude))
        {
            double distanceSquared = Space.MinImageDelta(center, candidate.Position).LengthSquared;
            if (distanceSquared < bestDistanceSquared)
            {
                bestDistanceSquared = distanceSquared;
                best = candidate;
            }
        }

        return best;
    }

    /// <summary>Tiến mô phỏng một bước thời gian dt (giây).</summary>
    public void StepSimulation(double dt)
    {
        if (!double.IsFinite(dt) || dt <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(dt), dt, "Bước thời gian dt phải dương.");
        }

        RefreshIndex();
        foreach (AutonomousAgent agent in _agents.ToArray())
        {
            if (!agent.IsDead)
            {
                agent.Update(dt, this);
                _search.Update(agent);
            }
        }

        ResolveBirths();
        _agents.RemoveAll(a => a.IsDead);
        StepGrass();
        Tick++;
    }

    private AutonomousAgent AddAgent(AutonomousAgent agent)
    {
        _agents.Add(agent);
        return agent;
    }

    private void ResolveBirths()
    {
        foreach (AutonomousAgent parent in _agents.ToArray())
        {
            if (_agents.Count >= Params.MaxAgents)
            {
                return;
            }

            if (!parent.CanReproduce(Params))
            {
                continue;
            }

            AutonomousAgent? mate = FindNearest(parent.Position, parent.Genes.VisionRadius, parent.Kind, parent);
            Genome inherited = mate is null ? parent.Genes : parent.Genes.Crossover(mate.Genes, Random);
            Vector2D offset = new((Random.NextDouble() * 2 - 1) * BirthScatterRadius, (Random.NextDouble() * 2 - 1) * BirthScatterRadius);
            AddAgent(parent.Reproduce(_nextId++, Space.Wrap(parent.Position + offset), inherited.Mutate(Params.MutationRate, Random)));
        }
    }

    private void StepGrass()
    {
        if (Tick % Params.LifeStepInterval != 0)
        {
            return;
        }

        Grid.Step();
        Grid.Seed(Random, Params.GrassSeedPerStep);
    }

    private static INeighborSearch CreateSearch(SimParams parameters)
    {
        parameters.Validate();
        return NeighborSearchFactory.Create(
            new TorusSpace(parameters.WorldWidth, parameters.WorldHeight), parameters.NeighborSearch);
    }
}
