using BoidsLife.Core.Config;
using BoidsLife.Core.Model;
using BoidsLife.Core.Solver;

namespace BoidsLife.Tests;

[TestFixture]
public class NeighborSearchSwitchTests
{
    [TestCase(NeighborSearchKind.BruteForce, NeighborSearchKind.SpatialHash, true)]
    [TestCase(NeighborSearchKind.BruteForce, NeighborSearchKind.SpatialHash, false)]
    [TestCase(NeighborSearchKind.SpatialHash, NeighborSearchKind.BruteForce, true)]
    [TestCase(NeighborSearchKind.SpatialHash, NeighborSearchKind.BruteForce, false)]
    public void Controller_SwitchNeighborSearch_PreservesSimulationState(
        NeighborSearchKind initial,
        NeighborSearchKind target,
        bool running)
    {
        // Arrange
        var controller = new SimulationController(CreateScenario(initial));
        controller.Play();
        controller.Advance(10);
        if (!running)
        {
            controller.Pause();
        }

        World worldBefore = controller.World;
        int tickBefore = worldBefore.Tick;
        double timeBefore = worldBefore.Time;
        int[] idsBefore = worldBefore.Agents.Select(a => a.Id).ToArray();
        Vector2D[] positionsBefore = worldBefore.Agents.Select(a => a.Position).ToArray();
        Vector2D[] velocitiesBefore = worldBefore.Agents.Select(a => a.Velocity).ToArray();
        double[] energiesBefore = worldBefore.Agents.Select(a => a.Energy).ToArray();
        bool[] grassBefore = worldBefore.Grid.ToFlatArray();

        // Act
        controller.UpdateParams(worldBefore.Params with { NeighborSearch = target });

        // Assert — exact equality is valid because switching does not compute a step.
        Assert.That(controller.World, Is.SameAs(worldBefore));
        Assert.That(controller.IsRunning, Is.EqualTo(running));
        Assert.That(controller.World.Params.NeighborSearch, Is.EqualTo(target));
        Assert.That(controller.World.Tick, Is.EqualTo(tickBefore));
        Assert.That(controller.World.Time, Is.EqualTo(timeBefore));
        Assert.That(controller.World.Agents.Select(a => a.Id), Is.EqualTo(idsBefore));
        Assert.That(controller.World.Agents.Select(a => a.Position), Is.EqualTo(positionsBefore));
        Assert.That(controller.World.Agents.Select(a => a.Velocity), Is.EqualTo(velocitiesBefore));
        Assert.That(controller.World.Agents.Select(a => a.Energy), Is.EqualTo(energiesBefore));
        Assert.That(controller.World.Grid.ToFlatArray(), Is.EqualTo(grassBefore));
    }

    [TestCase(NeighborSearchKind.BruteForce, NeighborSearchKind.SpatialHash)]
    [TestCase(NeighborSearchKind.SpatialHash, NeighborSearchKind.BruteForce)]
    public void Controller_SwitchNeighborSearch_MatchesOtherAlgorithmNeighborSetsImmediatelyAndFor20Ticks(
        NeighborSearchKind initial,
        NeighborSearchKind target)
    {
        // Arrange
        var controller = new SimulationController(CreateScenario(initial));
        controller.Play();
        controller.Advance(10);

        // Act
        controller.UpdateParams(controller.World.Params with { NeighborSearch = target });

        // Assert — compare sorted id sets rather than trajectories because result order differs (see docs/strategy-divergence.md).
        AssertMatchesReferenceSearch(controller.World, initial);
        for (int step = 0; step < 20; step++)
        {
            controller.StepTick();
            AssertMatchesReferenceSearch(controller.World, initial);
        }
    }

    [TestCase(NeighborSearchKind.SpatialHash, NeighborSearchKind.BruteForce)]
    [TestCase(NeighborSearchKind.BruteForce, NeighborSearchKind.SpatialHash)]
    public void Controller_Reset_KeepsSelectedNeighborSearch(NeighborSearchKind initial, NeighborSearchKind selected)
    {
        // Arrange
        var controller = new SimulationController(CreateScenario(initial));
        controller.UpdateParams(controller.World.Params with { NeighborSearch = selected });
        controller.Play();
        controller.Advance(5);

        // Act
        controller.ResetSimulation();

        // Assert
        Assert.That(controller.World.Tick, Is.EqualTo(0));
        Assert.That(controller.World.Params.NeighborSearch, Is.EqualTo(selected));
        Assert.That(controller.Scenario.Params.NeighborSearch, Is.EqualTo(selected));
    }

