using System.Drawing.Drawing2D;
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
    private const int SampleEveryTicks = 5;

    private int LeftMargin => LogicalToDeviceUnits(52);
    private int RightMargin => LogicalToDeviceUnits(52);
    private int TopMargin => LogicalToDeviceUnits(58);
    private int BottomMargin => LogicalToDeviceUnits(38);

    private readonly List<(double Time, int Prey, int Predator, double Polarization)> _history = new();
    private int _lastTick = -1;

    public PopulationChartObserver()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Theme.OffWhite;
    }

    public void OnSimulationTick(SimSnapshot snapshot)
    {
        if (snapshot.Tick < _lastTick)
        {
            _history.Clear();
        }

        _lastTick = snapshot.Tick;
        if (snapshot.Tick % SampleEveryTicks != 0)
        {
            return;
        }

        _history.Add((snapshot.Time, snapshot.PreyCount, snapshot.PredatorCount, snapshot.PreyPolarization));
        if (_history.Count > MaxPoints)
        {
            _history.RemoveAt(0);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Theme.OffWhite);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.DrawString("Biến động quần thể", Theme.Bold, Brushes.Black, 4, 4);

        var chart = new Rectangle(LeftMargin, TopMargin, Width - LeftMargin - RightMargin, Height - TopMargin - BottomMargin);
        if (chart.Width < 40 || chart.Height < 80)
        {
            return;
        }

        int gap = LogicalToDeviceUnits(28);
        int polarizationHeight = Math.Max(LogicalToDeviceUnits(52), chart.Height / 4);
        int populationHeight = chart.Height - polarizationHeight - gap;
        if (populationHeight < 40)
        {
            return;
        }

        var populationPlot = new Rectangle(chart.Left, chart.Top, chart.Width, populationHeight);
        var polarizationPlot = new Rectangle(chart.Left, populationPlot.Bottom + gap, chart.Width, polarizationHeight);
        int maxPrey = NiceCeiling(_history.Count == 0 ? 10 : Headroom(_history.Max(p => p.Prey)));
        int maxPredator = NiceCeiling(_history.Count == 0 ? 5 : Headroom(_history.Max(p => p.Predator)));
        double startTime = _history.Count == 0 ? 0 : _history[0].Time;
        double endTime = Math.Max(startTime + 1, _history.Count == 0 ? 1 : _history[^1].Time);

        DrawPopulationFrame(g, populationPlot, maxPrey, maxPredator);
        if (_history.Count > 1)
        {
            DrawSeries(g, populationPlot, startTime, endTime, maxPrey, p => p.Prey, Theme.PreyColor);
            DrawSeries(g, populationPlot, startTime, endTime, maxPredator, p => p.Predator, Theme.PredatorColor);
        }

        DrawLegend(g, populationPlot);
        DrawPolarizationFrame(g, polarizationPlot, startTime, endTime);
        if (_history.Count > 1)
        {
            DrawSeries(g, polarizationPlot, startTime, endTime, 1, p => p.Polarization, Theme.Green);
        }

        DrawPolarizationLegend(g, polarizationPlot);
    }

    private static int Headroom(int value) => (int)Math.Ceiling(value * 1.1);

    private static int NiceCeiling(int value)
    {
        int[] steps = { 5, 10, 20, 50, 100, 200, 500, 1000, 2000, 5000 };
        return steps.FirstOrDefault(s => s >= value, ((value / 1000) + 1) * 1000);
    }

    private static void DrawPopulationFrame(Graphics g, Rectangle plot, int maxPrey, int maxPredator)
    {
        using var gridPen = new Pen(Color.FromArgb(70, 0, 0, 0)) { DashStyle = DashStyle.Dash };
        using var preyBrush = new SolidBrush(Theme.PreyColor);
        using var predatorBrush = new SolidBrush(Theme.PredatorColor);
        const int divisions = 4;
        for (int i = 0; i <= divisions; i++)
        {
            int y = plot.Bottom - plot.Height * i / divisions;
            g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
            g.DrawString((maxPrey * i / divisions).ToString(), Theme.Mono, preyBrush, 2, y - 8);
            g.DrawString((maxPredator * i / divisions).ToString(), Theme.Mono, predatorBrush, plot.Right + 4, y - 8);
        }

        using var axis = new Pen(Color.Black, 3);
        g.DrawRectangle(axis, plot);
    }

    private void DrawPolarizationFrame(Graphics g, Rectangle plot, double startTime, double endTime)
    {
        using var gridPen = new Pen(Color.FromArgb(70, 0, 0, 0)) { DashStyle = DashStyle.Dash };
        using var polarizationBrush = new SolidBrush(Theme.Green);
        const int divisions = 2;
        for (int i = 0; i <= divisions; i++)
        {
            int y = plot.Bottom - plot.Height * i / divisions;
            g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
            g.DrawString((i / (double)divisions).ToString("0.0"), Theme.Mono, polarizationBrush, 2, y - 8);
        }

        DrawTimeAxisLabels(g, plot, startTime, endTime);

        using var axis = new Pen(Color.Black, 3);
        g.DrawRectangle(axis, plot);
        g.DrawString("Thời gian mô phỏng (s)", Theme.Body, Brushes.Black, plot.Left + plot.Width / 2 - 70, plot.Bottom + Theme.Mono.Height + 8);
    }

    private static void DrawTimeAxisLabels(Graphics g, Rectangle plot, double startTime, double endTime)
    {
        double span = endTime - startTime;
        double[] values = Enumerable.Range(0, 5)
            .Select(i => startTime + span * i / 4)
            .ToArray();
        int decimals = span / 4 >= 1 ? 0 : Math.Clamp((int)Math.Ceiling(-Math.Log10(span / 4)), 1, 6);
        string[] labels;
        do
        {
            labels = values.Select(value => value.ToString($"F{decimals}", CultureInfo.InvariantCulture)).ToArray();
            if (labels.Distinct(StringComparer.Ordinal).Count() == labels.Length || decimals == 6)
            {
                break;
            }

            decimals++;
        }
        while (true);

        for (int i = 0; i < values.Length; i++)
        {
            int x = plot.Left + plot.Width * i / 4;
            SizeF size = g.MeasureString(labels[i], Theme.Mono);
            g.DrawString(labels[i], Theme.Mono, Brushes.Black, x - size.Width / 2, plot.Bottom + 4);
        }
    }

    private void DrawSeries(Graphics g, Rectangle plot, double startTime, double endTime, double maxValue,
        Func<(double Time, int Prey, int Predator, double Polarization), double> selector, Color color)
    {
        PointF[] points = _history.Select(p => new PointF(
            (float)(plot.Left + (p.Time - startTime) / (endTime - startTime) * plot.Width),
            plot.Bottom - (float)(Math.Clamp(selector(p), 0, maxValue) / maxValue * plot.Height))).ToArray();
        using var pen = new Pen(color, 2.5f);
        g.DrawLines(pen, points);
    }

    private void DrawLegend(Graphics g, Rectangle plot)
    {
        using var preyBrush = new SolidBrush(Theme.PreyColor);
        using var predatorBrush = new SolidBrush(Theme.PredatorColor);
        const string preyLabel = "— Con mồi (trái)";
        const string predatorLabel = "— Kẻ săn mồi (phải)";
        int legendGap = LogicalToDeviceUnits(4);
        float labelY = plot.Top - (Theme.Body.Height * 2) - legendGap - LogicalToDeviceUnits(4);
        g.DrawString(preyLabel, Theme.Body, preyBrush, plot.Left, labelY);
        g.DrawString(predatorLabel, Theme.Body, predatorBrush, plot.Left, labelY + Theme.Body.Height + legendGap);
    }

    private static void DrawPolarizationLegend(Graphics g, Rectangle plot)
    {
        using var polarizationBrush = new SolidBrush(Theme.Green);
        g.DrawString("— Phân cực φ (0–1)", Theme.Body, polarizationBrush, plot.Left, plot.Top - Theme.Body.Height - 5);
    }
}
