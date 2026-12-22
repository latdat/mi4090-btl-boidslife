using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using BoidsLife.Core.Solver;

namespace BoidsLife.App;

/// <summary>
/// Đồ thị quần thể theo thời gian (Observer). Phần trên dùng trục trái cho con mồi và
/// trục phải cho kẻ săn mồi, phần dưới hiển thị phân cực φ với thang cố định 0–1.
/// </summary>
internal sealed class PopulationChartObserver : Control, ISimulationObserver
{
    private const int MaxPoints = 600;
    private const int PopulationDivisions = 4;
    private const int MaxTimeIntervals = 5;

    private const string TitleText = "Biến động quần thể";
    private const string PreyAxisName = "Con mồi (cá thể)";
    private const string PredatorAxisName = "Kẻ săn mồi (cá thể)";
    private const string PolarizationAxisName = "Phân cực φ (0: tản mát, 1: cùng hướng)";
    private const string TimeAxisCaption = "Thời gian mô phỏng (s)";
    private static readonly string[] PolarizationLabels = ["0.0", "0.5", "1.0"];

    private readonly List<(double Time, int Prey, int Predator, double Polarization)> _history = new();
    private readonly int _sampleEveryTicks;
    private int _lastTick = -1;

    private int Pad => LogicalToDeviceUnits(3);
    private int TickGap => LogicalToDeviceUnits(4);
    private int TickLabelGap => LogicalToDeviceUnits(5);
    private int SampleLen => LogicalToDeviceUnits(24);
    private int SampleGap => LogicalToDeviceUnits(4);
    private float SeriesWidth => LogicalToDeviceUnits(25) / 10f;

    /// <summary>Khởi tạo điều khiển đồ thị với bộ đệm đôi và chu kỳ lấy mẫu theo tick.</summary>
    public PopulationChartObserver(int sampleEveryTicks)
    {
        _sampleEveryTicks = sampleEveryTicks;
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Theme.OffWhite;
    }

    /// <summary>Ghi nhận mẫu mô phỏng theo chu kỳ và đặt lại lịch sử khi tick không tăng.</summary>
    public void OnSimulationTick(SimSnapshot snapshot)
    {
        if (snapshot.Tick <= _lastTick)
        {
            _history.Clear();
        }

        _lastTick = snapshot.Tick;
        if (snapshot.Tick % _sampleEveryTicks != 0)
        {
            return;
        }

        _history.Add((snapshot.Time, snapshot.PreyCount, snapshot.PredatorCount, snapshot.PreyPolarization));
        if (_history.Count > MaxPoints)
        {
            _history.RemoveAt(0);
        }
    }

