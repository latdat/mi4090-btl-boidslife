using System.Globalization;
using System.Text;
using BoidsLife.Core.Config;
using BoidsLife.Core.Model;
using BoidsLife.Core.Solver;

// Cách dùng:
//   dotnet run --project src/BoidsLife.Bench -c Release -- run <preset.json> <ticks> [every]
//   dotnet run --project src/BoidsLife.Bench -c Release -- benchmark [steps] [outputCsv]
try
{
    return args.FirstOrDefault() switch
    {
        "run" when args.Length >= 3 => TracePopulation(args[1], int.Parse(args[2], CultureInfo.InvariantCulture), args.Length > 3 ? int.Parse(args[3], CultureInfo.InvariantCulture) : 500),
        "benchmark" => Benchmark(args.Length > 1 ? int.Parse(args[1], CultureInfo.InvariantCulture) : 200, args.Length > 2 ? args[2] : "benchmark.csv"),
        _ => Usage(),
    };
}
catch (SimulationException ex)
{
    Console.Error.WriteLine($"Lỗi mô phỏng: {ex.Message}");
    return 1;
}

static int Usage()
{
    Console.Error.WriteLine("Dùng: run <preset.json> <ticks> [every]  |  benchmark [steps] [outputCsv]");
    return 2;
}

static int TracePopulation(string presetPath, int ticks, int every)
{
    Scenario scenario = ConfigLoader.LoadScenario(presetPath);
    var controller = new SimulationController(scenario, every);
    controller.Play();
    Console.WriteLine("tick,prey,predator,grass");
    for (int t = 0; t <= ticks; t += every)
    {
        World world = controller.World;
        Console.WriteLine(string.Join(',', world.Tick, world.Count(AgentKind.Prey), world.Count(AgentKind.Predator), world.Grid.AliveCount));
        controller.Advance(every);
    }

    return 0;
}

static int Benchmark(int steps, string outputPath)
{
    var sizes = new[] { 100, 500, 1200 };
    var builder = new StringBuilder("agents,method,steps,total_ms,ms_per_step,final_prey,final_predators\n");
    Console.WriteLine($"{"N",6} {"Phương pháp",-12} {"ms/bước",10}");
    foreach (int n in sizes)
    {
        foreach (NeighborSearchKind kind in new[] { NeighborSearchKind.BruteForce, NeighborSearchKind.SpatialHash })
        {
            var scenario = new Scenario
            {
                PreyCount = n,
                PredatorCount = Math.Max(1, n / 40),
                Params = new SimParams { NeighborSearch = kind, MaxAgents = 5000 },
            };
            BenchmarkResult result = HeadlessRunner.Run(scenario, steps);
            Console.WriteLine($"{result.InitialAgents,6} {kind,-12} {result.MillisecondsPerStep,10:0.000}");
            builder.AppendLine(string.Join(',', result.InitialAgents, kind, steps,
                result.ElapsedMs.ToString("0.0", CultureInfo.InvariantCulture),
                result.MillisecondsPerStep.ToString("0.000", CultureInfo.InvariantCulture),
                result.FinalPrey, result.FinalPredators));
        }
    }

    File.WriteAllText(outputPath, builder.ToString(), new UTF8Encoding(false));
    Console.WriteLine($"Đã ghi {outputPath}");
    return 0;
}
