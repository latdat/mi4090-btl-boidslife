using System.Globalization;
using BoidsLife.Core.Model;

namespace BoidsLife.App;

/// <summary>Vùng điều khiển bên trái và các binding của slider.</summary>
internal sealed class WorkbenchControlPanel
{
    private const int SliderNeutral = 50;
    private const int MaxTicksPerFrame = 10;
    private static readonly Font TimingFont = new("Segoe UI", 8.5f);

    private readonly List<SliderBinding> _sliders = new();
    private readonly Label _bruteForceTimeLabel;
    private readonly Label _spatialHashTimeLabel;
    private bool _suppressSliderEvents;

    public WorkbenchControlPanel(
        Action start,
        Action pause,
        Action step,
        Action reset,
        Action<bool> showVision,
        Action<bool> showGrass)
    {
        PresetBox = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.Body };
        AlgorithmBox = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.Body };
        AlgorithmBox.Items.AddRange(Enum.GetValues<NeighborSearchKind>().Cast<object>().ToArray());
        _bruteForceTimeLabel = CreateTimeLabel(ContentAlignment.MiddleLeft);
        _spatialHashTimeLabel = CreateTimeLabel(ContentAlignment.MiddleRight);
        SpeedBar = new TrackBar { Minimum = 1, Maximum = MaxTicksPerFrame, Value = 1, Dock = DockStyle.Fill, TickStyle = TickStyle.None, Margin = new Padding(3, 0, 3, 0) };
        SpeedLabel = new Label { Dock = DockStyle.Fill, Font = Theme.Bold, TextAlign = ContentAlignment.BottomLeft };
        Root = Build(start, pause, step, reset, showVision, showGrass);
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

    private Control Build(Action start, Action pause, Action step, Action reset, Action<bool> showVision, Action<bool> showGrass)
    {
        var panel = new BorderPanel { Dock = DockStyle.Fill, BackColor = Theme.Cream, Margin = new Padding(0, 0, 10, 10) };
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        AddFullRow(table, Theme.CreateHeading("BẢNG ĐIỀU KHIỂN", Theme.Yellow), 34);
        AddFullRow(table, new Label { Text = "Chọn Preset (1-click)", Font = Theme.Bold, Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft }, 22);
        AddFullRow(table, PresetBox, 30);
        AddFullRow(table, new Label { Text = "Thuật toán láng giềng (TB ms/tick)", Font = Theme.Bold, Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft }, 22);
        AddFullRow(table, AlgorithmBox, 30);
        AddTimeRow(table, _bruteForceTimeLabel, _spatialHashTimeLabel);

        AddSlider(table, "Tách đàn w_s", p => p.WeightSeparation, (p, v) => p with { WeightSeparation = v }, "0");
        AddSlider(table, "Đồng hướng w_a", p => p.WeightAlignment, (p, v) => p with { WeightAlignment = v }, "0.00");
        AddSlider(table, "Hướng tâm w_c", p => p.WeightCohesion, (p, v) => p with { WeightCohesion = v }, "0.00");
        AddSlider(table, "Tìm thức ăn w_t", p => p.WeightSeek, (p, v) => p with { WeightSeek = v }, "0");
        AddSlider(table, "Né kẻ săn mồi w_f", p => p.WeightFlee, (p, v) => p with { WeightFlee = v }, "0");
        AddFullRow(table, SpeedLabel, 20);
        AddFullRow(table, SpeedBar, 22);

        AddButtonRow(table, CreateButton("▶ START", Theme.Green, start), CreateButton("❚❚ PAUSE", Theme.Yellow, pause));
        AddButtonRow(table, CreateButton("▶| STEP", Theme.Blue, step), CreateButton("↺ RESET", Theme.Pink, reset));

        var vision = new CheckBox { Text = "Vòng tầm nhìn của cá thể đã chọn", Dock = DockStyle.Fill, Font = Theme.Body };
        vision.CheckedChanged += (_, _) => showVision(vision.Checked);
        var grass = new CheckBox { Text = "Hiện lưới cỏ (Game of Life)", Dock = DockStyle.Fill, Font = Theme.Body, Checked = true };
        grass.CheckedChanged += (_, _) => showGrass(grass.Checked);
        AddFullRow(table, vision, 28);
        AddFullRow(table, grass, 28);
        AddFullRow(table, new Label { Text = "Space: Start/Pause · →: Step · R: Reset", Dock = DockStyle.Fill, Font = Theme.Body }, 24);

        panel.Controls.Add(table);
        return panel;
    }

    private static Button CreateButton(string text, Color color, Action action)
    {
        Button button = Theme.CreateButton(text, color);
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

    private void AddSlider(TableLayoutPanel table, string title, Func<SimParams, double> read, Func<SimParams, double, SimParams> write, string format)
    {
        var label = new Label { Dock = DockStyle.Fill, Font = Theme.Bold, TextAlign = ContentAlignment.BottomLeft };
        var bar = new TrackBar { Minimum = 0, Maximum = 2 * SliderNeutral, Value = SliderNeutral, Dock = DockStyle.Fill, TickStyle = TickStyle.None, Margin = new Padding(3, 0, 3, 0) };
        var binding = new SliderBinding(title, label, bar, read, write, format);
        bar.ValueChanged += (_, _) =>
        {
            if (!_suppressSliderEvents)
            {
                SliderChanged?.Invoke(binding);
            }
        };
        _sliders.Add(binding);
        AddFullRow(table, label, 20);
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
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, AppUiScale.Pixels(height)));
        table.SetColumnSpan(control, Math.Max(1, table.ColumnCount));
        table.Controls.Add(control);
    }

    private static void AddTimeRow(TableLayoutPanel table, Label left, Label right)
    {
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, AppUiScale.Pixels(22)));
        table.Controls.Add(left);
        table.Controls.Add(right);
    }

    private static void AddButtonRow(TableLayoutPanel table, Button left, Button right)
    {
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, AppUiScale.Pixels(34)));
        table.Controls.Add(left);
        table.Controls.Add(right);
    }

    internal sealed record SliderBinding(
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
