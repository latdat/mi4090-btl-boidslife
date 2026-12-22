using System.Drawing.Text;

namespace BoidsLife.App;

/// <summary>Nhãn của một thanh trọng số: "tên w_chỉ-số = giá trị" với w nghiêng, chỉ số dưới thật và vạch giá trị gốc.</summary>
internal sealed class SubscriptLabel : Control
{
    private const float SymbolScale = 1.1f;
    private const float SubscriptScale = 0.78f;
    private const float SubscriptDropRatio = 0.28f;

    private static readonly Font SymbolFont = new("Cambria", Theme.Bold.SizeInPoints * SymbolScale, FontStyle.Bold | FontStyle.Italic);
    private static readonly Font SubscriptFont = new("Cambria", Theme.Bold.SizeInPoints * SubscriptScale, FontStyle.Bold);

    private readonly string _name;
    private readonly string _subscript;
    private string _valueText = string.Empty;

    public SubscriptLabel(string name, string subscript)
    {
        _name = name;
        _subscript = subscript;
        DoubleBuffered = true;
        ResizeRedraw = true;
        SetStyle(ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        TabStop = false;
        AccessibleRole = AccessibleRole.StaticText;
        UpdateAccessibleName();
    }

    // Khớp lề mặc định của Label để giữ đủ chiều cao hàng 22 px trong TableLayoutPanel.
    protected override Padding DefaultMargin => new(3, 0, 3, 0);

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string ValueText
    {
        get => _valueText;
        set
        {
            if (_valueText == value)
            {
                return;
            }

            _valueText = value;
            UpdateAccessibleName();
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        // Đặt rõ ClearType: để SystemDefault thì GDI+ có thể vẽ chữ 1 bit, nét bị đè.
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        float baseEm = Theme.Bold.SizeInPoints * g.DpiY / 72f;
        float baseline = Height - LogicalToDeviceUnits(8);
        float x = LogicalToDeviceUnits(3);

        using StringFormat baseFormat = StringFormat.GenericTypographic;
        using var format = new StringFormat(baseFormat);
        format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;

        void DrawRun(string text, Font font, float offsetY)
        {
            // Hai phông có ascent khác nhau nên căn theo ascent thật để đặt chung baseline.
            float emPx = font.SizeInPoints * g.DpiY / 72f;
            float ascent = emPx * font.FontFamily.GetCellAscent(font.Style) / font.FontFamily.GetEmHeight(font.Style);
            g.DrawString(text, font, Brushes.Black, x, baseline - ascent + offsetY, format);
            x += g.MeasureString(text, font, 9999, format).Width;
        }

        DrawRun($"{_name} ", Theme.Bold, 0);
        DrawRun("w", SymbolFont, 0);
        x += 1;
        DrawRun(_subscript, SubscriptFont, baseEm * SubscriptDropRatio);
        x += LogicalToDeviceUnits(2);
        DrawRun($" = {_valueText}", Theme.Bold, 0);

        // Vạch ngay trên giữa thanh trượt: vị trí giá trị gốc của kịch bản.
        int markWidth = LogicalToDeviceUnits(2);
        int markHeight = LogicalToDeviceUnits(3);
        g.FillRectangle(Brushes.Black, (Width - markWidth) / 2, Height - markHeight, markWidth, markHeight);
    }

    private void UpdateAccessibleName() => AccessibleName = $"{_name} w_{_subscript} = {_valueText}";
}