    [TestCase(NeighborSearchKind.SpatialHash, NeighborSearchKind.BruteForce)]
    [TestCase(NeighborSearchKind.BruteForce, NeighborSearchKind.SpatialHash)]
    public void Controller_LoadScenario_UsesScenarioNeighborSearch(NeighborSearchKind current, NeighborSearchKind loaded)
    {
        // Arrange
        var controller = new SimulationController(CreateScenario(current));

        // Act
        controller.LoadScenario(CreateScenario(loaded));

        // Assert
        Assert.That(controller.World.Params.NeighborSearch, Is.EqualTo(loaded));
        Assert.That(controller.Scenario.Params.NeighborSearch, Is.EqualTo(loaded));
    }

    [Test]
    public void Controller_AverageStepMilliseconds_TracksMeasurementsAndResetsOnSwitch()
    {
        // Arrange
        var controller = new SimulationController(CreateScenario(NeighborSearchKind.SpatialHash));

        // Assert (before the first tick)
        Assert.That(controller.AverageStepMilliseconds, Is.Null);

        // Act & Assert (after ticks)
        controller.Play();
        controller.Advance(5);
        Assert.That(controller.AverageStepMilliseconds, Is.GreaterThan(0.0));

        // Act & Assert (immediately after switching algorithm)
        controller.UpdateParams(controller.World.Params with { NeighborSearch = NeighborSearchKind.BruteForce });
        Assert.That(controller.AverageStepMilliseconds, Is.Null);
    }

    [Test]
    public void World_ApplyParams_KeepsInjectedSearchWhenAlgorithmIsUnchanged()
    {
        // Arrange
        var spy = new SpyNeighborSearch();
        var world = new World(new SimParams { NeighborSearch = NeighborSearchKind.SpatialHash, GrassSeedPerStep = 0 }, new FixedRandom(0.5), spy);
        world.AddPrey(new Vector2D(100, 100), Vector2D.Zero);

        // Act
        world.ApplyParams(world.Params with { WeightSeparation = 1234 });
        world.GetNeighbors(new Vector2D(100, 100), 50);

        // Assert
        Assert.That(spy.QueryCount, Is.EqualTo(1));
        Assert.That(spy.RebuildCount, Is.EqualTo(0));

        // Act (changing NeighborSearch replaces the injected instance and rebuilds immediately)
        world.ApplyParams(world.Params with { NeighborSearch = NeighborSearchKind.BruteForce });
        List<AutonomousAgent> neighbors = world.GetNeighbors(new Vector2D(100, 100), 50);

        // Assert
        Assert.That(spy.QueryCount, Is.EqualTo(1));
        Assert.That(spy.RebuildCount, Is.EqualTo(0));
        Assert.That(neighbors.Select(a => a.Id), Is.EqualTo(new[] { 1 }));
    }

    private static Scenario CreateScenario(NeighborSearchKind kind) => new()
    {
        PreyCount = 60,
        PredatorCount = 3,
        Params = new SimParams
        {
            Seed = 42,
            NeighborSearch = kind,
            InitialPreyEnergy = 100_000,
            InitialPredatorEnergy = 100_000,
            PreyReproduceEnergy = 1_000_000,
            PredatorReproduceEnergy = 1_000_000,
        },
    };

    private static void AssertMatchesReferenceSearch(World world, NeighborSearchKind referenceKind)
    {
        INeighborSearch reference = NeighborSearchFactory.Create(world.Space, referenceKind);
        reference.Rebuild(world.Agents);

        foreach (AutonomousAgent agent in world.Agents)
        {
            double[] radii = [world.Params.SeparationRadius, agent.Genes.VisionRadius];
            foreach (double radius in radii)
            {
                int[] actualIds = world.GetNeighbors(agent.Position, radius, exclude: agent)
                    .Select(a => a.Id)
                    .Order()
                    .ToArray();

                var expected = new List<AutonomousAgent>();
                reference.Query(agent.Position, radius, expected);
                int[] expectedIds = expected
                    .Where(a => !a.IsDead && !ReferenceEquals(a, agent))
                    .Select(a => a.Id)
                    .Order()
                    .ToArray();

                Assert.That(actualIds, Is.EqualTo(expectedIds),
                    $"Neighbor set diverged for agent {agent.Id} at tick {world.Tick} (radius {radius}).");
            }
        }
    }

    private sealed class SpyNeighborSearch : INeighborSearch
    {
        public int RebuildCount { get; private set; }

        public int QueryCount { get; private set; }

        public void Rebuild(IReadOnlyList<AutonomousAgent> agents) => RebuildCount++;

        public void Query(Vector2D center, double radius, List<AutonomousAgent> results) => QueryCount++;
    }
}
