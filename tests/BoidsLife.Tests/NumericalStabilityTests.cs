using BoidsLife.Core.Model;

namespace BoidsLife.Tests;

[TestFixture]
public class NumericalStabilityTests
{
    [Test]
    public void Vector2D_NaNInput_ThrowsInvalidParameterException()
    {
        var error = Assert.Throws<InvalidParameterException>(() => new Vector2D(double.NaN, 0));

        Assert.That(error!.Message, Does.Contain("hữu hạn"));
    }

    [Test]
    public void Vector2D_InfinityInput_ThrowsInvalidParameterException()
    {
        var error = Assert.Throws<InvalidParameterException>(() => new Vector2D(double.NegativeInfinity, 0));

        Assert.That(error!.Message, Does.Contain("hữu hạn"));
    }

    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(double.NegativeInfinity)]
    public void SimParams_NonFiniteDouble_IsRejected(double value)
    {
        var error = Assert.Throws<InvalidParameterException>(() =>
            new SimParams { WeightSeek = value }.Validate());

        Assert.That(error!.ParameterName, Is.EqualTo(nameof(SimParams.WeightSeek)));
    }

    [Test]
    public void Move_NonFiniteVelocity_ThrowsMessageWithAgentIdAndTick()
    {
        World world = TestWorlds.Empty();
        AutonomousAgent prey = world.AddPrey(new Vector2D(100, 100), Vector2D.Zero);
        prey.AddBehavior(new OverflowForce(), (_, _) => double.MaxValue);

        var error = Assert.Throws<SimulationException>(() => world.StepSimulation(world.Params.Dt));

        Assert.That(error!.Message, Does.Contain($"Id={prey.Id}"));
        Assert.That(error.Message, Does.Contain("tick 0"));
    }

    [Test]
    public void ExtremeValidParameters_RemainFiniteFor500Ticks()
    {
        const double extreme = 1e300;
        var parameters = new SimParams
        {
            Dt = 0.1,
            WeightSeparation = extreme,
            WeightAlignment = extreme,
            WeightCohesion = extreme,
            WeightSeek = extreme,
            WeightFlee = extreme,
            PredatorWeightSeek = extreme,
            MaxAcceleration = extreme,
            InitialPreyEnergy = extreme,
            InitialPredatorEnergy = extreme,
            PreyReproduceEnergy = double.MaxValue,
            PredatorReproduceEnergy = double.MaxValue,
            GrassSeedPerStep = 0,
        };
        World world = TestWorlds.Empty(parameters);
        world.AddPrey(new Vector2D(100, 100), Vector2D.Zero);
        world.AddPredator(new Vector2D(150, 100), Vector2D.Zero);

        for (int tick = 0; tick < 500; tick++)
        {
            world.StepSimulation(parameters.Dt);
            foreach (AutonomousAgent agent in world.Agents)
            {
                Assert.That(double.IsFinite(agent.Position.X), Is.True);
                Assert.That(double.IsFinite(agent.Position.Y), Is.True);
                Assert.That(double.IsFinite(agent.Velocity.X), Is.True);
                Assert.That(double.IsFinite(agent.Velocity.Y), Is.True);
                Assert.That(double.IsFinite(agent.Energy), Is.True);
            }
        }
    }

    private sealed class OverflowForce : ISteeringBehavior
    {
        public Vector2D CalculateForce(AutonomousAgent self, World world) => new(double.MaxValue, 0);
    }
}
