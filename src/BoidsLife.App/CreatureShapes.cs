using System.Drawing.Drawing2D;
using BoidsLife.Core.Model;

namespace BoidsLife.App;

/// <summary>Hình học vector của cá, cá mập và lá cỏ (chưa có bộ nhớ đệm).</summary>
internal static class CreatureShapes
{
    private const float CurveTension = 0.35f;
    private const float OutlineMinLength = 12f;

    private static readonly (float X, float W)[] SharkStations =
    {
        (0.5f, 0.005f),
        (0.44f, 0.055f),
        (0.30f, 0.095f),
        (0.12f, 0.11f),
        (-0.08f, 0.085f),
        (-0.26f, 0.04f),
        (-0.39f, 0.014f),
    };

    private static readonly PointF[] SharkPectoral =
    {
        new(0.20f, 0.07f),
        new(0.02f, 0.25f),
        new(-0.05f, 0.24f),
        new(0.05f, 0.08f),
    };

    private static readonly PointF[] SharkDorsal =
    {
        new(0.10f, 0.012f),
        new(-0.06f, 0.03f),
        new(-0.10f, 0f),
        new(-0.06f, -0.012f),
    };

    private static readonly (float X, float W)[] FishStations =
    {
        (0.5f, 0.01f),
        (0.40f, 0.10f),
        (0.20f, 0.17f),
        (-0.04f, 0.15f),
        (-0.24f, 0.07f),
        (-0.39f, 0.02f),
    };

    private static readonly PointF[] FishPectoral =
    {
        new(0.14f, 0.12f),
        new(-0.05f, 0.27f),
        new(-0.03f, 0.10f),
    };

    /// <summary>Vẽ một con mồi (cá) hoặc kẻ săn mồi (cá mập) hướng mũi về +x ở góc 0°, dài khoảng 1 đơn vị trước khi nhân <paramref name="length"/>.</summary>
    public static void Draw(Graphics g, AgentKind kind, PointF center, float length, float angleDegrees, float tailBend)
    {
        bool isPredator = kind == AgentKind.Predator;
        Color bodyColor = isPredator ? Theme.PredatorColor : Theme.PreyColor;
        Color finColor = isPredator ? Theme.PredatorFin : Theme.PreyFin;

        using var bodyBrush = new SolidBrush(bodyColor);
        using var finBrush = new SolidBrush(finColor);
        // Chỉ vẽ viền khi hình đủ lớn để tránh nét dày hơn thân cá ở kích thước nhỏ.
        using Pen? outline = length >= OutlineMinLength
            ? new Pen(Color.FromArgb(bodyColor.R / 2, bodyColor.G / 2, bodyColor.B / 2), 1f / length)
            {
                LineJoin = LineJoin.Round,
            }
            : null;

        GraphicsState state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TranslateTransform(center.X, center.Y);
        g.RotateTransform(angleDegrees);
        g.ScaleTransform(length, length);

        if (isPredator)
        {
            DrawShark(g, bodyBrush, finBrush, outline, tailBend);
        }
        else
        {
            DrawFish(g, bodyBrush, finBrush, outline, tailBend);
        }
        g.Restore(state);
    }

    /// <summary>Vẽ ba lá cỏ bên trong ô <paramref name="cell"/>.</summary>
    public static void DrawGrassBlades(Graphics g, RectangleF cell)
    {
        GraphicsState state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(Theme.GrassBlade, Math.Max(1f, cell.Width * 0.15f))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
        };
        DrawBlade(g, pen, cell, 0.50f, 0.92f, 0.50f, 0.12f);
        DrawBlade(g, pen, cell, 0.36f, 0.92f, 0.14f, 0.38f);
        DrawBlade(g, pen, cell, 0.64f, 0.92f, 0.88f, 0.32f);
        g.Restore(state);
    }

    private static void DrawShark(Graphics g, Brush bodyBrush, Brush finBrush, Pen? outline, float bend)
    {
        FillPolygon(g, finBrush, outline, Tail(0.15f, 0.10f, bend));
        FillPolygon(g, finBrush, outline, SharkPectoral);
        FillPolygon(g, finBrush, outline, MirrorY(SharkPectoral));
        DrawBody(g, bodyBrush, outline, Body(SharkStations, bend));
        g.FillPolygon(finBrush, SharkDorsal);
    }

    private static void DrawFish(Graphics g, Brush bodyBrush, Brush finBrush, Pen? outline, float bend)
    {
        FillPolygon(g, finBrush, outline, Tail(0.16f, 0.17f, bend));
        g.FillPolygon(finBrush, FishPectoral);
        g.FillPolygon(finBrush, MirrorY(FishPectoral));
        DrawBody(g, bodyBrush, outline, Body(FishStations, bend));
    }

    private static void DrawBody(Graphics g, Brush brush, Pen? outline, PointF[] points)
    {
        g.FillClosedCurve(brush, points, FillMode.Alternate, CurveTension);
        if (outline is not null)
        {
            g.DrawClosedCurve(outline, points, CurveTension, FillMode.Alternate);
        }
    }

    private static void FillPolygon(Graphics g, Brush brush, Pen? outline, PointF[] points)
    {
        g.FillPolygon(brush, points);
        if (outline is not null)
        {
            g.DrawPolygon(outline, points);
        }
    }

    private static void DrawBlade(Graphics g, Pen pen, RectangleF cell, float x1, float y1, float x2, float y2) =>
        g.DrawLine(
            pen,
            cell.X + x1 * cell.Width,
            cell.Y + y1 * cell.Height,
            cell.X + x2 * cell.Width,
            cell.Y + y2 * cell.Height);

    private static float SpineOffset(float x, float bend)
    {
        if (x > 0.2f)
        {
            return 0f;
        }

        float t = (0.2f - x) / 0.7f;
        return bend * t * t;
    }

    // Biên thân khép kín: đi từ mũi về đuôi ở nửa +w rồi quay lại mũi ở nửa -w.
    private static PointF[] Body((float X, float W)[] stations, float bend)
    {
        var points = new PointF[stations.Length * 2];
        for (int i = 0; i < stations.Length; i++)
        {
            (float x, float w) = stations[i];
            float y = SpineOffset(x, bend);
            points[i] = new PointF(x, y + w);
            points[points.Length - 1 - i] = new PointF(x, y - w);
        }

        return points;
    }

    // Đuôi nối tiếp độ cong và độ dốc của sống lưng tại x = -0.38.
    private static PointF[] Tail(float length, float halfWidth, float bend)
    {
        float t = (0.2f + 0.38f) / 0.7f;
        float y = bend * t * t;
        float k = -2f * bend * 0.58f / 0.49f;
        PointF Q(float d, float s) => new(-0.38f - d, y - k * d + s);
        return new[] { Q(-0.02f, 0.012f), Q(length, halfWidth), Q(length * 0.62f, 0f), Q(length, -halfWidth), Q(-0.02f, -0.012f) };
    }

    private static PointF[] MirrorY(PointF[] points)
    {
        var mirrored = new PointF[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            mirrored[i] = new PointF(points[i].X, -points[i].Y);
        }

        return mirrored;
    }
}
