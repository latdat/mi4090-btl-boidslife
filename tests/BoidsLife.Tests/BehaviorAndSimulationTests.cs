using BoidsLife.Core.Config;
using BoidsLife.Core.Model;
using BoidsLife.Core.Solver;

namespace BoidsLife.Tests;

[TestFixture]
public class BehaviorAndSimulationTests
{
    [Test(Description = "TC-09 Lực tách đàn đẩy ngược chiều lân cận")]
    public void TC09_Separation_PushesAwayFromNeighbor()
    {
        World world = TestWorlds.Empty();
        AutonomousAgent self = world.AddPrey(new Vector2D(100, 100), Vector2D.Zero);
        world.AddPrey(new Vector2D(110, 100), Vector2D.Zero);
        world.RefreshIndex();

        Vector2D force = new Separation().CalculateForce(self, world);

        // F = -(r_j - r_i) / |r_j - r_i|² = -(10, 0) / 100
        Assert.That(force.X, Is.EqualTo(-0.1).Within(TestWorlds.Tolerance));
        Assert.That(force.Y, Is.EqualTo(0).Within(TestWorlds.Tolerance));
    }

    [Test(Description = "TC-10 Kẻ săn mồi sinh lực hướng về con mồi")]
    public void TC10_SeekFood_PredatorForceDirectedToPrey()
    {
        World world = TestWorlds.Empty();
        AutonomousAgent predator = world.AddPredator(new Vector2D(100, 100), Vector2D.Zero);
        world.AddPrey(new Vector2D(160, 180), Vector2D.Zero);
        world.RefreshIndex();

        Vector2D force = new SeekFood().CalculateForce(predator, world);

        Assert.That(force.X, Is.EqualTo(0.6).Within(TestWorlds.Tolerance));
        Assert.That(force.Y, Is.EqualTo(0.8).Within(TestWorlds.Tolerance));
    }

    [Test]
    public void FleePredator_PreyAcceleratesAwayFromPredator()
    {
        World world = TestWorlds.Empty();
        AutonomousAgent prey = world.AddPrey(new Vector2D(100, 100), Vector2D.Zero);
        world.AddPredator(new Vector2D(120, 100), Vector2D.Zero);
        world.RefreshIndex();

        Vector2D force = new FleePredator().CalculateForce(prey, world);

        Assert.That(force.X, Is.LessThan(0));
        Assert.That(force.Y, Is.EqualTo(0).Within(TestWorlds.Tolerance));
    }

    [Test(Description = "TC-11 Cùng Seed cho kết quả tái lập 100% sau 100 tick")]
    public void TC11_SameSeed_ProducesIdenticalPositionsAfter100Ticks()
    {
        var scenario = new Scenario { Params = new SimParams { Seed = 42 }, PreyCount = 60, PredatorCount = 3 };
        var first = new SimulationEngine(WorldFactory.Build(scenario));
        var second = new SimulationEngine(WorldFactory.Build(scenario));

        for (int i = 0; i < 100; i++)
        {
            first.StepTick();
            second.StepTick();
        }

        var positionsA = first.World.Agents.Select(a => a.Position).ToArray();
        var positionsB = second.World.Agents.Select(a => a.Position).ToArray();
        // Exact equality: the same operations in the same order on the same seed must give the same bits; a tolerance would hide a loss of determinism.
        Assert.That(positionsA, Is.EqualTo(positionsB));
    }

    [Test(Description = "TC-13 Bước dt ≤ 0 bị từ chối")]
    public void TC13_NonPositiveTimeStep_Throws()
    {
        World world = TestWorlds.Empty();

        Assert.Throws<ArgumentOutOfRangeException>(() => world.StepSimulation(-0.01));
        Assert.Throws<ArgumentOutOfRangeException>(() => world.StepSimulation(0));
    }

    [Test]
    public void Move_ConsumesEnergyAccordingToFormula()
    {
        SimParams parameters = new SimParams { PreyBaseEnergyCost = 1.0, MoveEnergyCoefficient = 0.00005 };
        World world = TestWorlds.Empty(parameters);
        AutonomousAgent prey = world.AddPrey(new Vector2D(500, 400), new Vector2D(100, 0));
        double before = prey.Energy;

        world.StepSimulation(parameters.Dt);

        // dE = (E_base + α|v|²)·dt = (1 + 0.00005 * 100²) * 0.016
        Assert.That(before - prey.Energy, Is.EqualTo(0.024).Within(1e-9));
        Assert.That(prey.Position.X, Is.EqualTo(501.6).Within(1e-9));
    }

