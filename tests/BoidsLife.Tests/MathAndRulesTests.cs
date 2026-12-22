using BoidsLife.Core.Config;
using BoidsLife.Core.Model;

namespace BoidsLife.Tests;

[TestFixture]
public class MathAndRulesTests
{
    private const double Epsilon = 1e-7;

    [Test(Description = "TC-01 Cộng vector")]
    public void TC01_AddVectors_ReturnsComponentSum()
    {
        var result = new Vector2D(3, 4) + new Vector2D(1, 2);

        Assert.That(result.X, Is.EqualTo(4).Within(Epsilon));
        Assert.That(result.Y, Is.EqualTo(6).Within(Epsilon));
    }

    [Test(Description = "TC-02 Chuẩn hóa vector 0")]
    public void TC02_NormalizeZeroVector_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => Vector2D.Zero.Normalize());
    }

    [Test(Description = "TC-03 Khoảng cách Euclide")]
    public void TC03_Distance_ThreeFourFive()
    {
        double distance = new Vector2D(0, 0).Distance(new Vector2D(3, 4));

        Assert.That(distance, Is.EqualTo(5.0).Within(Epsilon));
    }

    [Test(Description = "TC-04 Ô sống chỉ có 1 lân cận sẽ chết")]
    public void TC04_LonelyCell_Dies()
    {
        var cell = new GridCell(true);

        Assert.That(cell.StepConway(aliveNeighbors: 1).IsAlive, Is.False);
    }

    [Test(Description = "TC-05 Ô chết có đúng 3 lân cận sẽ sinh mới")]
    public void TC05_DeadCellWithThreeNeighbors_IsBorn()
    {
        var cell = new GridCell(false);

        Assert.That(cell.StepConway(aliveNeighbors: 3).IsAlive, Is.True);
    }

    [Test(Description = "TC-06 Block là Still Life, giữ nguyên qua 50 thế hệ")]
    public void TC06_Block_RemainsUnchangedFor50Generations()
    {
        var grid = new LifeGrid(20, 20, new TorusSpace(200, 200));
        WorldFactory.PlaceBlock(grid, 5, 5);
        bool[] before = grid.ToFlatArray();

        for (int i = 0; i < 50; i++)
        {
            grid.Step();
        }

        Assert.That(grid.ToFlatArray(), Is.EqualTo(before));
    }

    [Test(Description = "TC-07 Blinker dao động chu kỳ 2")]
    public void TC07_Blinker_HasPeriodTwo()
    {
        var grid = new LifeGrid(20, 20, new TorusSpace(200, 200));
        WorldFactory.PlaceBlinker(grid, 5, 5);
        bool[] generation0 = grid.ToFlatArray();

        grid.Step();
        bool[] generation1 = grid.ToFlatArray();
        grid.Step();
        bool[] generation2 = grid.ToFlatArray();

        Assert.That(generation1, Is.Not.EqualTo(generation0));
        Assert.That(generation2, Is.EqualTo(generation0));
        Assert.That(grid.AliveCount, Is.EqualTo(3));
    }

    [Test(Description = "TC-08 Bọc biên xuyến: x = 1205 trên chiều rộng 1200 thành x = 5")]
    public void TC08_TorusWrap_PositionBeyondBoundaryReappears()
    {
        var space = new TorusSpace(1200, 800);

        Vector2D wrapped = space.Wrap(new Vector2D(1205, -10));

        Assert.That(wrapped.X, Is.EqualTo(5).Within(Epsilon));
        Assert.That(wrapped.Y, Is.EqualTo(790).Within(Epsilon));
    }

    [Test]
    public void MinImageDelta_AcrossBoundary_TakesShortestPath()
    {
        var space = new TorusSpace(1200, 800);

        Vector2D delta = space.MinImageDelta(new Vector2D(1190, 400), new Vector2D(10, 400));

        Assert.That(delta.X, Is.EqualTo(20).Within(Epsilon));
        Assert.That(delta.Y, Is.EqualTo(0).Within(Epsilon));
    }

    [Test]
    public void ClampLength_ShortensLongVectorKeepingDirection()
    {
        Vector2D clamped = new Vector2D(30, 40).ClampLength(10);

        Assert.That(clamped.Length, Is.EqualTo(10).Within(Epsilon));
        Assert.That(clamped.X / clamped.Y, Is.EqualTo(0.75).Within(Epsilon));
    }

    [Test]
    public void Polarization_ParallelPreyVelocities_IsOne()
    {
        World world = TestWorlds.Empty();
        world.AddPrey(new Vector2D(100, 100), new Vector2D(3, 4));
        world.AddPrey(new Vector2D(200, 100), new Vector2D(6, 8));

        Assert.That(FlockMetrics.Polarization(world.Agents), Is.EqualTo(1).Within(1e-12));
    }

    [Test]
    public void Polarization_EqualOppositeGroups_IsZero()
    {
        World world = TestWorlds.Empty();
        world.AddPrey(new Vector2D(100, 100), new Vector2D(1, 0));
        world.AddPrey(new Vector2D(200, 100), new Vector2D(-1, 0));
        world.AddPrey(new Vector2D(300, 100), new Vector2D(0, 2));
        world.AddPrey(new Vector2D(400, 100), new Vector2D(0, -3));

        Assert.That(FlockMetrics.Polarization(world.Agents), Is.EqualTo(0).Within(1e-12));
    }

    [Test]
    public void Polarization_IsInvariantUnderRotation()
    {
        Vector2D[] velocities =
        {
            new Vector2D(3, 4),
            new Vector2D(-2, 1),
            new Vector2D(0, -5),
        };
        double angle = 0.73;
        double cosine = Math.Cos(angle);
        double sine = Math.Sin(angle);
        World original = TestWorlds.Empty();
        World rotated = TestWorlds.Empty();

        for (int i = 0; i < velocities.Length; i++)
        {
            Vector2D velocity = velocities[i];
            original.AddPrey(new Vector2D(100 + i * 100, 100), velocity);
            rotated.AddPrey(new Vector2D(100 + i * 100, 100),
                new Vector2D(velocity.X * cosine - velocity.Y * sine, velocity.X * sine + velocity.Y * cosine));
        }

        double originalValue = FlockMetrics.Polarization(original.Agents);
        double rotatedValue = FlockMetrics.Polarization(rotated.Agents);

        Assert.That(rotatedValue, Is.EqualTo(originalValue).Within(1e-12));
    }

    [Test]
    public void Polarization_ZeroMovingPrey_IsZero()
    {
        World world = TestWorlds.Empty();
        world.AddPrey(new Vector2D(100, 100), Vector2D.Zero);
        world.AddPredator(new Vector2D(200, 100), new Vector2D(1, 0));

        Assert.That(FlockMetrics.Polarization(world.Agents), Is.EqualTo(0).Within(1e-12));
    }

    [Test]
    public void Polarization_IgnoresDeadMovingPrey()
    {
        World world = TestWorlds.Empty();
        world.AddPrey(new Vector2D(100, 100), new Vector2D(1, 0));
        AutonomousAgent deadPrey = world.AddPrey(new Vector2D(200, 100), new Vector2D(-1, 0));
        deadPrey.Kill();

        Assert.That(FlockMetrics.Polarization(world.Agents), Is.EqualTo(1).Within(1e-12));
    }
}
