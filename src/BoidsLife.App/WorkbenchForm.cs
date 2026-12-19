using System.Diagnostics;
using System.Globalization;
using BoidsLife.Core.Config;
using BoidsLife.Core.Model;
using BoidsLife.Core.Solver;

namespace BoidsLife.App;

/// <summary>Cửa sổ Workbench: 3 vùng (điều khiển | viewport 2D | phân tích). Chỉ gọi <see cref="SimulationController"/>, không chứa luật mô phỏng.</summary>
internal sealed class WorkbenchForm : Form
{
    private const int SliderNeutral = 50;
    private const int MaxTicksPerFrame = 10;

    private readonly AppConfig _config;
    private readonly string _baseDirectory;
    private readonly SimulationController _controller;
    private readonly CanvasRenderer _canvas = new();
    private readonly PopulationChartObserver _chart = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 16 };
    private readonly ComboBox _presetBox = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.Body };
    private readonly List<(string Path, string Name)> _presets = new();
    private readonly List<SliderBinding> _sliders = new();
    private readonly TrackBar _speedBar = new() { Minimum = 1, Maximum = MaxTicksPerFrame, Value = 1, Dock = DockStyle.Fill, TickStyle = TickStyle.None };
    private readonly Label _speedLabel = new() { Dock = DockStyle.Fill, Font = Theme.Bold, TextAlign = ContentAlignment.BottomLeft };
    private readonly Label _status = new() { Dock = DockStyle.Fill, Font = Theme.Mono, BackColor = Theme.Yellow, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 0, 0) };
    private readonly Label _inspector = new() { Dock = DockStyle.Fill, Font = Theme.Mono, BackColor = Theme.Cream, Padding = new Padding(8) };
    private readonly Stopwatch _frameClock = Stopwatch.StartNew();
    private int _framesInSecond;
    private int _fps;
    private int? _selectedId;
    private bool _suppressSliderEvents;

    public WorkbenchForm(AppConfig config, string baseDirectory, string? initialPresetFile)
    {
        _config = config;
        _baseDirectory = baseDirectory;
        LoadPresetList();

        string initial = initialPresetFile ?? _config.DefaultPreset;
        string initialPath = Path.Combine(PresetDirectory, initial);
        _controller = new SimulationController(ConfigLoader.LoadScenario(initialPath), _config.SampleEveryTicks);
        _controller.Attach(_canvas);
        _controller.Attach(_chart);

        Text = "Boids & Game of Life Workbench — MI4090";
        ClientSize = new Size(Px(1280), Px(660));
        MinimumSize = new Size(Px(1100), Px(620));
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Blue;
        KeyPreview = true;
        Font = Theme.Body;

        BuildLayout();
        SelectPresetInList(initialPath);
        WireEvents();
        RefreshAll();
        _timer.Start();
    }

    private int Px(int logicalPixels) => LogicalToDeviceUnits(logicalPixels);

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
                SelectAgent(agent.Id);
            }
        }

        RefreshAll();
    }

    /// <summary>UC-06 (PNG): lưu ảnh toàn bộ cửa sổ.</summary>
    public void SaveWindowPng(string path)
    {
        using var bitmap = new Bitmap(Width, Height);
        DrawToBitmap(bitmap, new Rectangle(Point.Empty, Size));
        EnsureDirectory(path);
        bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Space:
                TogglePlay();
                return true;
            case Keys.Right:
                RunGuarded(_controller.StepTick);
                return true;
            case Keys.R:
                RunGuarded(_controller.ResetSimulation);
                return true;
            default:
                return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2, Padding = new Padding(10) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(290)));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(340)));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(34)));

        root.Controls.Add(BuildControlZone(), 0, 0);
        root.Controls.Add(BuildViewportZone(), 1, 0);
        root.Controls.Add(BuildAnalyticsZone(), 2, 0);
        root.SetColumnSpan(_status, 3);
        root.Controls.Add(_status, 0, 1);
        Controls.Add(root);
    }

    private Control BuildControlZone()
    {
        var panel = new BorderPanel { Dock = DockStyle.Fill, BackColor = Theme.Cream, Margin = new Padding(0, 0, 10, 10) };
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        AddFullRow(table, Theme.CreateHeading("BẢNG ĐIỀU KHIỂN", Theme.Yellow), 34);
        AddFullRow(table, new Label { Text = "Chọn Preset (1-click)", Font = Theme.Bold, Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft }, 22);
        AddFullRow(table, _presetBox, 30);

        AddSlider(table, "Tách đàn w_s", p => p.WeightSeparation, (p, v) => p with { WeightSeparation = v }, "0");
        AddSlider(table, "Đồng hướng w_a", p => p.WeightAlignment, (p, v) => p with { WeightAlignment = v }, "0.00");
        AddSlider(table, "Hướng tâm w_c", p => p.WeightCohesion, (p, v) => p with { WeightCohesion = v }, "0.00");
        AddSlider(table, "Tìm thức ăn w_t", p => p.WeightSeek, (p, v) => p with { WeightSeek = v }, "0");
        AddSlider(table, "Né kẻ săn mồi w_f", p => p.WeightFlee, (p, v) => p with { WeightFlee = v }, "0");

        AddFullRow(table, _speedLabel, 22);
        AddFullRow(table, _speedBar, 30);

        Button start = Theme.CreateButton("▶ START", Theme.Green);
        Button pause = Theme.CreateButton("❚❚ PAUSE", Theme.Yellow);
        Button step = Theme.CreateButton("▶| STEP", Theme.Blue);
        Button reset = Theme.CreateButton("↺ RESET", Theme.Pink);
        start.Click += (_, _) => RunGuarded(_controller.Play);
        pause.Click += (_, _) => RunGuarded(_controller.Pause);
        step.Click += (_, _) => RunGuarded(_controller.StepTick);
        reset.Click += (_, _) => RunGuarded(_controller.ResetSimulation);
        AddButtonRow(table, start, pause);
        AddButtonRow(table, step, reset);

        var vision = new CheckBox { Text = "Vòng tầm nhìn của cá thể đã chọn", Dock = DockStyle.Fill, Font = Theme.Body };
        vision.CheckedChanged += (_, _) => _canvas.ShowVisionRing = vision.Checked;
        var grass = new CheckBox { Text = "Hiện lưới cỏ (Game of Life)", Dock = DockStyle.Fill, Font = Theme.Body, Checked = true };
        grass.CheckedChanged += (_, _) => _canvas.ShowGrass = grass.Checked;
        AddFullRow(table, vision, 28);
        AddFullRow(table, grass, 28);
        AddFullRow(table, new Label
        {
            Text = "Space: Start/Pause · →: Step · R: Reset",
            Dock = DockStyle.Fill,
            Font = Theme.Body,
        }, 24);

        panel.Controls.Add(table);
        return panel;
    }

    private Control BuildViewportZone()
    {
        var panel = new BorderPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 10) };
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1 };
        AddFullRow(table, Theme.CreateHeading("CANVAS VIEWPORT 2D (MẶT XUYẾN)", Theme.Blue), 34);
        _canvas.Dock = DockStyle.Fill;
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        table.Controls.Add(_canvas);
        panel.Controls.Add(table);
        return panel;
    }

    private Control BuildAnalyticsZone()
    {
        var panel = new BorderPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 10) };
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        AddFullRow(table, Theme.CreateHeading("BIỂU ĐỒ QUẦN THỂ", Theme.Pink), 34);
        _chart.Dock = DockStyle.Fill;
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 48));
        table.SetColumnSpan(_chart, 2);
        table.Controls.Add(_chart);

        AddFullRow(table, Theme.CreateHeading("AGENT INSPECTOR", Theme.Green), 34);
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 52));
        table.SetColumnSpan(_inspector, 2);
        table.Controls.Add(_inspector);

        Button exportCsv = Theme.CreateButton("XUẤT CSV", Theme.Yellow);
        Button snapshot = Theme.CreateButton("CHỤP PNG", Theme.Green);
        exportCsv.Click += (_, _) => RunGuarded(ExportCsv);
        snapshot.Click += (_, _) => RunGuarded(SavePngSnapshot);
        AddButtonRow(table, exportCsv, snapshot);

        panel.Controls.Add(table);
        return panel;
    }

    private void AddFullRow(TableLayoutPanel table, Control control, int height)
    {
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(height)));
        table.SetColumnSpan(control, Math.Max(1, table.ColumnCount));
        table.Controls.Add(control);
    }

    private void AddButtonRow(TableLayoutPanel table, Button left, Button right)
    {
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(34)));
        table.Controls.Add(left);
        table.Controls.Add(right);
    }

    private void AddSlider(TableLayoutPanel table, string title, Func<SimParams, double> read, Func<SimParams, double, SimParams> write, string format)
    {
        var label = new Label { Dock = DockStyle.Fill, Font = Theme.Bold, TextAlign = ContentAlignment.BottomLeft };
        var bar = new TrackBar { Minimum = 0, Maximum = 2 * SliderNeutral, Value = SliderNeutral, Dock = DockStyle.Fill, TickStyle = TickStyle.None };
        var binding = new SliderBinding(title, label, bar, read, write, format);
        bar.ValueChanged += (_, _) => OnSliderChanged(binding);
        _sliders.Add(binding);
        AddFullRow(table, label, 22);
        AddFullRow(table, bar, 28);
    }

    private void WireEvents()
    {
        _timer.Tick += (_, _) => OnFrame();
        _speedBar.ValueChanged += (_, _) => UpdateSpeedLabel();
        _presetBox.SelectedIndexChanged += (_, _) => OnPresetSelected();
        _canvas.WorldClicked += position => SelectAtPosition(position);
        UpdateSpeedLabel();
    }

    private void OnFrame()
    {
        RunGuarded(() => _controller.Advance(_speedBar.Value));
        RefreshAll();
        _framesInSecond++;
        if (_frameClock.ElapsedMilliseconds >= 1000)
        {
            _fps = _framesInSecond;
            _framesInSecond = 0;
            _frameClock.Restart();
        }
    }

    private void RefreshAll()
    {
        World world = _controller.World;
        _status.Text = string.Create(CultureInfo.InvariantCulture,
            $" {(_controller.IsRunning ? "ĐANG CHẠY" : "TẠM DỪNG")} | Tick {world.Tick:N0} | t = {world.Time:0.0} s | Seed {world.Params.Seed} | " +
            $"Con mồi {world.Count(AgentKind.Prey)} | Kẻ săn mồi {world.Count(AgentKind.Predator)} | Cỏ {world.Grid.AliveCount} ô | {_fps} FPS");
        RefreshInspector();
        _canvas.Invalidate();
        _chart.Invalidate();
    }

    private void RefreshInspector()
    {
        AgentInfo? info = _selectedId.HasValue ? _controller.InspectAgent(_selectedId.Value) : null;
        if (info is null)
        {
            _selectedId = null;
            _canvas.SelectAgent(null, 0);
            _inspector.Text = "Nhấp vào một cá thể trong viewport\nđể xem năng lượng, tốc độ và bộ gen.";
            return;
        }

        IReadOnlyList<double> w = info.Weights;
        _canvas.SelectAgent(info.Id, info.VisionRadius);
        _inspector.Text = string.Create(CultureInfo.InvariantCulture,
            $"ID        : {(info.Kind == AgentKind.Prey ? "Boid" : "Predator")}_#{info.Id}\n" +
            $"Loài      : {(info.Kind == AgentKind.Prey ? "Con mồi" : "Kẻ săn mồi")}\n" +
            $"Vị trí    : ({info.Position.X:0}, {info.Position.Y:0}) px\n" +
            $"Năng lượng: {info.Energy:0.0} J\n" +
            $"Vận tốc   : {info.Speed:0} px/s\n" +
            $"Tối đa    : {info.MaxSpeed:0} px/s\n" +
            $"Tầm nhìn  : {info.VisionRadius:0} px\n" +
            $"Gen (tách/hướng/tâm/mồi):\n" +
            $"  {w[Genome.SeparationIndex]:0.00} / {w[Genome.AlignmentIndex]:0.00} / {w[Genome.CohesionIndex]:0.00} / {w[Genome.SeekIndex]:0.00}");
    }

    private void SelectAtPosition(Vector2D position)
    {
        AgentInfo? info = _controller.SelectAgentAt(position);
        SelectAgent(info?.Id);
        RefreshAll();
    }

    private void SelectAgent(int? id) => _selectedId = id;

    private void OnPresetSelected()
    {
        if (_presetBox.SelectedIndex < 0)
        {
            return;
        }

        RunGuarded(() =>
        {
            _controller.LoadPreset(_presets[_presetBox.SelectedIndex].Path);
            _selectedId = null;
            ResetSliders();
        });
        RefreshAll();
    }

    private void OnSliderChanged(SliderBinding binding)
    {
        if (_suppressSliderEvents)
        {
            return;
        }

        double value = binding.Read(_controller.Scenario.Params) * binding.Bar.Value / SliderNeutral;
        RunGuarded(() => _controller.UpdateParams(binding.Write(_controller.World.Params, value)));
        binding.UpdateLabel(value);
    }

    private void ResetSliders()
    {
        _suppressSliderEvents = true;
        foreach (SliderBinding slider in _sliders)
        {
            slider.Bar.Value = SliderNeutral;
            slider.UpdateLabel(slider.Read(_controller.Scenario.Params));
        }

        _suppressSliderEvents = false;
    }

    private void UpdateSpeedLabel() => _speedLabel.Text = $"Tốc độ: ×{_speedBar.Value} (số tick mỗi khung hình)";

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

    private void ExportCsv()
    {
        string path = Path.Combine(ExportDirectory, $"telemetry-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
        _controller.ExportCsv(path);
        MessageBox.Show(this, $"Đã xuất số liệu:\n{path}", "Xuất CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    /// <summary>UC-06 (PNG): lưu ảnh viewport.</summary>
    private void SavePngSnapshot()
    {
        string path = Path.Combine(ExportDirectory, $"viewport-{DateTime.Now:yyyyMMdd-HHmmss}.png");
        using var bitmap = new Bitmap(_canvas.Width, _canvas.Height);
        _canvas.DrawToBitmap(bitmap, new Rectangle(Point.Empty, _canvas.Size));
        EnsureDirectory(path);
        bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        MessageBox.Show(this, $"Đã lưu ảnh:\n{path}", "Chụp PNG", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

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
        _presetBox.Items.AddRange(_presets.Select(p => (object)p.Name).ToArray());
        int index = _presets.FindIndex(p => string.Equals(Path.GetFullPath(p.Path), Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase));
        _presetBox.SelectedIndex = Math.Max(0, index);
        ResetSliders();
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

    private static void EnsureDirectory(string filePath)
    {
        string? directory = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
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

    private sealed record SliderBinding(
        string Title,
        Label Label,
        TrackBar Bar,
        Func<SimParams, double> Read,
        Func<SimParams, double, SimParams> Write,
        string Format)
    {
        public void UpdateLabel(double value) =>
            Label.Text = string.Create(CultureInfo.InvariantCulture, $"{Title} = {value.ToString(Format, CultureInfo.InvariantCulture)}");
    }
}
