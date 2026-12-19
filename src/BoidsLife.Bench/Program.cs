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
    const int repetitions = 5;
    var sizes = new[] { 100, 250, 500, 1000, 2000 };
    var builder = new StringBuilder("agents,method,steps,reps,mean_ms_per_step,std_ms_per_step,min_ms_per_step,max_ms_per_step,final_prey,final_predators\n");
    Console.WriteLine($"{"N",6} {"Phương pháp",-12} {"mean ms/bước",14} {"std",10}");
    foreach (int n in sizes)
    {
        foreach (NeighborSearchKind kind in new[] { NeighborSearchKind.BruteForce, NeighborSearchKind.SpatialHash })
        {
            Scenario scenario = new()
            {
                PreyCount = n,
                PredatorCount = Math.Max(1, n / 40),
                Params = new SimParams { NeighborSearch = kind, MaxAgents = 5000 },
            };

            HeadlessRunner.Run(scenario, steps);
            var measurements = new List<BenchmarkResult>(repetitions);
            for (int repetition = 0; repetition < repetitions; repetition++)
            {
                measurements.Add(HeadlessRunner.Run(scenario, steps));
            }

            double[] perStep = measurements.Select(result => result.MillisecondsPerStep).ToArray();
            double mean = perStep.Average();
            double standardDeviation = Math.Sqrt(perStep.Select(value => Math.Pow(value - mean, 2)).Average());
            BenchmarkResult last = measurements[^1];
            Console.WriteLine($"{last.InitialAgents,6} {kind,-12} {mean,14:0.000} {standardDeviation,10:0.000}");
            builder.AppendLine(string.Join(',',
                last.InitialAgents,
                kind,
                steps,
                repetitions,
                mean.ToString("0.000", CultureInfo.InvariantCulture),
                standardDeviation.ToString("0.000", CultureInfo.InvariantCulture),
                perStep.Min().ToString("0.000", CultureInfo.InvariantCulture),
                perStep.Max().ToString("0.000", CultureInfo.InvariantCulture),
                last.FinalPrey,
                last.FinalPredators));
        }
    }

    File.WriteAllText(outputPath, builder.ToString(), new UTF8Encoding(false));
    Console.WriteLine($"Đã ghi {outputPath}");
    return 0;
}