    /// <summary>Vẽ hai khung đồ thị quần thể, phân cực và các trục đo.</summary>
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Theme.OffWhite);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        int pad = Pad;
        int titleToLegend = LogicalToDeviceUnits(2);
        int legendToPlot = LogicalToDeviceUnits(2);
        int sectionGap = LogicalToDeviceUnits(4);
        int captionGap = LogicalToDeviceUnits(2);
        g.DrawString(TitleText, Theme.Bold, Brushes.Black, pad, pad);

        int preyStep = (int)NiceStep(Math.Max(1, (_history.Count == 0 ? 10 : _history.Max(p => p.Prey) * 1.1) / PopulationDivisions));
        int predatorStep = (int)NiceStep(Math.Max(1, (_history.Count == 0 ? 5 : _history.Max(p => p.Predator) * 1.1) / PopulationDivisions));
        double startTime = _history.Count == 0 ? 0 : _history[0].Time;
        double endTime = Math.Max(startTime + 1, _history.Count == 0 ? 1 : _history[^1].Time);

        string[] preyLabels = Enumerable.Range(0, PopulationDivisions + 1)
            .Select(i => ((long)preyStep * i).ToString(CultureInfo.InvariantCulture))
            .ToArray();
        string[] predatorLabels = Enumerable.Range(0, PopulationDivisions + 1)
            .Select(i => ((long)predatorStep * i).ToString(CultureInfo.InvariantCulture))
            .ToArray();

        float MaxWidth(string[] labels) => labels.Max(label => g.MeasureString(label, Theme.Mono).Width);
        int titleHeight = (int)Math.Ceiling(g.MeasureString(TitleText, Theme.Bold).Height);
        SizeF predatorLegendSize = g.MeasureString(PredatorAxisName, Theme.Body);
        int upperLegendHeight = (int)Math.Ceiling(Math.Max(g.MeasureString(PreyAxisName, Theme.Body).Height, predatorLegendSize.Height));
        int lowerLegendHeight = (int)Math.Ceiling(g.MeasureString(PolarizationAxisName, Theme.Body).Height);
        SizeF captionSize = g.MeasureString(TimeAxisCaption, Theme.Body);
        int captionHeight = (int)Math.Ceiling(captionSize.Height);
        int tickHeight = (int)Math.Ceiling(g.MeasureString("0.0", Theme.Mono).Height);
        int tickHalf = (int)Math.Ceiling(tickHeight / 2f);

        int leftMargin = pad + (int)Math.Ceiling(Math.Max(MaxWidth(preyLabels), MaxWidth(PolarizationLabels))) + TickLabelGap;
        int rightMargin = pad + (int)Math.Ceiling(MaxWidth(predatorLabels)) + TickLabelGap;
        int topMargin = pad + titleHeight + titleToLegend + upperLegendHeight + legendToPlot + tickHalf;
        int gap = tickHalf + sectionGap + lowerLegendHeight + legendToPlot + tickHalf;
        int tickBlock = Math.Max(tickHalf, TickGap + tickHeight);
        int bottomMargin = tickBlock + captionGap + captionHeight + pad;

        int chartWidth = Width - leftMargin - rightMargin;
        int availablePlotsHeight = Height - topMargin - bottomMargin - gap;
        int polarizationHeight = availablePlotsHeight * 35 / 100;
        int populationHeight = availablePlotsHeight - polarizationHeight;
        if (chartWidth < LogicalToDeviceUnits(40) || populationHeight < 2 * tickHeight || polarizationHeight < 2 * tickHeight)
        {
            return;
        }

        var populationPlot = new Rectangle(leftMargin, topMargin, chartWidth, populationHeight);
        var polarizationPlot = new Rectangle(leftMargin, populationPlot.Bottom + gap, chartWidth, polarizationHeight);

        using var gridPen = new Pen(Color.FromArgb(70, 0, 0, 0), LogicalToDeviceUnits(10) / 10f) { DashStyle = DashStyle.Dash };
        using var axisPen = new Pen(Color.Black, LogicalToDeviceUnits(3));

        int upperLegendY = pad + titleHeight + titleToLegend;
        float rightLegendX = Width - pad - (SampleLen + SampleGap + predatorLegendSize.Width);
        DrawLegendItem(g, PreyAxisName, Theme.PreyColor, Theme.PreyColor, pad, upperLegendY);
        DrawLegendItem(g, PredatorAxisName, Theme.PredatorColor, Theme.PredatorColor, rightLegendX, upperLegendY, dashed: true);

        DrawHorizontalGrid(g, populationPlot, gridPen, preyLabels, Theme.PreyColor, predatorLabels, Theme.PredatorColor);
        DrawTimeGrid(g, populationPlot, gridPen, startTime, endTime, drawLabels: false);
        g.DrawRectangle(axisPen, populationPlot);
        if (_history.Count > 1)
        {
            DrawSeries(g, populationPlot, startTime, endTime, (double)preyStep * PopulationDivisions, p => p.Prey, Theme.PreyColor);
            DrawSeries(g, populationPlot, startTime, endTime, (double)predatorStep * PopulationDivisions, p => p.Predator, Theme.PredatorColor, dashed: true);
        }

        int lowerLegendY = populationPlot.Bottom + tickHalf + sectionGap;
        DrawLegendItem(g, PolarizationAxisName, Theme.Polarization, Theme.Polarization, pad, lowerLegendY);

        DrawHorizontalGrid(g, polarizationPlot, gridPen, PolarizationLabels, Theme.Polarization);
        DrawTimeGrid(g, polarizationPlot, gridPen, startTime, endTime, drawLabels: true);
        g.DrawRectangle(axisPen, polarizationPlot);

        float captionX = Math.Clamp(
            polarizationPlot.Left + (polarizationPlot.Width - captionSize.Width) / 2f,
            pad,
            Math.Max(pad, Width - pad - captionSize.Width));
        g.DrawString(TimeAxisCaption, Theme.Body, Brushes.Black, captionX, polarizationPlot.Bottom + tickBlock + captionGap);
        if (_history.Count > 1)
        {
            DrawSeries(g, polarizationPlot, startTime, endTime, 1, p => p.Polarization, Theme.Polarization);
        }
    }

    /// <summary>Trả về bước chia đẹp nhỏ nhất (1, 2, 5 × 10^n) không nhỏ hơn <paramref name="minStep"/>.</summary>
    private static double NiceStep(double minStep)
    {
        double scale = Math.Pow(10, Math.Floor(Math.Log10(Math.Max(minStep, 1e-9))));
        double ratio = minStep / scale;
        double factor = ratio <= 1 + 1e-9 ? 1 : ratio <= 2 + 1e-9 ? 2 : ratio <= 5 + 1e-9 ? 5 : 10;
        return factor * scale;
    }

    /// <summary>Vẽ lưới ngang đứt nét cùng nhãn trục trái và tùy chọn trục phải.</summary>
    private void DrawHorizontalGrid(Graphics g, Rectangle plot, Pen gridPen,
        string[] leftLabels, Color leftColor, string[]? rightLabels = null, Color rightColor = default)
    {
        int divisions = leftLabels.Length - 1;
        using var leftBrush = new SolidBrush(leftColor);
        using var rightBrush = rightLabels is null ? null : new SolidBrush(rightColor);
        for (int i = 0; i <= divisions; i++)
        {
            int y = plot.Bottom - plot.Height * i / divisions;
            g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
            SizeF leftSize = g.MeasureString(leftLabels[i], Theme.Mono);
            if (i % 2 != 0 && plot.Height / divisions < leftSize.Height)
            {
                continue;
            }

            g.DrawString(leftLabels[i], Theme.Mono, leftBrush, plot.Left - TickLabelGap - leftSize.Width, y - leftSize.Height / 2f);
            if (rightLabels is not null && rightBrush is not null)
            {
                SizeF rightSize = g.MeasureString(rightLabels[i], Theme.Mono);
                g.DrawString(rightLabels[i], Theme.Mono, rightBrush, plot.Right + TickLabelGap, y - rightSize.Height / 2f);
            }
        }
    }

    /// <summary>Vẽ lưới dọc đứt nét tại các bội số chính xác của bước thời gian đẹp và tùy chọn nhãn.</summary>
    private void DrawTimeGrid(Graphics g, Rectangle plot, Pen gridPen, double startTime, double endTime, bool drawLabels)
    {
        double span = endTime - startTime;
        double step = NiceStep(span / MaxTimeIntervals);
        int decimals = step >= 1 ? 0 : Math.Clamp((int)Math.Ceiling(-Math.Log10(step) - 1e-9), 1, 2);
        string format = $"F{decimals}";
        long kMin = (long)Math.Ceiling(startTime / step - 1e-9);
        long kMax = (long)Math.Floor(endTime / step + 1e-9);

        for (long k = kMin; k <= kMax; k++)
        {
            double value = k * step;
            float tickX = (float)(plot.Left + Math.Clamp((value - startTime) / span, 0, 1) * plot.Width);
            g.DrawLine(gridPen, tickX, plot.Top, tickX, plot.Bottom);
            if (!drawLabels)
            {
                continue;
            }

            string label = value.ToString(format, CultureInfo.InvariantCulture);
            SizeF size = g.MeasureString(label, Theme.Mono);
            float labelX = Math.Clamp(tickX - size.Width / 2f, Pad, Math.Max(Pad, Width - Pad - size.Width));
            g.DrawString(label, Theme.Mono, Brushes.Black, labelX, plot.Bottom + TickGap);
        }
    }

    /// <summary>Vẽ đường dữ liệu lịch sử trong khung đồ thị đã cho (tùy chọn nét đứt).</summary>
    private void DrawSeries(Graphics g, Rectangle plot, double startTime, double endTime, double maxValue,
        Func<(double Time, int Prey, int Predator, double Polarization), double> selector, Color color, bool dashed = false)
    {
        PointF[] points = _history.Select(p => new PointF(
            (float)(plot.Left + (p.Time - startTime) / (endTime - startTime) * plot.Width),
            plot.Bottom - (float)(Math.Clamp(selector(p), 0, maxValue) / maxValue * plot.Height))).ToArray();
        using var pen = new Pen(color, SeriesWidth) { DashStyle = dashed ? DashStyle.Dash : DashStyle.Solid };
        g.DrawLines(pen, points);
    }

    /// <summary>Vẽ một mục chú giải gồm đoạn mẫu màu (tùy chọn nét đứt) và tên trục.</summary>
    private void DrawLegendItem(Graphics g, string text, Color lineColor, Color textColor, float x, float y, bool dashed = false)
    {
        SizeF size = g.MeasureString(text, Theme.Body);
        float lineY = y + size.Height / 2f;
        using var linePen = new Pen(lineColor, SeriesWidth) { DashStyle = dashed ? DashStyle.Dash : DashStyle.Solid };
        g.DrawLine(linePen, x, lineY, x + SampleLen, lineY);
        using var textBrush = new SolidBrush(textColor);
        g.DrawString(text, Theme.Body, textBrush, x + SampleLen + SampleGap, y);
    }
}
