using System.Globalization;
using BoidsLife.Core.Config;
using BoidsLife.Core.Model;
using BoidsLife.Core.Solver;

namespace BoidsLife.Tests;

[TestFixture]
public sealed class PlacementTests
{
    [TestCase(NeighborSearchKind.BruteForce, AgentKind.Prey)]
    [TestCase(NeighborSearchKind.SpatialHash, AgentKind.Prey)]
    [TestCase(NeighborSearchKind.BruteForce, AgentKind.Predator)]
    [TestCase(NeighborSearchKind.SpatialHash, AgentKind.Predator)]
    public void PlaceAgent_SetsKindPositionAndIndexesImmediately(NeighborSearchKind searchKind, AgentKind kind)
    {
        // Arrange
        var controller = new SimulationController(EmptyScenario(searchKind));
        var position = new Vector2D(240.5, 160.25);

        // Act
        AutonomousAgent placed = kind == AgentKind.Prey
            ? controller.PlacePrey(position)
            : controller.PlacePredator(position);
        List<AutonomousAgent> neighbors = controller.World.GetNeighbors(position, radius: 1, kind);

        // Assert
        Assert.That(placed.Kind, Is.EqualTo(kind));
        Assert.That(placed.Position.X, Is.EqualTo(position.X).Within(TestWorlds.Tolerance));
        Assert.That(placed.Position.Y, Is.EqualTo(position.Y).Within(TestWorlds.Tolerance));
        Assert.That(neighbors, Does.Contain(placed));
    }

    [Test]
    public void PlantGrass_CreatesStableBlockAfterOneTick()
    {
        // Arrange
        var controller = new SimulationController(EmptyScenario());
        var position = new Vector2D(305, 205);
        (int column, int row) = controller.World.Grid.CellIndexAt(position);

        // Act
        controller.PlantGrass(position);
        controller.StepTick();

        // Assert
        Assert.That(controller.World.Grid.AliveCount, Is.EqualTo(4));
        for (int dc = 0; dc < 2; dc++)
        {
            for (int dr = 0; dr < 2; dr++)
            {
                Assert.That(controller.World.Grid.IsAlive(column + dc, row + dr), Is.True);
            }
        }
    }

    [Test]
    public void PlaceAgent_AtMaxAgents_ThrowsAndKeepsCount()
    {
        // Arrange
        Scenario scenario = EmptyScenario() with
        {
            Params = new SimParams { MaxAgents = 1, GrassSeedPerStep = 0 },
        };
        var controller = new SimulationController(scenario);
        controller.PlacePrey(new Vector2D(100, 100));

        // Act & Assert
        Assert.That(() => { controller.PlacePrey(new Vector2D(200, 200)); }, Throws.TypeOf<InvalidParameterException>());
        Assert.That(() => { controller.PlacePredator(new Vector2D(300, 300)); }, Throws.TypeOf<InvalidParameterException>());
        Assert.That(controller.World.Agents, Has.Count.EqualTo(1));
    }

    [Test]
    public void PlacePrey_DoesNotAdvanceRandomSequence()
    {
        // Arrange
        Scenario scenario = new()
        {
            PreyCount = 5,
            PredatorCount = 1,
            LifePattern = LifePattern.Random,
            Params = new SimParams { Seed = 123 },
        };
        var untouched = new SimulationController(scenario);
        var modified = new SimulationController(scenario);

        // Act
        modified.PlacePrey(new Vector2D(400, 300));
        double expected = untouched.World.Random.NextDouble();
        double actual = modified.World.Random.NextDouble();

        // Assert
        // Exact equality: both generators must be at the same point of the same sequence; a tolerance would hide a shifted sequence.
        Assert.That(actual, Is.EqualTo(expected));
    }

    [Test]
    public void ExportCsv_AfterPlacingBetweenTicks_HasStrictlyIncreasingTicks()
    {
        // Arrange
        var controller = new SimulationController(EmptyScenario(), sampleEveryTicks: 1);
        string path = Path.Combine(Path.GetTempPath(), $"boidslife-placement-{Guid.NewGuid():N}.csv");

        try
        {
            // Act
            for (int i = 0; i < 3; i++)
            {
                controller.StepTick();
            }

            controller.PlacePrey(new Vector2D(100, 100));
            controller.PlacePredator(new Vector2D(200, 200));
            controller.PlantGrass(new Vector2D(300, 300));
            SimSnapshot snapshot = controller.BuildSnapshot();

            for (int i = 0; i < 3; i++)
            {
                controller.StepTick();
            }

            controller.ExportCsv(path);

            // Assert
            int[] ticks = File.ReadAllLines(path)
                .Skip(1)
                .Select(line => int.Parse(line.Split(',')[0], CultureInfo.InvariantCulture))
                .ToArray();
            Assert.That(snapshot.Tick, Is.EqualTo(3));
            Assert.That(ticks, Has.Length.EqualTo(6));
            for (int i = 1; i < ticks.Length; i++)
            {
                Assert.That(ticks[i], Is.GreaterThan(ticks[i - 1]));
            }
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Test]
    public void ResetSimulation_RemovesPlacedAgents()
    {
        // Arrange
        var controller = new SimulationController(EmptyScenario());
        controller.PlacePrey(new Vector2D(100, 100));
        controller.PlacePredator(new Vector2D(200, 200));

        // Act
        controller.ResetSimulation();

        // Assert
        Assert.That(controller.World.Agents, Is.Empty);
    }

    private static Scenario EmptyScenario(NeighborSearchKind searchKind = NeighborSearchKind.SpatialHash) => new()
    {
        PreyCount = 0,
        PredatorCount = 0,
        LifePattern = LifePattern.Empty,
        Params = new SimParams
        {
            NeighborSearch = searchKind,
            GrassSeedPerStep = 0,
        },
    };
}
