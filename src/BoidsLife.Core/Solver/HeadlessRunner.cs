using System.Diagnostics;
using BoidsLife.Core.Config;
using BoidsLife.Core.Model;

namespace BoidsLife.Core.Solver;

public sealed record BenchmarkResult(int InitialAgents, NeighborSearchKind Search, int Steps, double ElapsedMs, int FinalPrey, int FinalPredators)
{
    public double MillisecondsPerStep => ElapsedMs / Steps;
}

/// <summary>Chạy mô phỏng không giao diện (không Observer) để đo thời gian.</summary>
public static class HeadlessRunner
{
    public static BenchmarkResult Run(Scenario scenario, int steps)
    {
        if (steps <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(steps), "Số bước phải dương.");
        }

        var engine = new SimulationEngine(WorldFactory.Build(scenario));
        int initial = engine.World.Agents.Count;
        var timer = Stopwatch.StartNew();
        for (int i = 0; i < steps; i++)
        {
            engine.StepTick();
        }

        timer.Stop();
        return new BenchmarkResult(
            initial, scenario.Params.NeighborSearch, steps, timer.Elapsed.TotalMilliseconds,
            engine.World.Count(AgentKind.Prey), engine.World.Count(AgentKind.Predator));
    }
}
