using BoidsLife.Core.Config;
using BoidsLife.Core.Model;

namespace BoidsLife.Core.Solver;

/// <summary>Thông tin chỉ-đọc của một tác tử được chọn, hiển thị ở Agent Inspector.</summary>
public sealed record AgentInfo(
    int Id,
    AgentKind Kind,
    Vector2D Position,
    double Speed,
    double Energy,
    double MaxSpeed,
    double VisionRadius,
    IReadOnlyList<double> Weights);

/// <summary>
/// Bộ điều khiển mô phỏng, không phụ thuộc giao diện. Mỗi Use Case điều khiển tương ứng một phương thức:
/// UC-01 LoadPreset, UC-02 UpdateParams, UC-03 Play/Pause/StepTick, UC-04 ResetSimulation,
/// UC-05 SelectAgentAt, UC-06 ExportCsv (xuất PNG do tầng View đảm nhiệm), UC-08 PlacePrey/PlacePredator/PlantGrass.
/// </summary>
public sealed class SimulationController
{
    private const double DefaultPickRadius = 18;
    private const double GoldenAngle = 2.399963;
    private static readonly TimeSpan FrameWorkBudget = TimeSpan.FromMilliseconds(10);

    private readonly List<ISimulationObserver> _observers = new();
    private readonly CsvTelemetryLogger _telemetry;
    private readonly SimulationWorkBudget _frameBudget = new(FrameWorkBudget);
    private Scenario _scenario;
    private SimulationEngine _engine;
    private int _placementIndex;

    public SimulationController(Scenario scenario, int sampleEveryTicks = 5)
    {
        _telemetry = new CsvTelemetryLogger(sampleEveryTicks);
        _scenario = scenario;
        _engine = CreateEngine(scenario);
    }

    public bool IsRunning { get; private set; }

    public Scenario Scenario => _scenario;

    public World World => _engine.World;

    /// <summary>Thời gian tính toán trung bình (ms) mỗi tick của thuật toán tìm lân cận hiện tại; null nếu chưa đo.</summary>
    public double? AverageStepMilliseconds => _engine.AverageStepMilliseconds;

    /// <summary>Đăng ký quan sát viên; giữ lại qua các lần Reset hoặc nạp Preset mới.</summary>
    public void Attach(ISimulationObserver observer)
    {
        if (!_observers.Contains(observer))
        {
            _observers.Add(observer);
        }

        _engine.Attach(observer);
        observer.OnSimulationTick(_engine.BuildSnapshot());
    }

    public void Detach(ISimulationObserver observer)
    {
        _observers.Remove(observer);
        _engine.Detach(observer);
    }

    /// <summary>UC-01: nạp Preset từ tệp JSON và đặt lại mô phỏng.</summary>
    public void LoadPreset(string path) => LoadScenario(ConfigLoader.LoadScenario(path));

    public void LoadScenario(Scenario scenario)
    {
        scenario.Validate();
        Pause();
        _scenario = scenario;
        Rebuild();
    }

    /// <summary>UC-02: đổi tham số động lực học và thuật toán tìm lân cận khi đang chạy (lỗi miền giá trị bị từ chối, trạng thái giữ nguyên).</summary>
    public void UpdateParams(SimParams updated)
    {
        NeighborSearchKind previousAlgorithm = _engine.World.Params.NeighborSearch;
        _engine.World.ApplyParams(updated);
        _scenario = _scenario with { Params = updated };
        if (updated.NeighborSearch != previousAlgorithm)
        {
            _engine.ResetTiming();
        }
    }

    /// <summary>UC-03: bắt đầu chạy liên tục.</summary>
    public void Play() => IsRunning = true;

    /// <summary>UC-03: tạm dừng.</summary>
    public void Pause() => IsRunning = false;

    /// <summary>UC-03: chạy đúng một bước (Step-by-step).</summary>
    public void StepTick() => _engine.StepTick();

    /// <summary>Chạy tối đa <paramref name="ticks"/> bước nếu đang ở trạng thái Play.</summary>
    public void Advance(int ticks)
    {
        for (int i = 0; i < ticks && IsRunning; i++)
        {
            _engine.StepTick();
        }
    }

    /// <summary>Chạy các tick được yêu cầu trong ngân sách của một frame UI, trả về số tick thực tế.</summary>
    public int AdvanceWithinBudget(int requestedTicks) =>
        IsRunning ? _frameBudget.Run(requestedTicks, _engine.StepTick) : 0;

