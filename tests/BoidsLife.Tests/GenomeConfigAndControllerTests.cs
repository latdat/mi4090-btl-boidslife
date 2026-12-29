using BoidsLife.Core.Config;
using BoidsLife.Core.Model;
using BoidsLife.Core.Solver;
using System.Diagnostics;

namespace BoidsLife.Tests;

[TestFixture]
public class GenomeConfigAndControllerTests
{
    [Test(Description = "TC-12 Sau Mutate, maxSpeed luôn thuộc [50, 300] kể cả khi nguồn ngẫu nhiên ở cực trị")]
    [TestCase(0.0)]
    [TestCase(0.999999999)]
    public void TC12_Mutate_KeepsGenesInsideValidRange(double extremeRandomValue)
    {
        Genome genome = Genome.Create(maxSpeed: 290, visionRadius: 150);
        var stub = new FixedRandom(extremeRandomValue);

        for (int i = 0; i < 200; i++)
        {
            genome = genome.Mutate(rate: 0.9, stub);
        }

        Assert.That(genome.MaxSpeed, Is.InRange(Genome.MinSpeed, Genome.MaxSpeedLimit));
        Assert.That(genome.VisionRadius, Is.InRange(Genome.MinVision, Genome.MaxVision));
        Assert.That(genome.Weights, Has.All.InRange(Genome.MinWeight, Genome.MaxWeight));
    }

    [Test]
    public void Crossover_TakesEachGeneFromOneOfTheParents()
    {
        Genome fast = Genome.Create(250, 140);
        Genome slow = Genome.Create(60, 40);

        Genome child = fast.Crossover(slow, new FixedRandom(0.7));

        Assert.That(child.MaxSpeed, Is.EqualTo(60).Within(TestWorlds.Tolerance));
        Assert.That(child.VisionRadius, Is.EqualTo(40).Within(TestWorlds.Tolerance));
    }

    [Test]
    public void GenomeWeights_CannotBeMutatedThroughReadOnlyView()
    {
        Genome genome = Genome.Create(140, 80);
        var weights = (IList<double>)genome.Weights;

        Assert.Throws<NotSupportedException>(() => weights[Genome.SeparationIndex] = 2.0);
        Assert.That(genome.Weights[Genome.SeparationIndex], Is.EqualTo(1.0).Within(TestWorlds.Tolerance));
    }

    [Test]
    public void WorldAgents_CannotBeMutatedThroughReadOnlyView()
    {
        World world = TestWorlds.Empty();
        world.AddPrey(new Vector2D(100, 100), Vector2D.Zero);
        var agents = (IList<AutonomousAgent>)world.Agents;

        Assert.Throws<NotSupportedException>(() => agents.Clear());
        Assert.That(world.Agents, Has.Count.EqualTo(1));
    }

    [Test(Description = "TC-14 JSON hỏng cú pháp ném CustomConfigException")]
    public void TC14_MalformedPresetJson_ThrowsCustomConfigException()
    {
        Assert.Throws<CustomConfigException>(() => ConfigLoader.ParseScenario("{ \"Name\": "));
    }

    [Test]
    public void Preset_WithOutOfRangeParameter_IsRejectedWithClearError()
    {
        const string json = "{ \"Params\": { \"Dt\": -1 } }";

        var error = Assert.Throws<CustomConfigException>(() => ConfigLoader.ParseScenario(json));

        Assert.That(error!.Message, Does.Contain("Dt"));
    }

    [Test]
    public void Preset_WithUnknownField_IsRejected()
    {
        Assert.Throws<CustomConfigException>(() => ConfigLoader.ParseScenario("{ \"Nmae\": \"typo\" }"));
    }

    [Test]
    public void Preset_SeedControlsInitialRandomState()
    {
        Scenario seedSeven = ConfigLoader.ParseScenario("{ \"Params\": { \"Seed\": 7 }, \"PreyCount\": 10, \"PredatorCount\": 1 }");
        Scenario seedFortyTwo = ConfigLoader.ParseScenario("{ \"Params\": { \"Seed\": 42 }, \"PreyCount\": 10, \"PredatorCount\": 1 }");

        Vector2D[] positionsSeven = WorldFactory.Build(seedSeven).Agents.Select(a => a.Position).ToArray();
        Vector2D[] positionsFortyTwo = WorldFactory.Build(seedFortyTwo).Agents.Select(a => a.Position).ToArray();

        double[] coordinatesSeven = positionsSeven.SelectMany(p => new[] { p.X, p.Y }).ToArray();
        double[] coordinatesFortyTwo = positionsFortyTwo.SelectMany(p => new[] { p.X, p.Y }).ToArray();
        Assert.That(coordinatesSeven, Is.Not.EqualTo(coordinatesFortyTwo).Within(TestWorlds.Tolerance));
    }

