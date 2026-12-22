using System.Diagnostics;
using System.Globalization;
using BoidsLife.Core.Config;
using BoidsLife.Core.Model;
using BoidsLife.Core.Solver;

namespace BoidsLife.App;
/// <summary>Cửa sổ Workbench: 3 vùng (điều khiển | viewport 2D | phân tích). Chỉ gọi <see cref="SimulationController"/>, không chứa luật mô phỏng.</summary>
internal sealed class WorkbenchForm : Form
{
    private readonly AppConfig _config;
    private readonly string _baseDirectory;
    private readonly SimulationController _controller;
    private readonly CanvasRenderer _canvas = new();
    private readonly PopulationChartObserver _chart;
    private readonly CatchTracker _catches = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 16 };
    private readonly List<(string Path, string Name)> _presets = new();
    private readonly Label _statusLeft = new()
    {
        Dock = DockStyle.Fill,
        Font = Theme.Mono,
        ForeColor = Color.Black,
        BackColor = Theme.Yellow,
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(8, 0, 0, 0),
        Margin = Padding.Empty,
    };
    private readonly Label _statusRight = new()
    {
        Dock = DockStyle.Fill,
        AutoSize = true,
        Font = Theme.Mono,
        ForeColor = Theme.StatusMuted,
        BackColor = Theme.Yellow,
        TextAlign = ContentAlignment.MiddleRight,
        Padding = new Padding(8, 0, 8, 0),
        Margin = Padding.Empty,
    };
    private readonly Stopwatch _frameClock = Stopwatch.StartNew();
    private readonly WorkbenchControlPanel _controlPanel;
    private readonly CanvasToolBar _toolBar;
    private readonly WorkbenchInspector _inspector;
    private readonly WorkbenchExportActions _exports;
    private readonly Dictionary<NeighborSearchKind, double> _algorithmTimes = new();
    private SimParams _presetParams; // Slider 50 = giá trị gốc của preset, không phải giá trị đang chỉnh.
    private int _ticksInSecond;
    private int _requestedTicksInSecond;
    private int _ticksPerSecond;
    private bool _simulationSlow;
    public WorkbenchForm(AppConfig config, string baseDirectory, string? initialPresetFile)
    {
        _config = config;
        _baseDirectory = baseDirectory;
        LoadPresetList();
        string initial = initialPresetFile ?? _config.DefaultPreset;
        string candidate = Path.Combine(PresetDirectory, initial);
        string initialPath = File.Exists(candidate) ? candidate : Path.GetFullPath(initial);
        _controller = new SimulationController(ConfigLoader.LoadScenario(initialPath), _config.SampleEveryTicks);
        _presetParams = _controller.Scenario.Params;
        _chart = new PopulationChartObserver(config.SampleEveryTicks);
        _inspector = new WorkbenchInspector();
        _canvas.Catches = _catches;
        _controller.Attach(_canvas);
        _controller.Attach(_chart);
        _controller.Attach(_inspector);
        _controller.Attach(_catches);
        Text = "Boids & Game of Life Workbench — MI4090";
        ClientSize = new Size(Px(1280), Px(634));
        MinimumSize = new Size(Px(1100), Px(672));
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Blue;
        KeyPreview = true;
        Font = Theme.Body;
        _controlPanel = new WorkbenchControlPanel(
            () => RunGuarded(_controller.Play),
            () => RunGuarded(_controller.Pause),
            StepOnce,
            ResetSimulation,
            ResetWeights,
            value => _canvas.ShowVisionRing = value,
            value => _canvas.ShowGrass = value);
        _toolBar = new CanvasToolBar(_controlPanel.SetToolTip);
        _exports = new WorkbenchExportActions(this, _controller, _canvas, ExportDirectory);
        BuildLayout();
        WireEvents();
        SelectPresetInList(initialPath);
        RefreshAll();
        _timer.Start();
    }
    private int Px(int logicalPixels) => AppUiScale.Pixels(logicalPixels);

    private string PresetDirectory => Path.Combine(_baseDirectory, _config.PresetDirectory);
    private string ExportDirectory => Path.IsPathRooted(_config.ExportDirectory)
        ? _config.ExportDirectory
        : Path.Combine(_baseDirectory, _config.ExportDirectory);
    /// <summary>Chạy trước <paramref name="ticks"/> bước (dùng khi chụp ảnh tự động) rồi chọn một tác tử để hiển thị Inspector.</summary>
    public void PreRun(int ticks, AgentKind? selectKind)
    {
        _controller.Play();
        _controller.Advance(ticks);
        _controller.Pause();
        if (selectKind.HasValue)
        {
            AutonomousAgent? agent = _controller.World.Agents.FirstOrDefault(a => a.Kind == selectKind.Value);
            if (agent is not null)
            {
                _inspector.Select(_controller.InspectAgent(agent.Id));
            }
        }

        RefreshAll();
    }
    /// <summary>UC-06 (PNG): lưu ảnh toàn bộ cửa sổ.</summary>
    public void SaveWindowPng(string path)
    {
        using var bitmap = new Bitmap(Width, Height);
        DrawToBitmap(bitmap, new Rectangle(Point.Empty, Size));
        WorkbenchExportActions.EnsureDirectory(path);
        bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png);
    }
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (ActiveControl is TextBox)
        {
            return base.ProcessCmdKey(ref msg, keyData);
        }

        switch (keyData)
        {
            case Keys.Space:
                TogglePlay();
                return true;
            case Keys.Right:
                if (ActiveControl is TrackBar)
                {
                    return base.ProcessCmdKey(ref msg, keyData);
                }

                StepOnce();
                return true;
            case Keys.R:
                ResetSimulation();
                return true;
            case Keys.Escape:
                _toolBar.Reset();
                ClearSelection();
                // Trả về xử lý mặc định để phím Esc đồng thời đóng danh sách thả xuống đang mở.
                return base.ProcessCmdKey(ref msg, keyData);
            default:
                return base.ProcessCmdKey(ref msg, keyData);
        }
    }
    private void BuildLayout()
    {
        Controls.Add(WorkbenchLayout.Build(_controlPanel, _toolBar, _canvas, _chart, _inspector, _exports, _statusLeft, _statusRight));
    }

    private void WireEvents()
    {
        _timer.Tick += (_, _) => OnTimerTick();
        _controlPanel.PresetSelected += OnPresetSelected;
        _controlPanel.SeedChosen += OnSeedChosen;
        _controlPanel.AlgorithmSelected += OnAlgorithmSelected;
        _controlPanel.SliderChanged += OnSliderChanged;
        _canvas.WorldClicked += OnWorldClicked;
        _canvas.OutsideClicked += OnOutsideClicked;
    }

    private void OnFrame()
    {
        // Giữ thời gian còn lại của luồng UI cho việc vẽ và xử lý sự kiện.
        bool wasRunning = _controller.IsRunning;
        int requestedTicks = _controlPanel.SpeedBar.Value;
        int completedTicks = 0;
        RunGuarded(() => completedTicks = _controller.AdvanceWithinBudget(requestedTicks));
        RefreshAll();
        _ticksInSecond += completedTicks;
        if (wasRunning)
        {
            // Không cộng khi đang tạm dừng để tránh báo "ĐANG CHẬM" giả ngay sau khi bấm START.
            _requestedTicksInSecond += requestedTicks;
        }

        if (_frameClock.ElapsedMilliseconds >= 1000)
        {
            _ticksPerSecond = _ticksInSecond;
            _simulationSlow = _ticksInSecond < _requestedTicksInSecond;
            _ticksInSecond = 0;
            _requestedTicksInSecond = 0;
            _frameClock.Restart();
        }
    }

    private void RefreshAll()
    {
        World world = _controller.World;
        if (_controller.AverageStepMilliseconds is double stepMs)
        {
            _algorithmTimes[world.Params.NeighborSearch] = stepMs;
        }

        _controlPanel.SetRunning(_controller.IsRunning);
        _controlPanel.SetAlgorithmTimes(
            _algorithmTimes.TryGetValue(NeighborSearchKind.BruteForce, out double bruteMs) ? bruteMs : null,
            _algorithmTimes.TryGetValue(NeighborSearchKind.SpatialHash, out double hashMs) ? hashMs : null);
        string state = !_controller.IsRunning
            ? world.Tick == 0 ? "TẠM DỪNG | Bấm START để chạy" : "TẠM DỪNG"
            : _simulationSlow ? "ĐANG CHẬM" : "ĐANG CHẠY";
        _statusLeft.Text = string.Create(CultureInfo.InvariantCulture,
            $"{state} | t = {world.Time:0.0} s | Con mồi {world.Count(AgentKind.Prey)} | Kẻ săn mồi {world.Count(AgentKind.Predator)} | Đã bắt {_catches.Count} | Cỏ {world.Grid.AliveCount} ô");
        _statusRight.Text = string.Create(CultureInfo.InvariantCulture,
            $"Tick {world.Tick:N0} | {_ticksPerSecond} tick/s");
        RefreshInspector();
        _canvas.Invalidate();
        _chart.Invalidate();
    }

    private void RefreshInspector()
    {
        AgentInfo? info = _inspector.SelectedId.HasValue ? _controller.InspectAgent(_inspector.SelectedId.Value) : null;
        _inspector.Refresh(info, _canvas, _controller.World.Params);
    }
    private void OnWorldClicked(Vector2D position, double pickRadius)
    {
        CanvasTool tool = _toolBar.Current;
        if (tool == CanvasTool.Select)
        {
            SelectAtPosition(position, pickRadius);
            return;
        }

        RunGuarded(() =>
        {
            switch (tool)
            {
                case CanvasTool.PlacePrey:
                    _controller.PlacePrey(position);
                    break;
                case CanvasTool.PlacePredator:
                    _controller.PlacePredator(position);
                    break;
                case CanvasTool.PlantGrass:
                    _controller.PlantGrass(position);
                    break;
                default:
                    break;
            }
        });
        _canvas.OnSimulationTick(_controller.BuildSnapshot());
        RefreshAll();
    }
    private void OnOutsideClicked()
    {
        if (_toolBar.Current == CanvasTool.Select)
        {
            ClearSelection();
        }
    }
    private void SelectAtPosition(Vector2D position, double pickRadius)
    {
        AgentInfo? info = _controller.SelectAgentAt(position, pickRadius);
        _inspector.Select(info);
        RefreshAll();
    }
    private void ClearSelection()
    {
        _inspector.Select(null);
        RefreshAll();
    }
    private void OnPresetSelected()
    {
        if (_controlPanel.PresetBox.SelectedIndex < 0)
        {
            return;
        }

        RunGuarded(() =>
        {
            // Bỏ chọn trước khi dựng lại thế giới để ảnh chụp ban đầu không báo chết nhầm.
            _inspector.Select(null);
            _controller.LoadPreset(_presets[_controlPanel.PresetBox.SelectedIndex].Path);
            _presetParams = _controller.Scenario.Params;
            _algorithmTimes.Clear();
            _controlPanel.SetAlgorithm(_controller.Scenario.Params);
            _controlPanel.ResetSliders(_controller.Scenario.Params);
            _controlPanel.SetSeed(_controller.Scenario.Params.Seed);
            _controlPanel.SetDescription(_controller.Scenario.Description);
            _toolBar.Reset();
        });
        RefreshAll();
    }
    private void OnSeedChosen(int seed)
    {
        bool fromTextBox = ActiveControl is TextBox;
        bool loaded = false;
        RunGuarded(() =>
        {
            // Bỏ chọn trước khi dựng lại thế giới để ảnh chụp ban đầu không báo chết nhầm.
            _inspector.Select(null);
            _controller.LoadScenario(_controller.Scenario with { Params = _controller.Scenario.Params with { Seed = seed } });
            _algorithmTimes.Clear();
            loaded = true;
        });
        _controlPanel.SetSeed(_controller.Scenario.Params.Seed);
        RefreshAll();
        if (loaded && fromTextBox)
        {
            _canvas.Focus();
        }
    }
    private void OnAlgorithmSelected(NeighborSearchKind kind)
    {
        RunGuarded(() => _controller.UpdateParams(_controller.World.Params with { NeighborSearch = kind }));
        RefreshAll();
    }
    private void StepOnce()
    {
        _controller.Pause();
        RunGuarded(_controller.StepTick);
        RefreshAll();
    }
    private void ResetSimulation()
    {
        RunGuarded(() =>
        {
            _inspector.Select(null);
            _controller.ResetSimulation();
            _algorithmTimes.Clear();
        });
        RefreshAll();
    }
    private void ResetWeights()
    {
        RunGuarded(() =>
        {
            _controller.UpdateParams(_controller.World.Params with
            {
                WeightSeparation = _presetParams.WeightSeparation,
                WeightAlignment = _presetParams.WeightAlignment,
                WeightCohesion = _presetParams.WeightCohesion,
                WeightSeek = _presetParams.WeightSeek,
                WeightFlee = _presetParams.WeightFlee,
            });
            _controlPanel.ResetSliders(_presetParams);
        });
        RefreshAll();
    }
    private void OnSliderChanged(WorkbenchControlPanel.SliderBinding binding)
    {
        double value = binding.Read(_presetParams) * binding.Bar.Value / 50;
        RunGuarded(() => _controller.UpdateParams(binding.Write(_controller.World.Params, value)));
        binding.UpdateLabel(value);
    }

    private void TogglePlay() => RunGuarded(() =>
    {
        if (_controller.IsRunning)
        {
            _controller.Pause();
        }
        else
        {
            _controller.Play();
        }
    });

    private void LoadPresetList()
    {
        foreach (string path in Directory.GetFiles(PresetDirectory, "*.json").Order())
        {
            _presets.Add((path, ConfigLoader.LoadScenario(path).Name));
        }

        if (_presets.Count == 0)
        {
            throw new CustomConfigException($"Không có Preset nào trong '{PresetDirectory}'.");
        }
    }

    private void SelectPresetInList(string path)
    {
        string fullPath = Path.GetFullPath(path);
        int index = _presets.FindIndex(p => string.Equals(Path.GetFullPath(p.Path), fullPath, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            _presets.Add((path, _controller.Scenario.Name));
            index = _presets.Count - 1;
        }

        _controlPanel.SetPresets(_presets.Select(p => p.Name));
        _controlPanel.PresetBox.SelectedIndex = index;
        _controlPanel.SetAlgorithm(_controller.Scenario.Params);
        _controlPanel.ResetSliders(_controller.Scenario.Params);
        _controlPanel.SetSeed(_controller.Scenario.Params.Seed);
        _controlPanel.SetDescription(_controller.Scenario.Description);
    }

    /// <summary>Chạy một thao tác điều khiển; lỗi nghiệp vụ được hiển thị rõ ràng và mô phỏng chuyển sang Pause.</summary>
    private void RunGuarded(Action action)
    {
        try
        {
            action();
        }
        catch (SimulationException ex)
        {
            _controller.Pause();
            MessageBox.Show(this, ex.Message, "Lỗi mô phỏng", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
        }

        base.Dispose(disposing);
    }

    // Chế độ đo tải giao diện (--stress-log); null khi chạy bình thường.
    private List<string>? _frameLog;
    private long _lastFrameStart;

    public IReadOnlyList<string> FrameLog => _frameLog ?? [];

    public void StartFrameLog(int ticksPerFrame)
    {
        _controlPanel.SpeedBar.Value = Math.Clamp(ticksPerFrame, _controlPanel.SpeedBar.Minimum, _controlPanel.SpeedBar.Maximum);
        _frameLog = ["frame,interval_ms,frame_work_ms,requested_ticks,completed_ticks,agents"];
        _controller.Play();
    }

    /// <summary>interval_ms đo giữa hai lần timer gọi, gồm cả thời gian vẽ; frame_work_ms chỉ gồm OnFrame.</summary>
    private void OnTimerTick()
    {
        if (_frameLog is null)
        {
            OnFrame();
            return;
        }

        long start = Stopwatch.GetTimestamp();
        int tickBefore = _controller.World.Tick;
        OnFrame();
        double work = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        double interval = _lastFrameStart == 0 ? 0 : Stopwatch.GetElapsedTime(_lastFrameStart, start).TotalMilliseconds;
        _lastFrameStart = start;
        _frameLog.Add(string.Create(CultureInfo.InvariantCulture,
            $"{_frameLog.Count},{interval:0.000},{work:0.000},{_controlPanel.SpeedBar.Value},{_controller.World.Tick - tickBefore},{_controller.World.Agents.Count}"));
    }
}