    [Test]
    public void Predator_CatchingPrey_GainsEnergyAndRemovesPrey()
    {
        World world = TestWorlds.Empty(new SimParams { PredatorReproduceEnergy = 1e9 });
        AutonomousAgent predator = world.AddPredator(new Vector2D(100, 100), Vector2D.Zero);
        world.AddPrey(new Vector2D(103, 100), Vector2D.Zero);
        world.RefreshIndex();
        double before = predator.Energy;

        world.StepSimulation(world.Params.Dt);

        Assert.That(world.Count(AgentKind.Prey), Is.EqualTo(0));
        Assert.That(predator.Energy, Is.GreaterThan(before));
    }

    [Test]
    public void Prey_EatingGrass_GainsEnergyAndClearsCell()
    {
        World world = TestWorlds.Empty();
        world.Grid.SetAlive(10, 10, true);
        Vector2D onCell = world.Grid.CellCenter(10, 10);
        var prey = (Boid)world.AddPrey(onCell, Vector2D.Zero);
        double before = prey.Energy;

        prey.ForageFood(world);

        Assert.That(prey.Energy - before, Is.EqualTo(world.Params.GrassEnergy).Within(TestWorlds.Tolerance));
        Assert.That(world.Grid.IsAlive(10, 10), Is.False);
    }

    [Test]
    public void SpatialHash_MatchesBruteForce_ForRandomQueriesIncludingBorders()
    {
        var space = new TorusSpace(1200, 800);
        var random = new SeededRandom(7);
        World world = TestWorlds.Empty();
        for (int i = 0; i < 300; i++)
        {
            world.AddPrey(new Vector2D(random.NextDouble() * 1200, random.NextDouble() * 800), Vector2D.Zero);
        }

        var hash = new SpatialHashGrid(space, 80);
        var brute = new BruteForceNeighborSearch(space);
        hash.Rebuild(world.Agents);
        brute.Rebuild(world.Agents);

        for (int q = 0; q < 200; q++)
        {
            var center = new Vector2D(random.NextDouble() * 1200, random.NextDouble() * 800);
            double radius = 10 + random.NextDouble() * 250;
            var fromHash = new List<AutonomousAgent>();
            var fromBrute = new List<AutonomousAgent>();
            hash.Query(center, radius, fromHash);
            brute.Query(center, radius, fromBrute);

            Assert.That(fromHash.Select(a => a.Id).Order(), Is.EqualTo(fromBrute.Select(a => a.Id).Order()));
        }
    }

    [Test]
    public void World_UsesInjectedNeighborSearchAndRebuildsEachTick()
    {
        var search = new SpyNeighborSearch();
        var world = new World(new SimParams { GrassSeedPerStep = 0 }, new FixedRandom(0.5), search);
        world.AddPrey(new Vector2D(100, 100), Vector2D.Zero);

        world.StepSimulation(world.Params.Dt);
        world.StepSimulation(world.Params.Dt);

        Assert.That(search.RebuildCount, Is.EqualTo(2));
        Assert.That(search.UpdateCount, Is.EqualTo(2), "World reports every moved agent through the INeighborSearch contract.");
    }

    [Test(Description = "Live OCP: hành vi lái mới chỉ khai báo trong project test, Core không sửa")]
    public void NewSteeringBehavior_PluggedInWithoutChangingCore_ChangesVelocityByWeightedForce()
    {
        World plain = TestWorlds.Empty();
        World windy = TestWorlds.Empty();
        AutonomousAgent plainPrey = plain.AddPrey(new Vector2D(100, 100), Vector2D.Zero);
        AutonomousAgent windyPrey = windy.AddPrey(new Vector2D(100, 100), Vector2D.Zero);
        windyPrey.AddBehavior(new ConstantWind(new Vector2D(1, 0)), (_, _) => 10);

        double dt = plain.Params.Dt;
        plain.StepSimulation(dt);
        windy.StepSimulation(dt);

        // Extra acceleration = w·F/m = 10·(1, 0)/m, so Δv = (10/m)·dt on x only.
        Assert.That(windyPrey.Velocity.X - plainPrey.Velocity.X, Is.EqualTo(10 / windyPrey.Mass * dt).Within(TestWorlds.Tolerance));
        Assert.That(windyPrey.Velocity.Y - plainPrey.Velocity.Y, Is.EqualTo(0).Within(TestWorlds.Tolerance));
    }

