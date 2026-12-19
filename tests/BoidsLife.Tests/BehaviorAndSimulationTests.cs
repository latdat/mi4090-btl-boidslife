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

        Assert.That(prey.Energy - before, Is.EqualTo(world.Params.GrassEnergy));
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
    }

    private sealed class SpyNeighborSearch : INeighborSearch
    {
        public int RebuildCount { get; private set; }

        public void Rebuild(IReadOnlyList<AutonomousAgent> agents) => RebuildCount++;

        public void Query(Vector2D center, double radius, List<AutonomousAgent> results)
        {
        }
    }
}
