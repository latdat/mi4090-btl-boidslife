using System.Globalization;
using BoidsLife.Core.Model;

namespace BoidsLife.App;

/// <summary>Vùng điều khiển bên trái và các binding của slider.</summary>
internal sealed class WorkbenchControlPanel
{
    private const int SliderNeutral = 50;
    private const int MaxTicksPerFrame = 10;
    private static readonly Font TimingFont = new("Segoe UI", 8.5f);
    private static readonly Font ResetWeightsFont = new("Segoe UI Semibold", 8.5f);

    private readonly List<SliderBinding> _sliders = new();
    private readonly Label _bruteForceTimeLabel;
    private readonly Label _spatialHashTimeLabel;
    private readonly Button _startButton;
    private readonly Button _pauseButton;
    private readonly ToolTip _toolTip = new();
    private bool _suppressSliderEvents;
    private bool? _running;

    public WorkbenchControlPanel(
        Action start,
        Action pause,
        Action step,
        Action reset,
        Action resetWeights,
        Action<bool> showVision,
        Action<bool> showGrass)
    {
        PresetBox = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.Body };
        AlgorithmBox = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.Body };
        AlgorithmBox.Items.AddRange(Enum.GetValues<NeighborSearchKind>().Cast<object>().ToArray());
        _bruteForceTimeLabel = CreateTimeLabel(ContentAlignment.MiddleLeft);
        _spatialHashTimeLabel = CreateTimeLabel(ContentAlignment.MiddleRight);
        SpeedBar = new TrackBar { Minimum = 1, Maximum = MaxTicksPerFrame, Value = 1, Dock = DockStyle.Fill, TickStyle = TickStyle.None, Margin = new Padding(3, 0, 3, 0), AccessibleName = "Tốc độ" };
        SpeedLabel = new Label { Dock = DockStyle.Fill, Font = Theme.Bold, TextAlign = ContentAlignment.BottomLeft };
        _startButton = CreateButton("▶ START", Theme.Green, "Chạy (Space)", start);
        _pauseButton = CreateButton("❚❚ PAUSE", Theme.Yellow, "Tạm dừng (Space)", pause);
        Root = Build(step, reset, resetWeights, showVision, showGrass);
        Root.Disposed += (_, _) => _toolTip.Dispose();
        SetAlgorithmTimes(null, null);
        WireEvents();
    }

    public Control Root { get; }

    public ComboBox PresetBox { get; }

    public ComboBox AlgorithmBox { get; }

    public TrackBar SpeedBar { get; }

    public Label SpeedLabel { get; }

    public event Action? PresetSelected;

    public event Action<NeighborSearchKind>? AlgorithmSelected;

    public event Action<SliderBinding>? SliderChanged;

    public void SetPresets(IEnumerable<string> names) => PresetBox.Items.AddRange(names.Cast<object>().ToArray());

    public void SetAlgorithm(SimParams parameters) => AlgorithmBox.SelectedItem = parameters.NeighborSearch;

    public void SetAlgorithmTimes(double? bruteForceMs, double? spatialHashMs)
    {
        _bruteForceTimeLabel.Text = FormatTime(NeighborSearchKind.BruteForce, bruteForceMs);
        _spatialHashTimeLabel.Text = FormatTime(NeighborSearchKind.SpatialHash, spatialHashMs);
    }

    public void ResetSliders(SimParams parameters)
    {
        _suppressSliderEvents = true;
        foreach (SliderBinding slider in _sliders)
        {
            slider.Bar.Value = SliderNeutral;
            slider.UpdateLabel(slider.Read(parameters));
        }

        _suppressSliderEvents = false;
    }

    public void SetRunning(bool running)
    {
        if (_running == running)
        {
            return;
        }

        _running = running;
        // Bật nút mới trước khi tắt nút cũ để tiêu điểm phím ở lại nhóm nút thay vì nhảy sang thanh trượt.
        if (running)
        {
            _pauseButton.Enabled = true;
            _pauseButton.BackColor = Theme.Yellow;
            _startButton.Enabled = false;
            _startButton.BackColor = Theme.OffWhite;
        }
        else
        {
            _startButton.Enabled = true;
            _startButton.BackColor = Theme.Green;
            _pauseButton.Enabled = false;
            _pauseButton.BackColor = Theme.OffWhite;
        }
    }

    private Control Build(Action step, Action reset, Action resetWeights, Action<bool> showVision, Action<bool> showGrass)
    {
        var panel = new BorderPanel { Dock = DockStyle.Fill, BackColor = Theme.Cream, Margin = new Padding(0, 0, 10, 10) };
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        AddFullRow(table, Theme.CreateHeading("BẢNG ĐIỀU KHIỂN", Theme.Yellow), 34);
        AddFullRow(table, new Label { Text = "Chọn Preset (1-click)", Font = Theme.Bold, Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft }, 20);
        AddFullRow(table, PresetBox, 30);
        AddPairRow(table, _startButton, _pauseButton, 34);
        AddPairRow(
            table,
            CreateButton("▶| STEP", Theme.Blue, "Dừng lại rồi chạy đúng một tick (→)", step),
            CreateButton("↺ RESET", Theme.Pink, "Chạy lại từ tick 0, giữ seed và trọng số đang chỉnh (R).", reset),
            34);
        AddFullRow(table, SpeedLabel, 20);
        AddFullRow(table, SpeedBar, 22);

        Button resetWeightsButton = CreateButton(
            "Đặt lại trọng số",
            Theme.OffWhite,
            "Đưa năm trọng số về giá trị của kịch bản, giữ nguyên tick và thuật toán.",
            resetWeights);
        // Viền mảnh và chữ nhỏ hơn để không cắt dấu trong hàng 30 px.
        resetWeightsButton.Font = ResetWeightsFont;
        resetWeightsButton.FlatAppearance.BorderSize = 2;
        AddPairRow(
            table,
            new Label { Text = "Trọng số con mồi", Font = Theme.Bold, Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft },
            resetWeightsButton,
            30);

        AddSlider(table, "Tách đàn", "s", p => p.WeightSeparation, (p, v) => p with { WeightSeparation = v }, "0");
        AddSlider(table, "Đồng hướng", "a", p => p.WeightAlignment, (p, v) => p with { WeightAlignment = v }, "0.00");
        AddSlider(table, "Hướng tâm", "c", p => p.WeightCohesion, (p, v) => p with { WeightCohesion = v }, "0.00");
        AddSlider(table, "Tìm thức ăn", "t", p => p.WeightSeek, (p, v) => p with { WeightSeek = v }, "0");
        AddSlider(table, "Né kẻ săn mồi", "f", p => p.WeightFlee, (p, v) => p with { WeightFlee = v }, "0");

        var vision = new CheckBox { Text = "Vòng tầm nhìn", Dock = DockStyle.Fill, Font = Theme.Body, Checked = true, Margin = new Padding(3, 0, 3, 0) };
        vision.CheckedChanged += (_, _) => showVision(vision.Checked);
        var grass = new CheckBox { Text = "Hiện cỏ", Dock = DockStyle.Fill, Font = Theme.Body, Checked = true, Margin = new Padding(3, 0, 3, 0) };
        grass.CheckedChanged += (_, _) => showGrass(grass.Checked);
        AddPairRow(table, vision, grass, 26);

        AddFullRow(table, new Label { Text = "Thuật toán láng giềng (TB ms/tick)", Font = Theme.Bold, Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft }, 20);
        AddFullRow(table, AlgorithmBox, 30);
        AddPairRow(table, _bruteForceTimeLabel, _spatialHashTimeLabel, 18);
        // Hàng rỗng nhận toàn bộ phần cao dư khi phóng to để các hàng điều khiển dính sát phía trên.
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        table.RowCount = table.RowStyles.Count;

        panel.Controls.Add(table);
        return panel;
    }

    private Button CreateButton(string text, Color color, string tooltip, Action action)
    {
        Button button = Theme.CreateButton(text, color);
        _toolTip.SetToolTip(button, tooltip);
        button.Click += (_, _) => action();
        return button;
    }

    private static Label CreateTimeLabel(ContentAlignment textAlign) => new()
    {
        Dock = DockStyle.Fill,
        Font = TimingFont,
        TextAlign = textAlign,
        Margin = Padding.Empty,
    };

    private static string FormatTime(NeighborSearchKind kind, double? milliseconds) =>
        milliseconds is double value
            ? string.Create(CultureInfo.InvariantCulture, $"{kind}: {value:0.00} ms")
            : $"{kind}: – ms";

    private void AddSlider(TableLayoutPanel table, string name, string subscript, Func<SimParams, double> read, Func<SimParams, double, SimParams> write, string format)
    {
        var label = new SubscriptLabel(name, subscript) { Dock = DockStyle.Fill };
        var bar = new TrackBar { Minimum = 0, Maximum = 2 * SliderNeutral, Value = SliderNeutral, Dock = DockStyle.Fill, TickStyle = TickStyle.None, Margin = new Padding(3, 0, 3, 0), AccessibleName = $"{name} w_{subscript}" };
        var binding = new SliderBinding(label, bar, read, write, format);
        bar.ValueChanged += (_, _) =>
        {
            if (!_suppressSliderEvents)
            {
                SliderChanged?.Invoke(binding);
            }
        };
        _sliders.Add(binding);
        AddFullRow(table, label, 22);
        AddFullRow(table, bar, 22);
    }

    private void WireEvents()
    {
        PresetBox.SelectedIndexChanged += (_, _) => PresetSelected?.Invoke();
        AlgorithmBox.SelectionChangeCommitted += (_, _) =>
        {
            if (AlgorithmBox.SelectedItem is NeighborSearchKind kind)
            {
                AlgorithmSelected?.Invoke(kind);
            }
        };
        SpeedBar.ValueChanged += (_, _) => SpeedLabel.Text = $"Tốc độ: ×{SpeedBar.Value} (số tick mỗi khung hình)";
        SpeedLabel.Text = "Tốc độ: ×1 (số tick mỗi khung hình)";
    }

    private static void AddFullRow(TableLayoutPanel table, Control control, int height)
    {
        int row = table.RowStyles.Count;
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, AppUiScale.Pixels(height)));
        table.SetColumnSpan(control, Math.Max(1, table.ColumnCount));
        table.Controls.Add(control, 0, row);
    }

    private static void AddPairRow(TableLayoutPanel table, Control left, Control right, int height)
    {
        int row = table.RowStyles.Count;
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, AppUiScale.Pixels(height)));
        table.Controls.Add(left, 0, row);
        table.Controls.Add(right, 1, row);
    }

    internal sealed record SliderBinding(
        SubscriptLabel Label,
        TrackBar Bar,
        Func<SimParams, double> Read,
        Func<SimParams, double, SimParams> Write,
        string Format)
    {
        public void UpdateLabel(double value) =>
            Label.ValueText = value.ToString(Format, CultureInfo.InvariantCulture);
    }
}
