using BoidsLife.Core.Model;

namespace BoidsLife.Tests;

/// <summary>Energy, lifecycle and flocking rules checked against values computed by hand.</summary>
[TestFixture]
public sealed class CoreRuleTests
{
    [Test]
    public void Alignment_ReturnsMeanNeighborVelocityMinusOwnVelocity()
    {
        World world = TestWorlds.Empty();
        AutonomousAgent self = world.AddPrey(new Vector2D(100, 100), new Vector2D(3, 0));
        world.AddPrey(new Vector2D(110, 100), new Vector2D(10, 4));
        world.AddPrey(new Vector2D(100, 120), new Vector2D(20, 8));
        world.RefreshIndex();

        Vector2D force = new Alignment().CalculateForce(self, world);

        // ((10, 4) + (20, 8)) / 2 - (3, 0)
        Assert.That(force.X, Is.EqualTo(12).Within(TestWorlds.Tolerance));
        Assert.That(force.Y, Is.EqualTo(6).Within(TestWorlds.Tolerance));
    }

    [Test]
    public void Cohesion_PointsToMeanNeighborPositionAcrossTheBoundary()
    {
        World world = TestWorlds.Empty();
        AutonomousAgent self = world.AddPrey(new Vector2D(5, 100), Vector2D.Zero);
        world.AddPrey(new Vector2D(1195, 100), Vector2D.Zero);
        world.AddPrey(new Vector2D(5, 130), Vector2D.Zero);
        world.RefreshIndex();

        Vector2D force = new Cohesion().CalculateForce(self, world);

        // Width 1200, so the first neighbour is 10 px to the left: ((-10, 0) + (0, 30)) / 2
        Assert.That(force.X, Is.EqualTo(-5).Within(TestWorlds.Tolerance));
        Assert.That(force.Y, Is.EqualTo(15).Within(TestWorlds.Tolerance));
    }

    [Test]
    public void Prey_WithoutEnoughEnergy_StarvesAndIsRemoved()
    {
        // Resting cost of one tick is 1.0 * 0.016 = 0.016 J, more than the 0.01 J left.
        World world = TestWorlds.Empty(new SimParams { InitialPreyEnergy = 0.01 });
        AutonomousAgent prey = world.AddPrey(new Vector2D(100, 100), Vector2D.Zero);

        world.StepSimulation(0.016);

        Assert.That(prey.IsDead, Is.True);
        Assert.That(world.Count(AgentKind.Prey), Is.EqualTo(0));
    }

    [Test]
    public void Predator_CatchingPrey_GainsCatchEnergyMinusItsOwnCost()
    {
        // Zero seek weight keeps the predator at rest, so only the base cost applies.
        World world = TestWorlds.Empty(new SimParams { PredatorWeightSeek = 0 });
        AutonomousAgent predator = world.AddPredator(new Vector2D(100, 100), Vector2D.Zero);
        world.AddPrey(new Vector2D(103, 100), Vector2D.Zero);

        world.StepSimulation(0.016);

        // 100 - 2.5 * 0.016 + 40
        Assert.That(predator.Energy, Is.EqualTo(139.96).Within(TestWorlds.Tolerance));
    }

    [Test]
    public void Births_StopAtMaxAgents()
    {
        World world = TestWorlds.Empty(new SimParams { MaxAgents = 3, PreyReproduceEnergy = 10 });
        world.AddPrey(new Vector2D(100, 100), Vector2D.Zero);
        world.AddPrey(new Vector2D(500, 500), Vector2D.Zero);

        world.StepSimulation(0.016);

        // Both prey may reproduce, but only one place is left.
        Assert.That(world.Agents, Has.Count.EqualTo(3));
    }
}
