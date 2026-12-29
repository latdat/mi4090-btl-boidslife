using BoidsLife.Core.Model;

namespace BoidsLife.Core.Config;

public enum LifePattern
{
    Random,
    BlockAndBlinker,
    Empty,
}

/// <summary>Một kịch bản (Preset) nạp từ tệp JSON: tham số, quần thể ban đầu và mẫu Game of Life.</summary>
public sealed record Scenario
{
    public string Name { get; init; } = "Chưa đặt tên";
    public string Description { get; init; } = string.Empty;
    public SimParams Params { get; init; } = new();
    public int PreyCount { get; init; } = 80;
    public int PredatorCount { get; init; } = 4;
    public LifePattern LifePattern { get; init; } = LifePattern.Random;
    public double LifeDensity { get; init; } = 0.12;

    public void Validate()
    {
        Params.Validate();
        if (PreyCount < 0 || PredatorCount < 0)
        {
            throw new InvalidParameterException(nameof(PreyCount), "số lượng cá thể ban đầu không được âm.");
        }

        if ((long)PreyCount + PredatorCount > Params.MaxAgents)
        {
            throw new InvalidParameterException(nameof(PreyCount), "tổng số cá thể ban đầu vượt giới hạn MaxAgents.");
        }

        if (LifeDensity is not (>= 0 and <= 1))
        {
            throw new InvalidParameterException(nameof(LifeDensity), "mật độ cỏ phải thuộc [0, 1].");
        }

        if (!Enum.IsDefined(LifePattern))
        {
            throw new InvalidParameterException(nameof(LifePattern), "không phải mẫu cỏ đã biết.");
        }
    }
}

/// <summary>Dựng <see cref="World"/> từ <see cref="Scenario"/>.</summary>
public static class WorldFactory
{
    public static World Build(Scenario scenario)
    {
        scenario.Validate();
        var space = new TorusSpace(scenario.Params.WorldWidth, scenario.Params.WorldHeight);
        var search = NeighborSearchFactory.Create(space, scenario.Params.NeighborSearch);
        var world = new World(scenario.Params, new SeededRandom(scenario.Params.Seed), search);
        ApplyLifePattern(world, scenario);
        for (int i = 0; i < scenario.PreyCount; i++)
        {
            world.AddPrey(RandomPosition(world), RandomVelocity(world, scenario.Params.PreyMaxSpeed));
        }

        for (int i = 0; i < scenario.PredatorCount; i++)
        {
            world.AddPredator(RandomPosition(world), RandomVelocity(world, scenario.Params.PredatorMaxSpeed));
        }

        world.RefreshIndex();
        return world;
    }

    private static void ApplyLifePattern(World world, Scenario scenario)
    {
        switch (scenario.LifePattern)
        {
            case LifePattern.Random:
                world.Grid.Randomize(scenario.LifeDensity, world.Random);
                break;
            case LifePattern.BlockAndBlinker:
                PlaceBlock(world.Grid, world.Grid.Columns / 4, world.Grid.Rows / 4);
                PlaceBlinker(world.Grid, world.Grid.Columns / 2, world.Grid.Rows / 2);
                break;
        }
    }

    /// <summary>Block 2x2: mẫu Still Life, không đổi qua các thế hệ.</summary>
    public static void PlaceBlock(LifeGrid grid, int column, int row)
    {
        for (int dc = 0; dc < 2; dc++)
        {
            for (int dr = 0; dr < 2; dr++)
            {
                grid.SetAlive(column + dc, row + dr, true);
            }
        }
    }

    /// <summary>Blinker (3 ô ngang): dao động chu kỳ 2.</summary>
    public static void PlaceBlinker(LifeGrid grid, int column, int row)
    {
        for (int dc = 0; dc < 3; dc++)
        {
            grid.SetAlive(column + dc, row, true);
        }
    }

    private static Vector2D RandomPosition(World world) =>
        new(world.Random.NextDouble() * world.Space.Width, world.Random.NextDouble() * world.Space.Height);

    private static Vector2D RandomVelocity(World world, double maxSpeed)
    {
        double angle = world.Random.NextDouble() * 2 * Math.PI;
        return new Vector2D(Math.Cos(angle), Math.Sin(angle)) * (maxSpeed * 0.5);
    }
}