    [Test]
    public void Preset_SameSeedProducesIdenticalInitialRandomState()
    {
        const string json = "{ \"Params\": { \"Seed\": 7 }, \"PreyCount\": 10, \"PredatorCount\": 1 }";
        Scenario firstScenario = ConfigLoader.ParseScenario(json);
        Scenario secondScenario = ConfigLoader.ParseScenario(json);

        Vector2D[] firstPositions = WorldFactory.Build(firstScenario).Agents.Select(a => a.Position).ToArray();
        Vector2D[] secondPositions = WorldFactory.Build(secondScenario).Agents.Select(a => a.Position).ToArray();

        // Exact equality: the same operations in the same order on the same seed must give the same bits; a tolerance would hide a loss of determinism.
        Assert.That(firstPositions, Is.EqualTo(secondPositions));
    }

    [Test]
    public void Preset_SeedDefaultsTo42WhenMissing()
    {
        Assert.That(ConfigLoader.ParseScenario("{}").Params.Seed, Is.EqualTo(42));
    }

    [Test]
    public void Preset_WithInvalidSeedType_IsRejectedWithCustomConfigException()
    {
        Assert.Throws<CustomConfigException>(() => ConfigLoader.ParseScenario("{ \"Params\": { \"Seed\": \"seven\" } }"));
    }

    [Test]
    public void AllShippedPresets_LoadAndBuildAWorld()
    {
        string presetDirectory = FindPresetDirectory();

        foreach (string path in Directory.GetFiles(presetDirectory, "*.json"))
        {
            Scenario scenario = ConfigLoader.LoadScenario(path);
            Assert.DoesNotThrow(() => WorldFactory.Build(scenario), path);
        }
    }

    [Test]
    public void Engine_NotifiesAttachedObserversEveryTick_UntilDetached()
    {
        var spy = new SpyObserver();
        var engine = new SimulationEngine(WorldFactory.Build(new Scenario { PreyCount = 10, PredatorCount = 1 }));
        engine.Attach(spy);

        engine.StepTick();
        engine.StepTick();
        engine.Detach(spy);
        engine.StepTick();

        Assert.That(spy.Received.Select(s => s.Tick), Is.EqualTo(new[] { 1, 2 }));
        Assert.That(spy.Received[0].PreyCount, Is.EqualTo(10).Within(2));
    }

    [Test]
    public void Controller_Reset_RestoresInitialStateWithSameSeed()
    {
        var controller = new SimulationController(new Scenario { PreyCount = 30, PredatorCount = 2 });
        var initial = controller.World.Agents.Select(a => a.Position).ToArray();
        controller.Play();
        controller.Advance(50);

        controller.ResetSimulation();

        Assert.That(controller.IsRunning, Is.False);
        Assert.That(controller.World.Tick, Is.EqualTo(0));
        // Exact equality: the same operations in the same order on the same seed must give the same bits; a tolerance would hide a loss of determinism.
        Assert.That(controller.World.Agents.Select(a => a.Position), Is.EqualTo(initial));
    }

    [Test]
    public void Controller_Advance_DoesNothingWhilePaused()
    {
        var controller = new SimulationController(new Scenario { PreyCount = 5, PredatorCount = 0 });

        controller.Advance(10);

        Assert.That(controller.World.Tick, Is.EqualTo(0));
    }

    [Test]
    public void Controller_AdvanceInDifferentChunkSizes_ProducesIdenticalState()
    {
        Scenario scenario = new() { PreyCount = 30, PredatorCount = 2, Params = new SimParams { Seed = 7 } };
        var oneChunk = new SimulationController(scenario);
        var manyChunks = new SimulationController(scenario);
        oneChunk.Play();
        manyChunks.Play();

        oneChunk.Advance(100);
        foreach (int chunk in new[] { 1, 7, 3, 19, 2, 31, 11, 26 })
        {
            manyChunks.Advance(chunk);
        }

        // Exact equality: the same operations in the same order on the same seed must give the same bits; a tolerance would hide a loss of determinism.
        Assert.That(manyChunks.World.Tick, Is.EqualTo(oneChunk.World.Tick));
        Assert.That(manyChunks.World.Time, Is.EqualTo(oneChunk.World.Time));
        Assert.That(manyChunks.World.Grid.ToFlatArray(), Is.EqualTo(oneChunk.World.Grid.ToFlatArray()));
        Assert.That(manyChunks.World.Agents.Select(a => a.Position), Is.EqualTo(oneChunk.World.Agents.Select(a => a.Position)));
        Assert.That(manyChunks.World.Agents.Select(a => a.Velocity), Is.EqualTo(oneChunk.World.Agents.Select(a => a.Velocity)));
        Assert.That(manyChunks.World.Agents.Select(a => a.Energy), Is.EqualTo(oneChunk.World.Agents.Select(a => a.Energy)));
    }

