using System.Drawing.Drawing2D;
using BoidsLife.Core.Model;
using BoidsLife.Core.Solver;

namespace BoidsLife.App;

/// <summary>Vùng hiển thị 2D của thế giới (Observer): chỉ đọc <see cref="SimSnapshot"/>, không chạm vào domain.</summary>
internal sealed class CanvasRenderer : Control, ISimulationObserver
{
    private const float GridSpacingWorld = 100f;

    private int ViewMargin => LogicalToDeviceUnits(40);

    private SimSnapshot? _latest;
    private int? _selectedId;
    private double _selectedVision;

    public CanvasRenderer()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Theme.OffWhite;
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool ShowVisionRing { get; set; }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool ShowGrass { get; set; } = true;

    public event Action<Vector2D>? WorldClicked;

    public void SelectAgent(int? id, double visionRadius)
    {
        _selectedId = id;
        _selectedVision = visionRadius;
    }

    public void OnSimulationTick(SimSnapshot snapshot) => _latest = snapshot;

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (_latest is null)
        {
            return;
        }

        (float scale, PointF origin) = ComputeLayout(_latest);
        WorldClicked?.Invoke(new Vector2D((e.X - origin.X) / scale, (e.Y - origin.Y) / scale));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Theme.OffWhite);
        if (_latest is null)
        {
            g.DrawString("Chưa có dữ liệu", Theme.Bold, Brushes.Black, 12, 12);
            return;
        }

        SimSnapshot snapshot = _latest;
        (float scale, PointF origin) = ComputeLayout(snapshot);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TranslateTransform(origin.X, origin.Y);
        g.ScaleTransform(scale, scale);

        var world = new RectangleF(0, 0, (float)snapshot.WorldWidth, (float)snapshot.WorldHeight);
        g.FillRectangle(Brushes.White, world);
        if (ShowGrass)
        {
            DrawGrass(g, snapshot);
        }

        DrawCoordinateGrid(g, snapshot, scale);
        DrawAgents(g, snapshot, scale);
        using (var border = new Pen(Color.Black, 3f / scale))
        {
            g.DrawRectangle(border, world.X, world.Y, world.Width, world.Height);
        }

        g.ResetTransform();
        DrawAxisLabels(g, snapshot, scale, origin);
        DrawLegend(g);
    }

    private (float Scale, PointF Origin) ComputeLayout(SimSnapshot snapshot)
    {
        float availableWidth = Width - 2 * ViewMargin;
        float availableHeight = Height - 2 * ViewMargin;
        float scale = Math.Max(0.05f, Math.Min(availableWidth / (float)snapshot.WorldWidth, availableHeight / (float)snapshot.WorldHeight));
        float originX = (Width - scale * (float)snapshot.WorldWidth) / 2;
        float originY = (Height - scale * (float)snapshot.WorldHeight) / 2;
        return (scale, new PointF(originX, originY));
    }

    private static void DrawGrass(Graphics g, SimSnapshot snapshot)
    {
        float cellWidth = (float)snapshot.WorldWidth / snapshot.GridColumns;
        float cellHeight = (float)snapshot.WorldHeight / snapshot.GridRows;
        using var brush = new SolidBrush(Theme.Green);
        for (int c = 0; c < snapshot.GridColumns; c++)
        {
            for (int r = 0; r < snapshot.GridRows; r++)
            {
                if (snapshot.LifeCells[c * snapshot.GridRows + r])
                {
                    g.FillRectangle(brush, c * cellWidth, r * cellHeight, cellWidth, cellHeight);
                }
            }
        }
    }

    private static void DrawCoordinateGrid(Graphics g, SimSnapshot snapshot, float scale)
    {
        using var pen = new Pen(Color.FromArgb(70, 0, 0, 0), 1f / scale) { DashStyle = DashStyle.Dash };
        for (float x = GridSpacingWorld; x < snapshot.WorldWidth; x += GridSpacingWorld)
        {
            g.DrawLine(pen, x, 0, x, (float)snapshot.WorldHeight);
        }

        for (float y = GridSpacingWorld; y < snapshot.WorldHeight; y += GridSpacingWorld)
        {
            g.DrawLine(pen, 0, y, (float)snapshot.WorldWidth, y);
        }
    }

    private void DrawAgents(Graphics g, SimSnapshot snapshot, float scale)
    {
        using var preyBrush = new SolidBrush(Theme.PreyColor);
        using var predatorBrush = new SolidBrush(Theme.PredatorColor);
        using var outline = new Pen(Color.Black, 1.2f / scale);
        foreach (AgentView agent in snapshot.Agents)
        {
            bool isPredator = agent.Kind == AgentKind.Predator;
            float size = (isPredator ? 13f : 8f);
            PointF[] triangle = Triangle(agent, size);
            g.FillPolygon(isPredator ? predatorBrush : preyBrush, triangle);
            g.DrawPolygon(outline, triangle);

            if (agent.Id == _selectedId)
            {
                DrawSelection(g, agent, scale);
            }
        }
    }

    private void DrawSelection(Graphics g, AgentView agent, float scale)
    {
        float x = (float)agent.Position.X;
        float y = (float)agent.Position.Y;
        using var highlight = new Pen(Color.Black, 2.5f / scale);
        g.DrawEllipse(highlight, x - 14, y - 14, 28, 28);
        if (!ShowVisionRing)
        {
            return;
        }

        float radius = (float)_selectedVision;
        using var vision = new Pen(Theme.Pink, 2f / scale) { DashStyle = DashStyle.Dash };
        g.DrawEllipse(vision, x - radius, y - radius, 2 * radius, 2 * radius);
    }

    private static PointF[] Triangle(AgentView agent, float size)
    {
        double angle = agent.Velocity.LengthSquared < 1e-6 ? 0 : Math.Atan2(agent.Velocity.Y, agent.Velocity.X);
        PointF Point(double offsetAngle, float length) => new(
            (float)(agent.Position.X + Math.Cos(angle + offsetAngle) * length),
            (float)(agent.Position.Y + Math.Sin(angle + offsetAngle) * length));

        return new[] { Point(0, size), Point(2.5, size * 0.7f), Point(-2.5, size * 0.7f) };
    }

    private void DrawAxisLabels(Graphics g, SimSnapshot snapshot, float scale, PointF origin)
    {
        for (float x = 200; x <= snapshot.WorldWidth; x += 200)
        {
            g.DrawString(x.ToString("0"), Theme.Mono, Brushes.Black, origin.X + x * scale - 10, origin.Y - Theme.Mono.Height - 6);
        }

        for (float y = 200; y <= snapshot.WorldHeight; y += 200)
        {
            g.DrawString(y.ToString("0"), Theme.Mono, Brushes.Black, 2, origin.Y + y * scale - 8);
        }

        g.DrawString("x (px)", Theme.Mono, Brushes.Black, origin.X + (float)snapshot.WorldWidth * scale - 52, origin.Y + (float)snapshot.WorldHeight * scale + 6);
        g.DrawString("y (px)", Theme.Mono, Brushes.Black, 2, origin.Y - 6 - Theme.Mono.Height);
    }

    private void DrawLegend(Graphics g)
    {
        int x = 8;
        int y = Height - Theme.Body.Height - 10;
        foreach ((string label, Color color) in new[] { ("Con mồi", Theme.PreyColor), ("Kẻ săn mồi", Theme.PredatorColor), ("Cỏ (Game of Life)", Theme.Green) })
        {
            using var brush = new SolidBrush(color);
            g.FillRectangle(brush, x, y + 3, 14, 14);
            g.DrawRectangle(Pens.Black, x, y + 3, 14, 14);
            g.DrawString(label, Theme.Body, Brushes.Black, x + 20, y);
            x += 40 + (int)g.MeasureString(label, Theme.Body).Width;
        }
    }
}
