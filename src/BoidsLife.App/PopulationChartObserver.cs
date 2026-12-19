using System.Drawing.Drawing2D;
using BoidsLife.Core.Solver;

namespace BoidsLife.App;

/// <summary>
/// Đồ thị quần thể theo thời gian (Observer). Trục trái: con mồi, trục phải: kẻ săn mồi
/// (hai thang riêng vì số lượng chênh nhau nhiều bậc).
/// </summary>
internal sealed class PopulationChartObserver : Control, ISimulationObserver
{
    private const int MaxPoints = 600;
    private const int SampleEveryTicks = 5;

    private int LeftMargin => LogicalToDeviceUnits(46);
    private int RightMargin => LogicalToDeviceUnits(46);
    private int TopMargin => LogicalToDeviceUnits(52);
    private int BottomMargin => LogicalToDeviceUnits(54);

    private readonly List<(double Time, int Prey, int Predator)> _history = new();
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

        _history.Add((snapshot.Time, snapshot.PreyCount, snapshot.PredatorCount));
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

        var plot = new Rectangle(LeftMargin, TopMargin, Width - LeftMargin - RightMargin, Height - TopMargin - BottomMargin);
        if (plot.Width < 40 || plot.Height < 40)
        {
            return;
        }

        int maxPrey = NiceCeiling(_history.Count == 0 ? 10 : Headroom(_history.Max(p => p.Prey)));
        int maxPredator = NiceCeiling(_history.Count == 0 ? 5 : Headroom(_history.Max(p => p.Predator)));
        double startTime = _history.Count == 0 ? 0 : _history[0].Time;
        double endTime = Math.Max(startTime + 1, _history.Count == 0 ? 1 : _history[^1].Time);

        DrawFrame(g, plot, maxPrey, maxPredator, startTime, endTime);
        if (_history.Count > 1)
        {
            DrawSeries(g, plot, startTime, endTime, maxPrey, p => p.Prey, Theme.PreyColor);
            DrawSeries(g, plot, startTime, endTime, maxPredator, p => p.Predator, Theme.PredatorColor);
        }

        DrawLegend(g, plot);
    }

    private static int Headroom(int value) => (int)Math.Ceiling(value * 1.1);

    private static int NiceCeiling(int value)
    {
        int[] steps = { 5, 10, 20, 50, 100, 200, 500, 1000, 2000, 5000 };
        return steps.FirstOrDefault(s => s >= value, ((value / 1000) + 1) * 1000);
    }

    private static void DrawFrame(Graphics g, Rectangle plot, int maxPrey, int maxPredator, double startTime, double endTime)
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

        for (int i = 0; i <= divisions; i++)
        {
            int x = plot.Left + plot.Width * i / divisions;
            string label = (startTime + (endTime - startTime) * i / divisions).ToString("0");
            g.DrawString(label, Theme.Mono, Brushes.Black, x - 10, plot.Bottom + 4);
        }

        using var axis = new Pen(Color.Black, 3);
        g.DrawRectangle(axis, plot);
        g.DrawString("Thời gian mô phỏng (s)", Theme.Body, Brushes.Black, plot.Left + plot.Width / 2 - 70, plot.Bottom + Theme.Mono.Height + 8);
    }

    private void DrawSeries(Graphics g, Rectangle plot, double startTime, double endTime, int maxValue, Func<(double Time, int Prey, int Predator), int> selector, Color color)
    {
        PointF[] points = _history.Select(p => new PointF(
            (float)(plot.Left + (p.Time - startTime) / (endTime - startTime) * plot.Width),
            plot.Bottom - (float)selector(p) / maxValue * plot.Height)).ToArray();
        using var pen = new Pen(color, 2.5f);
        g.DrawLines(pen, points);
    }

    private void DrawLegend(Graphics g, Rectangle plot)
    {
        using var preyBrush = new SolidBrush(Theme.PreyColor);
        using var predatorBrush = new SolidBrush(Theme.PredatorColor);
        g.DrawString("— Con mồi (trái)", Theme.Body, preyBrush, plot.Left, Theme.Bold.Height + 8);
        g.DrawString("— Kẻ săn mồi (phải)", Theme.Body, predatorBrush, plot.Left + LogicalToDeviceUnits(150), Theme.Bold.Height + 8);
    }
}
