using System.Diagnostics;
using BoidsLife.Core.Model;

namespace BoidsLife.Core.Solver;

/// <summary>Ảnh chụp bất biến của một tác tử, dành cho tầng hiển thị.</summary>
public sealed record AgentView(int Id, AgentKind Kind, Vector2D Position, Vector2D Velocity, double Energy);

/// <summary>Ảnh chụp trạng thái mô phỏng sau mỗi tick; tầng View chỉ đọc, không chạm vào domain.</summary>
public sealed class SimSnapshot
{
    public required int Tick { get; init; }
    public required double Time { get; init; }
    public required double WorldWidth { get; init; }
    public required double WorldHeight { get; init; }
    public required int GridColumns { get; init; }
    public required int GridRows { get; init; }
    public required bool[] LifeCells { get; init; }
    public required IReadOnlyList<AgentView> Agents { get; init; }
    public required int PreyCount { get; init; }
    public required int PredatorCount { get; init; }
    public required int AliveCells { get; init; }
    public required double AveragePreySpeed { get; init; }
    public required double AveragePredatorSpeed { get; init; }
    public required double PreyPolarization { get; init; }
}

/// <summary>Quan sát viên của engine (Observer Pattern): engine không biết gì về Form hay Chart.</summary>
public interface ISimulationObserver
{
    void OnSimulationTick(SimSnapshot snapshot);
}

/// <summary>Subject của Observer Pattern, điều phối vòng lặp tick của <see cref="World"/>.</summary>
public sealed class SimulationEngine
{
    private const int TimingWindowSize = 60;

    private readonly List<ISimulationObserver> _observers = new();
    private readonly Queue<double> _stepMilliseconds = new(TimingWindowSize);

    public SimulationEngine(World world)
    {
        World = world;
    }

    public World World { get; }

    /// <summary>Thời gian tính toán trung bình (ms) của <see cref="World.StepSimulation"/> trên tối đa 60 tick gần nhất; null nếu chưa đo.</summary>
    public double? AverageStepMilliseconds => _stepMilliseconds.Count == 0 ? null : _stepMilliseconds.Average();

    public void Attach(ISimulationObserver observer)
    {
        if (!_observers.Contains(observer))
        {
            _observers.Add(observer);
        }
    }

    public void Detach(ISimulationObserver observer) => _observers.Remove(observer);

    /// <summary>Tiến một tick; chỉ dựng snapshot khi có người quan sát (chế độ Headless không tốn thêm chi phí).</summary>
    public void StepTick()
    {
        long start = Stopwatch.GetTimestamp();
        World.StepSimulation(World.Params.Dt);
        RecordStepMilliseconds(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        if (_observers.Count > 0)
        {
            NotifyTick(BuildSnapshot());
        }
    }

    /// <summary>Xóa lịch sử đo thời gian bước mô phỏng.</summary>
    public void ResetTiming() => _stepMilliseconds.Clear();

    private void RecordStepMilliseconds(double elapsedMs)
    {
        if (_stepMilliseconds.Count == TimingWindowSize)
        {
            _stepMilliseconds.Dequeue();
        }

        _stepMilliseconds.Enqueue(elapsedMs);
    }

    public void NotifyTick(SimSnapshot snapshot)
    {
        foreach (ISimulationObserver observer in _observers.ToArray())
        {
            observer.OnSimulationTick(snapshot);
        }
    }

    public SimSnapshot BuildSnapshot()
    {
        var views = World.Agents
            .Select(a => new AgentView(a.Id, a.Kind, a.Position, a.Velocity, a.Energy))
            .ToArray();
        return new SimSnapshot
        {
            Tick = World.Tick,
            Time = World.Time,
            WorldWidth = World.Space.Width,
            WorldHeight = World.Space.Height,
            GridColumns = World.Grid.Columns,
            GridRows = World.Grid.Rows,
            LifeCells = World.Grid.ToFlatArray(),
            Agents = views,
            PreyCount = views.Count(v => v.Kind == AgentKind.Prey),
            PredatorCount = views.Count(v => v.Kind == AgentKind.Predator),
            AliveCells = World.Grid.AliveCount,
            AveragePreySpeed = AverageSpeed(views, AgentKind.Prey),
            AveragePredatorSpeed = AverageSpeed(views, AgentKind.Predator),
            PreyPolarization = FlockMetrics.Polarization(World.Agents),
        };
    }

    private static double AverageSpeed(IEnumerable<AgentView> views, AgentKind kind)
    {
        double[] speeds = views.Where(v => v.Kind == kind).Select(v => v.Velocity.Length).ToArray();
        return speeds.Length == 0 ? 0 : speeds.Average();
    }
}
