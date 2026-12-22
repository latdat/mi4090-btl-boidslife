using System.Globalization;
using BoidsLife.Core.Model;

namespace BoidsLife.Tests;

[TestFixture]
public class ConvergenceTests
{
    private const double ForceX = 4.0;
    private const double ForceY = -3.0;
    private const double InitialX = 100.0;
    private const double InitialY = 100.0;
    private const double FinalTime = 1.024;
    private const double Mass = 1.0;
    private const double ErrorRelativeTolerance = 1e-10;
    private const double VelocityTolerance = 1e-12;
    private const double OrderTolerance = 0.05;
    private const double PositionMargin = 1e-9;

    private static readonly double[] TimeSteps = { 0.016, 0.008, 0.004, 0.002 };

    [Test(Description = "Checklist 5.2: semi-implicit Euler converges at first order on a constant-force analytic case")]
    public void ConstantForce_ConvergesFirstOrderThroughWorldStepSimulation()
    {
        Vector2D force = new(ForceX, ForceY);
        Vector2D initialPosition = new(InitialX, InitialY);
        Vector2D initialVelocity = Vector2D.Zero;
        Vector2D acceleration = force / Mass;
        double exactFinalVelocityX = initialVelocity.X + acceleration.X * FinalTime;
        double exactFinalVelocityY = initialVelocity.Y + acceleration.Y * FinalTime;
        double previousError = double.PositiveInfinity;

        TestContext.Out.WriteLine("dt,error,expected_error,observed_order");

        for (int index = 0; index < TimeSteps.Length; index++)
        {
            double dt = TimeSteps[index];
            RunResult result = RunCase(dt, force, initialPosition, initialVelocity, acceleration);
            double? observedOrder = index == 0 ? null : Math.Log(previousError / result.Error, 2);

            Assert.That(result.Error, Is.EqualTo(result.ExpectedError)
                .Within(result.ExpectedError * ErrorRelativeTolerance));
            Assert.That(result.Error, Is.LessThan(previousError));
            Assert.That(result.FinalVelocity.X, Is.EqualTo(exactFinalVelocityX).Within(VelocityTolerance));
            Assert.That(result.FinalVelocity.Y, Is.EqualTo(exactFinalVelocityY).Within(VelocityTolerance));

            if (observedOrder.HasValue)
            {
                Assert.That(observedOrder.Value, Is.EqualTo(1.0).Within(OrderTolerance));
            }

            string orderText = observedOrder?.ToString("G17", CultureInfo.InvariantCulture) ?? "-";
            TestContext.Out.WriteLine(string.Join(",",
                dt.ToString("G17", CultureInfo.InvariantCulture),
                result.Error.ToString("G17", CultureInfo.InvariantCulture),
                result.ExpectedError.ToString("G17", CultureInfo.InvariantCulture),
                orderText));
            previousError = result.Error;
        }
    }

    private static RunResult RunCase(
        double dt,
        Vector2D force,
        Vector2D initialPosition,
        Vector2D initialVelocity,
        Vector2D acceleration)
    {
        SimParams parameters = new()
        {
            Dt = dt,
            WorldWidth = 1000,
            WorldHeight = 1000,
            MaxAcceleration = 100,
            PreyMaxSpeed = 300,
            InitialPreyEnergy = 100,
            PreyReproduceEnergy = 1e9,
            WeightSeparation = 0,
            WeightAlignment = 0,
            WeightCohesion = 0,
            WeightSeek = 0,
            WeightFlee = 0,
            PredatorWeightSeek = 0,
            GrassSeedPerStep = 0,
        };
        World world = TestWorlds.Empty(parameters);
        AutonomousAgent agent = world.AddPrey(initialPosition, initialVelocity);

        Assert.That(agent.Mass, Is.EqualTo(Mass).Within(TestWorlds.Tolerance));
        Assert.That(acceleration.Length, Is.LessThan(parameters.MaxAcceleration));
        agent.AddBehavior(new ConstantForceBehavior(force), (_, _) => 1.0);

        int steps = (int)Math.Round(FinalTime / dt);
        Assert.That(steps * dt, Is.EqualTo(FinalTime).Within(1e-15));

        for (int step = 0; step < steps; step++)
        {
            world.StepSimulation(dt);

            Assert.That(agent.IsDead, Is.False);
            Assert.That(agent.Energy, Is.GreaterThan(0));
            Assert.That(agent.Velocity.Length, Is.LessThan(parameters.PreyMaxSpeed));
            Assert.That(agent.Position.X, Is.GreaterThan(PositionMargin).And.LessThan(parameters.WorldWidth - PositionMargin));
            Assert.That(agent.Position.Y, Is.GreaterThan(PositionMargin).And.LessThan(parameters.WorldHeight - PositionMargin));
        }

        Vector2D exactPosition = initialPosition
            + initialVelocity * FinalTime
            + acceleration * (FinalTime * FinalTime / 2);
        double error = (agent.Position - exactPosition).Length;
        double expectedError = acceleration.Length * FinalTime * dt / 2;
        return new RunResult(dt, error, expectedError, agent.Position, agent.Velocity);
    }

    private sealed class ConstantForceBehavior : ISteeringBehavior
    {
        private readonly Vector2D _force;

        public ConstantForceBehavior(Vector2D force)
        {
            _force = force;
        }

        public Vector2D CalculateForce(AutonomousAgent self, World world) => _force;
    }

    private sealed record RunResult(
        double Dt,
        double Error,
        double ExpectedError,
        Vector2D FinalPosition,
        Vector2D FinalVelocity);
}
