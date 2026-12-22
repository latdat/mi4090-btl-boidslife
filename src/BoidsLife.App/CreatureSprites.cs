using System.Drawing.Imaging;
using BoidsLife.Core.Model;
using BoidsLife.Core.Solver;

namespace BoidsLife.App;

/// <summary>Bộ nhớ đệm sprite sinh vật và lá cỏ cho đúng một mức phóng đại (scale).</summary>
internal sealed class CreatureSprites : IDisposable
{
    private const int KindCount = 2;
    private const int PhaseCount = 3;
    private const int HeadingCount = 72;
    private const float DegreesPerStep = 360f / HeadingCount;
    private const float MinGrassBladeCellSize = 10f;

    /// <summary>Độ uốn đuôi lớn nhất của mỗi loài, theo đơn vị chiều dài thân.</summary>
    public const float FishTailBend = 0.126f;
    public const float SharkTailBend = 0.144f;

    private static readonly float[] FishBends = { -FishTailBend, 0f, FishTailBend };
    private static readonly float[] SharkBends = { -SharkTailBend, 0f, SharkTailBend };

    private readonly Bitmap[,,] _sprites = new Bitmap[KindCount, PhaseCount, HeadingCount];
    private readonly SizeF _cellSize;
    private readonly Bitmap? _grassBlades;

    public CreatureSprites(float scale, SizeF cellSize)
    {
        _cellSize = cellSize;

        RenderKind(AgentKind.Prey, 0, scale, FishBends);
        RenderKind(AgentKind.Predator, 1, scale, SharkBends);

        if (cellSize.Width >= MinGrassBladeCellSize && cellSize.Height >= MinGrassBladeCellSize)
        {
            // Dùng Floor trừ 1 px để ô kề nhau luôn hở tối thiểu 1 px bất kể làm tròn tọa độ.
            int bladeWidth = Math.Max(1, (int)Math.Floor(cellSize.Width) - 1);
            int bladeHeight = Math.Max(1, (int)Math.Floor(cellSize.Height) - 1);
            _grassBlades = new Bitmap(bladeWidth, bladeHeight, PixelFormat.Format32bppPArgb);
            using var g = Graphics.FromImage(_grassBlades);
            CreatureShapes.DrawGrassBlades(g, new RectangleF(0, 0, bladeWidth, bladeHeight));
        }
    }

    /// <summary>Chiều dài hiển thị của sinh vật trên màn hình (pixel thiết bị).</summary>
    public static float ScreenLength(AgentKind kind, float scale) =>
        kind == AgentKind.Predator
            ? Math.Max(40f * scale, 18f)
            : Math.Max(20f * scale, 9f);

    /// <summary>Vẽ sprite sinh vật căn giữa tại (<paramref name="x"/>, <paramref name="y"/>) theo pixel nguyên.</summary>
    public void DrawAgent(Graphics g, AgentView agent, float x, float y, int tick)
    {
        int heading = 0;
        if (agent.Velocity.LengthSquared >= 1e-6)
        {
            double angle = Math.Atan2(agent.Velocity.Y, agent.Velocity.X);
            int step = (int)Math.Round(angle * HeadingCount / (2.0 * Math.PI));
            heading = ((step % HeadingCount) + HeadingCount) % HeadingCount;
        }

        // Lấy pha từ tick mô phỏng để sinh vật đứng yên khi tạm dừng.
        int rawPhase = (tick / 3 + agent.Id) % 4;
        int phase = rawPhase == 3 ? 1 : rawPhase;
        int kindIndex = agent.Kind == AgentKind.Predator ? 1 : 0;

        Bitmap sprite = _sprites[kindIndex, phase, heading];
        int left = (int)Math.Round(x - sprite.Width / 2f);
        int top = (int)Math.Round(y - sprite.Height / 2f);
        g.DrawImage(sprite, new Rectangle(left, top, sprite.Width, sprite.Height));
    }

    /// <summary>Vẽ một ô cỏ; ô nhỏ hơn 10 px tô đặc, ô lớn chừa khe 1 px và dán thêm lá cỏ.</summary>
    public void DrawGrassCell(Graphics g, Brush smallBrush, Brush cellBrush, float x, float y)
    {
        if (_grassBlades is null)
        {
            g.FillRectangle(smallBrush, x, y, _cellSize.Width, _cellSize.Height);
            return;
        }

        int left = (int)Math.Round(x);
        int top = (int)Math.Round(y);
        g.FillRectangle(cellBrush, left, top, _grassBlades.Width, _grassBlades.Height);
        g.DrawImage(_grassBlades, new Rectangle(left, top, _grassBlades.Width, _grassBlades.Height));
    }

    public void Dispose()
    {
        foreach (Bitmap bitmap in _sprites)
        {
            bitmap.Dispose();
        }

        _grassBlades?.Dispose();
    }

    private void RenderKind(AgentKind kind, int kindIndex, float scale, float[] bends)
    {
        float length = ScreenLength(kind, scale);
        int side = (int)Math.Ceiling(length * 1.3f) + 2;
        var center = new PointF(side / 2f, side / 2f);

        for (int phase = 0; phase < PhaseCount; phase++)
        {
            for (int heading = 0; heading < HeadingCount; heading++)
            {
                var bitmap = new Bitmap(side, side, PixelFormat.Format32bppPArgb);
                using (var g = Graphics.FromImage(bitmap))
                {
                    CreatureShapes.Draw(g, kind, center, length, heading * DegreesPerStep, bends[phase]);
                }

                _sprites[kindIndex, phase, heading] = bitmap;
            }
        }
    }
}
