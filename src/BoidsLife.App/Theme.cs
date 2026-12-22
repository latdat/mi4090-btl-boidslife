namespace BoidsLife.App;

/// <summary>Bảng màu và phông dùng chung (phong cách khối đậm, viền đen dày, màu pastel).</summary>
internal static class Theme
{
    public static readonly Color Pink = ColorTranslator.FromHtml("#FE90E8");
    public static readonly Color Blue = ColorTranslator.FromHtml("#C0F7FE");
    public static readonly Color Green = ColorTranslator.FromHtml("#99E885");
    public static readonly Color Yellow = ColorTranslator.FromHtml("#F7CB46");
    public static readonly Color HeadingBlue = ColorTranslator.FromHtml("#7DB7FF");
    public static readonly Color Cream = ColorTranslator.FromHtml("#FFDC8B");
    public static readonly Color OffWhite = ColorTranslator.FromHtml("#FFFDF5");
    public static readonly Color PreyColor = ColorTranslator.FromHtml("#0B6FB8");
    public static readonly Color PreyFin = ColorTranslator.FromHtml("#074A7D");
    public static readonly Color PredatorColor = ColorTranslator.FromHtml("#D61F45");
    public static readonly Color PredatorFin = ColorTranslator.FromHtml("#8F1032");
    public static readonly Color Water = ColorTranslator.FromHtml("#EAF6FB");
    public static readonly Color Grass = ColorTranslator.FromHtml("#2F9460");
    public static readonly Color GrassCell = ColorTranslator.FromHtml("#8FD0A8");
    public static readonly Color GrassBlade = ColorTranslator.FromHtml("#0B7A55");
    public static readonly Color Polarization = ColorTranslator.FromHtml("#0B7A55");
    public static readonly Color VisionRing = ColorTranslator.FromHtml("#7E22CE");
    public static readonly Color StatusMuted = ColorTranslator.FromHtml("#5A4A12");

    public static readonly Font Small = new("Segoe UI", 8.5f);
    public static readonly Font Body = new("Segoe UI", 10f);
    public static readonly Font Bold = new("Segoe UI Semibold", 10f);
    public static readonly Font Heading = new("Segoe UI Black", 14f);
    public static readonly Font Mono = new("Consolas", 10f, FontStyle.Bold);

    /// <summary>
    /// Lấp đầy một ô TableLayoutPanel; dùng thay Dock.Fill cho nhãn đổi chữ liên tục. Với Dock.Fill, mỗi lần đổi chữ
    /// Label tự về cỡ mặc định 100 × 23 rồi mới được giãn lại, lúc tải nặng nhìn thấy chữ bị cắt.
    /// </summary>
    public const AnchorStyles FillCell = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right | AnchorStyles.Bottom;

    public static Button CreateButton(string text, Color background)
    {
        var button = new Button
        {
            Text = text,
            Dock = DockStyle.Fill,
            BackColor = background,
            ForeColor = Color.Black,
            Font = Bold,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(3, 1, 3, 1),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false,
        };
        button.FlatAppearance.BorderColor = Color.Black;
        button.FlatAppearance.BorderSize = 3;
        return button;
    }

    public static Label CreateHeading(string text, Color background) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        AutoSize = false,
        BackColor = background,
        Font = Heading,
        TextAlign = ContentAlignment.MiddleCenter,
        Margin = new Padding(0, 0, 0, 6),
    };
}

/// <summary>Khung có viền đen dày.</summary>
internal sealed class BorderPanel : Panel
{
    private const int BorderWidth = 3;

    public BorderPanel()
    {
        BackColor = Color.White;
        Padding = new Padding(BorderWidth + 8);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(Color.Black, BorderWidth * 2);
        e.Graphics.DrawRectangle(pen, ClientRectangle);
    }
}