    [Test]
    public void SpatialHash_UpdatesBucketAfterAgentCrossesBoundaryDuringTick()
    {
        SimParams parameters = new()
        {
            WeightSeparation = 0,
            WeightAlignment = 0,
            WeightCohesion = 0,
            WeightSeek = 0,
            WeightFlee = 0,
            GrassSeedPerStep = 0,
        };
        var space = new TorusSpace(parameters.WorldWidth, parameters.WorldHeight);
        var search = new SpatialHashGrid(space, 80);
        var world = new World(parameters, new FixedRandom(0.5), search);
        world.AddPrey(new Vector2D(79, 100), new Vector2D(140, 0));
        AutonomousAgent stationary = world.AddPrey(new Vector2D(82, 100), Vector2D.Zero);

        world.StepSimulation(parameters.Dt);

        List<AutonomousAgent> neighbors = world.GetNeighbors(stationary.Position, 2, AgentKind.Prey, stationary);

        Assert.That(neighbors.Select(agent => agent.Id), Is.EquivalentTo(new[] { 1 }));
    }

    [Test]
    public void BruteForceAndSpatialHash_KeepTheSameNeighborSetsAcrossTicks()
    {
        Scenario scenario = new()
        {
            PreyCount = 60,
            PredatorCount = 3,
            Params = new SimParams
            {
                InitialPreyEnergy = 100_000,
                InitialPredatorEnergy = 100_000,
                PreyReproduceEnergy = 1_000_000,
                PredatorReproduceEnergy = 1_000_000,
                GrassSeedPerStep = 0,
                Seed = 42,
            },
        };
        var brute = new SimulationEngine(WorldFactory.Build(scenario with { Params = scenario.Params with { NeighborSearch = NeighborSearchKind.BruteForce } }));
        var hash = new SimulationEngine(WorldFactory.Build(scenario with { Params = scenario.Params with { NeighborSearch = NeighborSearchKind.SpatialHash } }));

        for (int tick = 0; tick < 40; tick++)
        {
            brute.World.RefreshIndex();
            hash.World.RefreshIndex();
            foreach (AutonomousAgent expected in brute.World.Agents)
            {
                AutonomousAgent actual = hash.World.Agents.Single(agent => agent.Id == expected.Id);
                AssertNeighborSetEqual(brute.World, hash.World, expected, actual, expected.Genes.VisionRadius, expected.Kind);
                AssertNeighborSetEqual(brute.World, hash.World, expected, actual, brute.World.Params.SeparationRadius, expected.Kind);
                AssertNeighborSetEqual(brute.World, hash.World, expected, actual, expected.Genes.VisionRadius, AgentKind.Predator);
            }

            brute.StepTick();
            hash.StepTick();
        }
    }

    private static void AssertNeighborSetEqual(World first, World second, AutonomousAgent firstAgent, AutonomousAgent secondAgent, double radius, AgentKind kind)
    {
        int[] firstIds = first.GetNeighbors(firstAgent.Position, radius, kind, firstAgent).Select(agent => agent.Id).Order().ToArray();
        int[] secondIds = second.GetNeighbors(secondAgent.Position, radius, kind, secondAgent).Select(agent => agent.Id).Order().ToArray();
        Assert.That(secondIds, Is.EqualTo(firstIds), $"Neighbor set diverged for agent {firstAgent.Id} at tick {first.Tick}.");
    }

    private sealed class ConstantWind(Vector2D force) : ISteeringBehavior
    {
        public Vector2D CalculateForce(AutonomousAgent self, World world) => force;
    }

    private sealed class SpyNeighborSearch : INeighborSearch
    {
        public int RebuildCount { get; private set; }

        public int UpdateCount { get; private set; }

        public void Rebuild(IReadOnlyList<AutonomousAgent> agents) => RebuildCount++;

        public void Update(AutonomousAgent agent) => UpdateCount++;

        public void Query(Vector2D center, double radius, List<AutonomousAgent> results)
        {
        }
    }
}
