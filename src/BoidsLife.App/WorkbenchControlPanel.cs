using System.Globalization;
using BoidsLife.Core.Model;

namespace BoidsLife.App;

/// <summary>Vùng điều khiển bên trái và các binding của slider.</summary>
internal sealed class WorkbenchControlPanel
{
    private const int SliderNeutral = 50;
    private const int MaxTicksPerFrame = 10;
    private static readonly Font CompactFont = new("Segoe UI Semibold", 8.5f);

    private readonly List<SliderBinding> _sliders = new();
    private readonly Label _descriptionLabel = new()
    {
        Font = Theme.Small,
        ForeColor = Color.Black,
        Anchor = Theme.FillCell,
        AutoEllipsis = true,
        TextAlign = ContentAlignment.TopLeft,
        Margin = new Padding(3, 0, 3, 0),
    };
    private readonly Label _bruteForceTimeLabel;
    private readonly Label _spatialHashTimeLabel;
    private readonly Button _startButton;
    private readonly Button _pauseButton;
    private readonly ToolTip _toolTip = new();
    private readonly TextBox _seedBox;
    private int _currentSeed;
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
        _toolTip.SetToolTip(PresetBox, "Chọn kịch bản có sẵn; mô phỏng quay về tick 0.");
        _seedBox = new TextBox
        {
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
            Font = Theme.Body,
            Margin = new Padding(3, 0, 3, 0),
            AccessibleName = "Seed",
        };
        _toolTip.SetToolTip(_seedBox, "Nhập số nguyên không âm rồi nhấn Enter để chạy lại từ tick 0.");
        AlgorithmBox = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.Body };
        AlgorithmBox.Items.AddRange(Enum.GetValues<NeighborSearchKind>().Cast<object>().ToArray());
        _toolTip.SetToolTip(AlgorithmBox, "Hai cách tìm lân cận; đổi được khi đang chạy để so thời gian mỗi tick.");
        _bruteForceTimeLabel = CreateTimeLabel(ContentAlignment.MiddleLeft);
        _spatialHashTimeLabel = CreateTimeLabel(ContentAlignment.MiddleRight);
        SpeedBar = new TrackBar { Minimum = 1, Maximum = MaxTicksPerFrame, Value = 1, Dock = DockStyle.Fill, TickStyle = TickStyle.None, Margin = new Padding(3, 0, 3, 0), AccessibleName = "Tốc độ" };
        _toolTip.SetToolTip(SpeedBar, "Số tick tính trong mỗi khung hình, từ 1 đến 10.");
        SpeedLabel = new Label { Anchor = Theme.FillCell, Font = Theme.Bold, TextAlign = ContentAlignment.MiddleLeft };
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

    public event Action<int>? SeedChosen;

    public event Action<NeighborSearchKind>? AlgorithmSelected;

    public event Action<SliderBinding>? SliderChanged;

    /// <summary>Gắn chú giải cho điều khiển bên ngoài để dùng chung một <see cref="ToolTip"/>.</summary>
    public void SetToolTip(Control control, string caption) => _toolTip.SetToolTip(control, caption);

    public void SetPresets(IEnumerable<string> names) => PresetBox.Items.AddRange(names.Cast<object>().ToArray());

    public void SetDescription(string text) => _descriptionLabel.Text = text;

    public void SetSeed(int seed)
    {
        _currentSeed = seed;
        _seedBox.Text = seed.ToString(CultureInfo.InvariantCulture);
    }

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

        AddFullRow(table, Theme.CreateHeading("BẢNG ĐIỀU KHIỂN", Theme.HeadingBlue), 34);
        // Bảng con giữ cột nhãn hẹp hơn cột 50 % của bảng chính.
        var presetRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
        };
        presetRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, AppUiScale.Pixels(74)));
        presetRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        presetRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        presetRow.Controls.Add(new Label { Text = "Kịch bản", Font = Theme.Bold, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        presetRow.Controls.Add(PresetBox, 1, 0);
        AddFullRow(table, presetRow, 30);
        AddFullRow(table, _descriptionLabel, 32);
        var seedRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
        };
        seedRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, AppUiScale.Pixels(74)));
        seedRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, AppUiScale.Pixels(70)));
        seedRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        seedRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Button randomSeedButton = CreateButton(
            "Ngẫu nhiên",
            Theme.OffWhite,
            "Chọn seed ngẫu nhiên rồi chạy lại từ tick 0.",
            () => SeedChosen?.Invoke(Random.Shared.Next(10000)));
        MakeCompact(randomSeedButton);
        seedRow.Controls.Add(new Label { Text = "Seed", Font = Theme.Bold, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        seedRow.Controls.Add(_seedBox, 1, 0);
        seedRow.Controls.Add(randomSeedButton, 2, 0);
        AddFullRow(table, seedRow, 27);
        AddPairRow(table, _startButton, _pauseButton, 32);
        AddPairRow(
            table,
            CreateButton("▶| STEP", Theme.Blue, "Dừng lại rồi chạy đúng một tick (→)", step),
            CreateButton("↺ RESET", Theme.Pink, "Chạy lại từ tick 0, giữ seed và trọng số đang chỉnh (R).", reset),
            32);
        var speedRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
        };
        speedRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, AppUiScale.Pixels(100)));
        speedRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        speedRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        speedRow.Controls.Add(SpeedLabel, 0, 0);
        speedRow.Controls.Add(SpeedBar, 1, 0);
        AddFullRow(table, speedRow, 22);

        Button resetWeightsButton = CreateButton(
            "Đặt lại trọng số",
            Theme.OffWhite,
            "Đưa năm trọng số về giá trị của kịch bản, giữ nguyên tick và thuật toán.",
            resetWeights);
        MakeCompact(resetWeightsButton);
        var weightsLabel = new Label { Text = "Trọng số con mồi", Font = Theme.Bold, Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft };
        _toolTip.SetToolTip(weightsLabel, "Các trọng số có đơn vị khác nhau, nên không so độ lớn giữa chúng; mỗi thanh đi từ 0 đến 2 lần giá trị của kịch bản.");
        AddPairRow(
            table,
            weightsLabel,
            resetWeightsButton,
            28);

        AddSlider(table, "Tách đàn", "s", p => p.WeightSeparation, (p, v) => p with { WeightSeparation = v }, "0", "Đẩy con mồi ra xa các con cùng loài ở quá gần.");
        AddSlider(table, "Đồng hướng", "a", p => p.WeightAlignment, (p, v) => p with { WeightAlignment = v }, "0.00", "Kéo vận tốc của con mồi về vận tốc trung bình của các con lân cận.");
        AddSlider(table, "Hướng tâm", "c", p => p.WeightCohesion, (p, v) => p with { WeightCohesion = v }, "0.00", "Kéo con mồi về tâm của các con lân cận.");
        AddSlider(table, "Tìm thức ăn", "t", p => p.WeightSeek, (p, v) => p with { WeightSeek = v }, "0", "Kéo con mồi tới ô cỏ gần nhất trong tầm nhìn.");
        AddSlider(table, "Né kẻ săn mồi", "f", p => p.WeightFlee, (p, v) => p with { WeightFlee = v }, "0", "Đẩy con mồi ra xa kẻ săn mồi trong tầm nhìn.");

        var vision = new CheckBox { Text = "Vòng tầm nhìn", Dock = DockStyle.Fill, Font = Theme.Body, Checked = true, Margin = new Padding(3, 0, 3, 0) };
        _toolTip.SetToolTip(vision, "Vẽ tầm nhìn của cá thể đang chọn.");
        vision.CheckedChanged += (_, _) => showVision(vision.Checked);
        var grass = new CheckBox { Text = "Hiện cỏ", Dock = DockStyle.Fill, Font = Theme.Body, Checked = true, Margin = new Padding(3, 0, 3, 0) };
        _toolTip.SetToolTip(grass, "Cỏ mọc và tàn theo luật Game of Life của Conway, không phải sinh trưởng thật.");
        grass.CheckedChanged += (_, _) => showGrass(grass.Checked);
        AddPairRow(table, vision, grass, 22);

        AddFullRow(table, new Label { Text = "Cách tìm cá lân cận (ms mỗi bước)", Font = Theme.Bold, Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft }, 20);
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

    /// <summary>Nút phụ: viền mảnh, chữ nhỏ và không có lề dọc để không cắt chân chữ trong hàng thấp.</summary>
    private static void MakeCompact(Button button)
    {
        button.Font = CompactFont;
        button.FlatAppearance.BorderSize = 2;
        button.Margin = new Padding(3, 0, 3, 0);
    }

    private static Label CreateTimeLabel(ContentAlignment textAlign) => new()
    {
        Anchor = Theme.FillCell,
        Font = Theme.Small,
        TextAlign = textAlign,
        Margin = Padding.Empty,
    };

    private static string FormatTime(NeighborSearchKind kind, double? milliseconds) =>
        milliseconds is double value
            ? string.Create(CultureInfo.InvariantCulture, $"{kind}: {value:0.00} ms")
            : $"{kind}: – ms";

    private void AddSlider(TableLayoutPanel table, string name, string subscript, Func<SimParams, double> read, Func<SimParams, double, SimParams> write, string format, string tooltip)
    {
        var label = new SubscriptLabel(name, subscript) { Dock = DockStyle.Fill };
        var bar = new TrackBar { Minimum = 0, Maximum = 2 * SliderNeutral, Value = SliderNeutral, Dock = DockStyle.Fill, TickStyle = TickStyle.None, Margin = new Padding(3, 0, 3, 0), AccessibleName = $"{name} w_{subscript}" };
        _toolTip.SetToolTip(label, tooltip);
        _toolTip.SetToolTip(bar, tooltip);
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

    private void RestoreSeed() => _seedBox.Text = _currentSeed.ToString(CultureInfo.InvariantCulture);

    private void OnSeedKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter)
        {
            return;
        }

        // Chặn WM_CHAR để TextBox một dòng không phát tiếng bíp khi nhấn Enter.
        e.SuppressKeyPress = true;
        if (int.TryParse(_seedBox.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int seed) && seed >= 0)
        {
            SeedChosen?.Invoke(seed);
            return;
        }

        RestoreSeed();
        MessageBox.Show(Root.FindForm(), "Seed phải là số nguyên không âm.", "Seed không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void WireEvents()
    {
        PresetBox.SelectedIndexChanged += (_, _) => PresetSelected?.Invoke();
        _seedBox.KeyDown += (_, e) => OnSeedKeyDown(e);
        _seedBox.Leave += (_, _) => RestoreSeed();
        AlgorithmBox.SelectionChangeCommitted += (_, _) =>
        {
            if (AlgorithmBox.SelectedItem is NeighborSearchKind kind)
            {
                AlgorithmSelected?.Invoke(kind);
            }
        };
        SpeedBar.ValueChanged += (_, _) => SpeedLabel.Text = $"Tốc độ: ×{SpeedBar.Value}";
        SpeedLabel.Text = "Tốc độ: ×1";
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
