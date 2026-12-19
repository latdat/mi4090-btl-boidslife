namespace BoidsLife.Core.Model;

/// <summary>Không gian 2D khép kín (mặt xuyến): đi ra biên này sẽ xuất hiện lại ở biên đối diện.</summary>
public readonly struct TorusSpace
{
    public double Width { get; }
    public double Height { get; }

    public TorusSpace(double width, double height)
    {
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Kích thước không gian phải dương.");
        }

        Width = width;
        Height = height;
    }

    /// <summary>x_wrap = (x + W) mod W, y_wrap = (y + H) mod H (xử lý cả giá trị lệch nhiều chu kỳ).</summary>
    public Vector2D Wrap(Vector2D position) => new(WrapAxis(position.X, Width), WrapAxis(position.Y, Height));

    /// <summary>Vector ngắn nhất đi từ <paramref name="from"/> đến <paramref name="to"/>: dx_min = dx - W * round(dx / W).</summary>
    public Vector2D MinImageDelta(Vector2D from, Vector2D to)
    {
        Vector2D delta = to - from;
        return new Vector2D(
            delta.X - Width * Math.Round(delta.X / Width),
            delta.Y - Height * Math.Round(delta.Y / Height));
    }

    public double Distance(Vector2D a, Vector2D b) => MinImageDelta(a, b).Length;

    private static double WrapAxis(double value, double size)
    {
        double result = value % size;
        return result < 0 ? result + size : result;
    }
}
