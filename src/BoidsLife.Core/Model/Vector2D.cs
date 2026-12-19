namespace BoidsLife.Core.Model;

/// <summary>Vector 2 chiều bất biến (value object). Không có side-effect khi tính toán.</summary>
public readonly struct Vector2D : IEquatable<Vector2D>
{
    private const double ZeroLengthEpsilon = 1e-12;

    public double X { get; }
    public double Y { get; }

    public Vector2D(double x, double y)
    {
        if (!double.IsFinite(x))
        {
            throw new InvalidParameterException(nameof(x), "tọa độ Vector2D phải là số hữu hạn.");
        }

        if (!double.IsFinite(y))
        {
            throw new InvalidParameterException(nameof(y), "tọa độ Vector2D phải là số hữu hạn.");
        }

        X = x;
        Y = y;
    }

    public static Vector2D Zero => new(0, 0);

    public double LengthSquared => X * X + Y * Y;

    public double Length => Math.Sqrt(LengthSquared);

    public static Vector2D operator +(Vector2D a, Vector2D b) => new(a.X + b.X, a.Y + b.Y);

    public static Vector2D operator -(Vector2D a, Vector2D b) => new(a.X - b.X, a.Y - b.Y);

    public static Vector2D operator -(Vector2D a) => new(-a.X, -a.Y);

    public static Vector2D operator *(Vector2D a, double k) => new(a.X * k, a.Y * k);

    public static Vector2D operator *(double k, Vector2D a) => a * k;

    public static Vector2D operator /(Vector2D a, double k) => new(a.X / k, a.Y / k);

    /// <summary>Vector đơn vị cùng hướng. Ném <see cref="InvalidOperationException"/> với vector 0.</summary>
    public Vector2D Normalize()
    {
        double length = Length;
        if (length < ZeroLengthEpsilon)
        {
            throw new InvalidOperationException("Không thể chuẩn hóa vector có độ dài bằng 0.");
        }

        return this / length;
    }

    /// <summary>Cắt độ dài vector về tối đa <paramref name="maxLength"/>, giữ nguyên hướng.</summary>
    public Vector2D ClampLength(double maxLength)
    {
        double lengthSquared = LengthSquared;
        if (lengthSquared <= maxLength * maxLength)
        {
            return this;
        }

        return this * (maxLength / Math.Sqrt(lengthSquared));
    }

    public double Distance(Vector2D other) => (this - other).Length;

    public bool Equals(Vector2D other) => X == other.X && Y == other.Y;

    public override bool Equals(object? obj) => obj is Vector2D other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(X, Y);

    public static bool operator ==(Vector2D a, Vector2D b) => a.Equals(b);

    public static bool operator !=(Vector2D a, Vector2D b) => !a.Equals(b);

    public override string ToString() => $"({X:0.###}, {Y:0.###})";
}
