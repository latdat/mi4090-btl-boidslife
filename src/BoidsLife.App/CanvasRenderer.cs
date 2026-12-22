using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using BoidsLife.Core.Model;
using BoidsLife.Core.Solver;

namespace BoidsLife.App;

/// <summary>Vùng hiển thị 2D của thế giới (Observer): chỉ đọc <see cref="SimSnapshot"/>, không chạm vào domain.</summary>
internal sealed class CanvasRenderer : Control, ISimulationObserver
{
    private const float GridSpacingWorld = 100f;
    private const int PickRadiusLogicalPixels = 14;
    // Tối thiểu bằng nửa thân cá mập (dài 40 đơn vị thế giới) để bấm trúng đầu/đuôi vẫn chọn được.
    private const double MinPickRadiusWorld = 20;

    private int ViewMargin => LogicalToDeviceUnits(40);

    private SimSnapshot? _latest;
    private int? _selectedId;
    private double _selectedVision;
    private Bitmap? _background;
    private CreatureSprites? _sprites;
    private (Size Size, int Dpi, double WorldWidth, double WorldHeight, int GridColumns, int GridRows) _cacheKey;

    public CanvasRenderer()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Theme.OffWhite;
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool ShowVisionRing { get; set; } = true;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool ShowGrass { get; set; } = true;

    public event Action<Vector2D, double>? WorldClicked;

    public event Action? OutsideClicked;

    public void SelectAgent(int? id, double visionRadius)
    {
        _selectedId = id;
        _selectedVision = visionRadius;
    }

