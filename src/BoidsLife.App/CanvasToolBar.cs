namespace BoidsLife.App;

/// <summary>Công cụ đang chọn trên thanh phía trên khung mô phỏng.</summary>
internal enum CanvasTool
{
    Select,
    PlacePrey,
    PlacePredator,
    PlantGrass,
}

/// <summary>Thanh chọn công cụ đặt phía trên khung mô phỏng 2D.</summary>
internal sealed class CanvasToolBar
{
    private const string FishTip = "Nhấp vào khung để thả. Cá tự thả không lặp lại được bằng seed.";

    private readonly (CanvasTool Tool, RadioButton Button)[] _buttons;

    public CanvasToolBar(Action<Control, string> setToolTip)
    {
        var row = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
        };

        _buttons =
        [
            (CanvasTool.Select, CreateButton("Chọn cá", CanvasTool.Select, "Nhấp vào một con cá để xem thông tin.", setToolTip)),
            (CanvasTool.PlacePrey, CreateButton("Thả con mồi", CanvasTool.PlacePrey, FishTip, setToolTip)),
            (CanvasTool.PlacePredator, CreateButton("Thả kẻ săn mồi", CanvasTool.PlacePredator, FishTip, setToolTip)),
            (CanvasTool.PlantGrass, CreateButton("Trồng cỏ", CanvasTool.PlantGrass, "Nhấp để trồng một khóm cỏ 2 × 2; một ô lẻ sẽ chết ngay ở thế hệ sau.", setToolTip)),
        ];

        foreach ((_, RadioButton button) in _buttons)
        {
            row.Controls.Add(button);
        }

        Root = row;
        Select(CanvasTool.Select);
    }

    public Control Root { get; }

    public CanvasTool Current { get; private set; }

    /// <summary>Đưa công cụ về chế độ Chọn cá.</summary>
    public void Reset() => Select(CanvasTool.Select);

    private void Select(CanvasTool tool)
    {
        Current = tool;
        foreach ((CanvasTool buttonTool, RadioButton button) in _buttons)
        {
            bool active = buttonTool == tool;
            button.Checked = active;
            button.BackColor = active ? Theme.HeadingBlue : Theme.OffWhite;
        }
    }

    private RadioButton CreateButton(string text, CanvasTool tool, string tooltip, Action<Control, string> setToolTip)
    {
        var button = new RadioButton
        {
            Text = text,
            Appearance = Appearance.Button,
            FlatStyle = FlatStyle.Flat,
            Font = Theme.Bold,
            ForeColor = Color.Black,
            UseVisualStyleBackColor = false,
            // Tắt AutoCheck vì WinForms tự bật lại TabStop khi chọn RadioButton.
            AutoCheck = false,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleCenter,
            Cursor = Cursors.Hand,
            TabStop = false,
            Padding = Padding.Empty,
            Margin = new Padding(0, 0, 4, 0),
        };
        button.FlatAppearance.BorderColor = Color.Black;
        button.FlatAppearance.BorderSize = 2;
        button.FlatAppearance.CheckedBackColor = Theme.HeadingBlue;
        button.Click += (_, _) => Select(tool);
        setToolTip(button, tooltip);
        return button;
    }
}