    /// <summary>UC-04: dựng lại thế giới từ Preset hiện tại với cùng Seed.</summary>
    public void ResetSimulation()
    {
        Pause();
        Rebuild();
    }

    /// <summary>UC-05: chọn tác tử gần vị trí nhất trong bán kính chọn (px).</summary>
    public AgentInfo? SelectAgentAt(Vector2D position, double pickRadius = DefaultPickRadius)
    {
        AutonomousAgent? nearest = null;
        double bestDistance = pickRadius;
        foreach (AutonomousAgent agent in World.Agents)
        {
            double distance = World.Space.Distance(position, agent.Position);
            if (distance <= bestDistance)
            {
                bestDistance = distance;
                nearest = agent;
            }
        }

        return nearest is null ? null : Describe(nearest);
    }

    /// <summary>Thông tin hiện tại của tác tử theo Id (null nếu đã chết hoặc bị xóa); dùng để Inspector bám theo tác tử.</summary>
    public AgentInfo? InspectAgent(int id)
    {
        AutonomousAgent? agent = World.Agents.FirstOrDefault(a => a.Id == id);
        return agent is null ? null : Describe(agent);
    }

    /// <summary>UC-06: xuất số liệu quần thể ra CSV.</summary>
    public void ExportCsv(string path) => _telemetry.WriteTo(path);

    /// <summary>UC-08: thả thêm một con mồi tại vị trí chỉ định và cập nhật ngay chỉ mục lân cận.</summary>
    public AutonomousAgent PlacePrey(Vector2D position)
    {
        EnsureCapacity();
        // Dùng góc vàng theo bộ đếm thay vì World.Random để không làm lệch chuỗi ngẫu nhiên đang chạy.
        AutonomousAgent agent = World.AddPrey(position, NextPlacementVelocity(World.Params.PreyMaxSpeed));
        World.RefreshIndex();
        return agent;
    }

    /// <summary>UC-08: thả thêm một kẻ săn mồi tại vị trí chỉ định và cập nhật ngay chỉ mục lân cận.</summary>
    public AutonomousAgent PlacePredator(Vector2D position)
    {
        EnsureCapacity();
        // Dùng góc vàng theo bộ đếm thay vì World.Random để không làm lệch chuỗi ngẫu nhiên đang chạy.
        AutonomousAgent agent = World.AddPredator(position, NextPlacementVelocity(World.Params.PredatorMaxSpeed));
        World.RefreshIndex();
        return agent;
    }

    /// <summary>UC-08: trồng cụm cỏ 2x2 (block) tại ô lưới chứa vị trí chỉ định.</summary>
    public void PlantGrass(Vector2D position)
    {
        (int column, int row) = World.Grid.CellIndexAt(position);
        WorldFactory.PlaceBlock(World.Grid, column, row);
    }

    /// <summary>
    /// UC-08: tạo ảnh chụp trạng thái hiện tại để View vẽ lại sau khi thả cá hoặc trồng cỏ mà không thông báo observer
    /// (tránh biểu đồ xóa lịch sử và CSV ghi trùng dòng cho cùng một tick).
    /// </summary>
    public SimSnapshot BuildSnapshot() => _engine.BuildSnapshot();

    private void EnsureCapacity()
    {
        if (World.Agents.Count >= World.Params.MaxAgents)
        {
            throw new InvalidParameterException(nameof(SimParams.MaxAgents), $"bể đã đủ {World.Params.MaxAgents} cá thể, không thả thêm được.");
        }
    }

    private Vector2D NextPlacementVelocity(double maxSpeed)
    {
        double angle = _placementIndex++ * GoldenAngle;
        return new Vector2D(Math.Cos(angle), Math.Sin(angle)) * (maxSpeed * 0.5);
    }

    private static AgentInfo Describe(AutonomousAgent agent) => new(
        agent.Id, agent.Kind, agent.Position, agent.Velocity.Length, agent.Energy,
        agent.Genes.MaxSpeed, agent.Genes.VisionRadius, agent.Genes.Weights);

    private SimulationEngine CreateEngine(Scenario scenario)
    {
        var engine = new SimulationEngine(WorldFactory.Build(scenario));
        engine.Attach(_telemetry);
        foreach (ISimulationObserver observer in _observers)
        {
            engine.Attach(observer);
        }

        return engine;
    }

    private void Rebuild()
    {
        _placementIndex = 0;
        _telemetry.Clear();
        _engine = CreateEngine(_scenario);
        SimSnapshot initial = _engine.BuildSnapshot();
        foreach (ISimulationObserver observer in _observers)
        {
            observer.OnSimulationTick(initial);
        }
    }
}