    public void OnSimulationTick(SimSnapshot snapshot) => _latest = snapshot;

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button != MouseButtons.Left || _latest is null)
        {
            return;
        }

        (float scale, PointF origin) = ComputeLayout(_latest);
        var worldRect = new RectangleF(origin.X, origin.Y, scale * (float)_latest.WorldWidth, scale * (float)_latest.WorldHeight);
        if (!worldRect.Contains(e.X, e.Y))
        {
            OutsideClicked?.Invoke();
            return;
        }

        var position = new Vector2D((e.X - origin.X) / scale, (e.Y - origin.Y) / scale);
        double pickRadius = Math.Max(LogicalToDeviceUnits(PickRadiusLogicalPixels) / scale, MinPickRadiusWorld);
        WorldClicked?.Invoke(position, pickRadius);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width <= 0 || Height <= 0)
        {
            return;
        }

        Graphics g = e.Graphics;
        if (_latest is null)
        {
            g.Clear(Theme.OffWhite);
            g.DrawString("Chưa có dữ liệu", Theme.Bold, Brushes.Black, 12, 12);
            return;
        }

        SimSnapshot snapshot = _latest;
        (float scale, PointF origin) = ComputeLayout(snapshot);
        (Bitmap background, CreatureSprites sprites) = EnsureCache(snapshot, scale, origin);

        // Dùng đích pixel nguyên và SourceCopy để tránh co giãn theo DPI và hòa trộn dư thừa.
        g.CompositingMode = CompositingMode.SourceCopy;
        g.DrawImage(background, new Rectangle(0, 0, background.Width, background.Height));
        g.CompositingMode = CompositingMode.SourceOver;

        var worldRect = new RectangleF(origin.X, origin.Y, scale * (float)snapshot.WorldWidth, scale * (float)snapshot.WorldHeight);
        g.SetClip(worldRect);

        g.SmoothingMode = SmoothingMode.None;
        if (ShowGrass)
        {
            DrawGrass(g, snapshot, sprites, scale, origin);
        }

        g.TranslateTransform(origin.X, origin.Y);
        g.ScaleTransform(scale, scale);
        DrawCoordinateGrid(g, snapshot, scale);
        g.ResetTransform();

        DrawAgents(g, snapshot, sprites, scale, origin);

        g.ResetClip();
        g.SmoothingMode = SmoothingMode.None;
        using var border = new Pen(Color.Black, 3f);
        g.DrawRectangle(border, worldRect.X, worldRect.Y, worldRect.Width, worldRect.Height);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _background?.Dispose();
            _sprites?.Dispose();
        }

        base.Dispose(disposing);
    }

    private (Bitmap Background, CreatureSprites Sprites) EnsureCache(SimSnapshot snapshot, float scale, PointF origin)
    {
        var key = (Size, Dpi: DeviceDpi, snapshot.WorldWidth, snapshot.WorldHeight, snapshot.GridColumns, snapshot.GridRows);
        if (_background is not null && _sprites is not null && _cacheKey == key)
        {
            return (_background, _sprites);
        }

        _background?.Dispose();
        _sprites?.Dispose();

        var bitmap = new Bitmap(key.Size.Width, key.Size.Height, PixelFormat.Format32bppPArgb);

        // Khớp DPI của bitmap với màn hình hiện tại để cỡ chữ điểm (pt) giữ đúng tỉ lệ.
        bitmap.SetResolution(key.Dpi, key.Dpi);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(Theme.OffWhite);
            using var waterBrush = new SolidBrush(Theme.Water);
            g.FillRectangle(waterBrush, origin.X, origin.Y, scale * (float)snapshot.WorldWidth, scale * (float)snapshot.WorldHeight);
            DrawAxisLabels(g, snapshot, scale, origin);
            DrawLegend(g);
        }

        var cellSize = new SizeF(
            scale * (float)snapshot.WorldWidth / snapshot.GridColumns,
            scale * (float)snapshot.WorldHeight / snapshot.GridRows);
        var sprites = new CreatureSprites(scale, cellSize);

        _background = bitmap;
        _sprites = sprites;
        _cacheKey = key;
        return (bitmap, sprites);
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

    private static void DrawGrass(Graphics g, SimSnapshot snapshot, CreatureSprites sprites, float scale, PointF origin)
    {
        float cellWidth = scale * (float)snapshot.WorldWidth / snapshot.GridColumns;
        float cellHeight = scale * (float)snapshot.WorldHeight / snapshot.GridRows;
        using var smallBrush = new SolidBrush(Theme.Grass);
        using var cellBrush = new SolidBrush(Theme.GrassCell);
        for (int c = 0; c < snapshot.GridColumns; c++)
        {
            float x = origin.X + c * cellWidth;
            for (int r = 0; r < snapshot.GridRows; r++)
            {
                if (snapshot.LifeCells[c * snapshot.GridRows + r])
                {
                    sprites.DrawGrassCell(g, smallBrush, cellBrush, x, origin.Y + r * cellHeight);
                }
            }
        }
    }

    private static void DrawCoordinateGrid(Graphics g, SimSnapshot snapshot, float scale)
    {
        using var pen = new Pen(Color.FromArgb(60, 20, 60, 90), 1f / scale);
        for (float x = GridSpacingWorld; x < snapshot.WorldWidth; x += GridSpacingWorld)
        {
            g.DrawLine(pen, x, 0, x, (float)snapshot.WorldHeight);
        }

        for (float y = GridSpacingWorld; y < snapshot.WorldHeight; y += GridSpacingWorld)
        {
            g.DrawLine(pen, 0, y, (float)snapshot.WorldWidth, y);
        }
    }

    private void DrawAgents(Graphics g, SimSnapshot snapshot, CreatureSprites sprites, float scale, PointF origin)
    {
        AgentView? selected = null;
        foreach (AgentView agent in snapshot.Agents)
        {
            float x = origin.X + (float)agent.Position.X * scale;
            float y = origin.Y + (float)agent.Position.Y * scale;
            sprites.DrawAgent(g, agent, x, y, snapshot.Tick);

            if (agent.Id == _selectedId)
            {
                selected = agent;
            }
        }

        if (selected is not null)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            DrawSelection(g, selected, scale, origin);
        }
    }

    private void DrawSelection(Graphics g, AgentView agent, float scale, PointF origin)
    {
        float x = origin.X + (float)agent.Position.X * scale;
        float y = origin.Y + (float)agent.Position.Y * scale;
        float selectRadius = CreatureSprites.ScreenLength(agent.Kind, scale) / 2f + LogicalToDeviceUnits(4);
        using var highlight = new Pen(Color.Black, 2.5f);
        g.DrawEllipse(highlight, x - selectRadius, y - selectRadius, 2 * selectRadius, 2 * selectRadius);
        if (!ShowVisionRing)
        {
            return;
        }

        float radius = (float)_selectedVision * scale;
        using var vision = new Pen(Theme.VisionRing, 2f) { DashStyle = DashStyle.Dash };
        g.DrawEllipse(vision, x - radius, y - radius, 2 * radius, 2 * radius);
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
        int shapeToText = LogicalToDeviceUnits(6);
        int itemGap = LogicalToDeviceUnits(18);
        int fishLength = LogicalToDeviceUnits(22);
        int sharkLength = LogicalToDeviceUnits(34);
        int grassSize = LogicalToDeviceUnits(16);

        (string Label, AgentKind? Kind, int Width, float TailBend)[] items =
        [
            ("Con mồi", AgentKind.Prey, fishLength, CreatureSprites.FishTailBend),
            ("Kẻ săn mồi", AgentKind.Predator, sharkLength, CreatureSprites.SharkTailBend),
            ("Cỏ (Game of Life)", null, grassSize, 0f),
        ];

        float textHeight = g.MeasureString(items[0].Label, Theme.Body).Height;
        float x = LogicalToDeviceUnits(8);
        float y = Height - textHeight - LogicalToDeviceUnits(10);
        float centerY = y + textHeight / 2f;

        using var grassBrush = new SolidBrush(Theme.GrassCell);
        foreach ((string label, AgentKind? kind, int width, float tailBend) in items)
        {
            if (kind is AgentKind agentKind)
            {
                CreatureShapes.Draw(g, agentKind, new PointF(x + width / 2f, centerY), width, 0f, tailBend);
            }
            else
            {
                var cell = new RectangleF(x, centerY - width / 2f, width, width);
                g.FillRectangle(grassBrush, cell);
                CreatureShapes.DrawGrassBlades(g, cell);
            }

            g.DrawString(label, Theme.Body, Brushes.Black, x + width + shapeToText, y);
            x += width + shapeToText + g.MeasureString(label, Theme.Body).Width + itemGap;
        }
    }
}