    [Test]
    public void SimulationWorkBudget_StopsAfterTimeBudget()
    {
        long now = 0;
        var budget = new SimulationWorkBudget(TimeSpan.FromMilliseconds(10), () => now);
        int completed = budget.Run(10, () => now += Stopwatch.Frequency * 6 / 1000);

        Assert.That(completed, Is.EqualTo(2));
    }

    [Test]
    public void Controller_UpdateParams_RejectsStructuralChangeAndKeepsOldParams()
    {
        var controller = new SimulationController(new Scenario());
        SimParams original = controller.World.Params;

        Assert.Throws<InvalidParameterException>(() => controller.UpdateParams(original with { WorldWidth = 900 }));
        Assert.That(controller.World.Params, Is.EqualTo(original));
    }

    [Test]
    public void Controller_UpdateParams_AppliesDynamicChange()
    {
        var controller = new SimulationController(new Scenario());

        controller.UpdateParams(controller.World.Params with { WeightSeparation = 1234 });

        Assert.That(controller.World.Params.WeightSeparation, Is.EqualTo(1234).Within(TestWorlds.Tolerance));
        Assert.That(controller.Scenario.Params.WeightSeparation, Is.EqualTo(1234).Within(TestWorlds.Tolerance));

        // Values outside the model's domain are rejected at every entry point.
        Assert.Throws<InvalidParameterException>(() => controller.UpdateParams(controller.World.Params with { MoveEnergyCoefficient = -1 }));
        Assert.Throws<InvalidParameterException>(() => new SimParams { GrassEnergy = double.MaxValue }.Validate());
        Assert.Throws<InvalidParameterException>(() => new SimParams { PreyReproduceEnergy = 0 }.Validate());
        Assert.Throws<InvalidParameterException>(() => new SimParams { NeighborSearch = (NeighborSearchKind)7 }.Validate());
        Assert.Throws<InvalidParameterException>(() => new Scenario { LifePattern = (LifePattern)7 }.Validate());
        Assert.Throws<InvalidParameterException>(() => new Scenario { LifeDensity = double.NaN }.Validate());
        Assert.Throws<InvalidParameterException>(() => new Scenario { PreyCount = 3000, PredatorCount = 1 }.Validate());
        Assert.Throws<ArgumentOutOfRangeException>(() => controller.World.StepSimulation(double.NaN));
    }

    [Test]
    public void Controller_SelectAgentAt_ReturnsNearestAgentWithinPickRadius()
    {
        var controller = new SimulationController(new Scenario { PreyCount = 0, PredatorCount = 0 });
        controller.World.AddPrey(new Vector2D(300, 300), Vector2D.Zero);

        Assert.That(controller.SelectAgentAt(new Vector2D(305, 300))?.Kind, Is.EqualTo(AgentKind.Prey));
        Assert.That(controller.SelectAgentAt(new Vector2D(600, 600)), Is.Null);
    }

    [Test]
    public void Controller_ExportCsv_WritesHeaderAndSampledRows()
    {
        var controller = new SimulationController(new Scenario { PreyCount = 10, PredatorCount = 1 }, sampleEveryTicks: 2);
        controller.Play();
        controller.Advance(10);
        string path = Path.Combine(Path.GetTempPath(), $"boids-{Guid.NewGuid():N}.csv");

        try
        {
            controller.ExportCsv(path);

            string[] lines = File.ReadAllLines(path);
            Assert.That(lines[0], Does.StartWith("tick,time_s,prey,predator"));
            Assert.That(lines[0], Does.Contain("prey_polarization"));
            Assert.That(lines, Has.Length.EqualTo(1 + 5));
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static string FindPresetDirectory()
    {
        string? directory = TestContext.CurrentContext.TestDirectory;
        while (directory is not null)
        {
            string candidate = Path.Combine(directory, "presets");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = Path.GetDirectoryName(directory);
        }

        throw new DirectoryNotFoundException("Không tìm thấy thư mục presets.");
    }
}
