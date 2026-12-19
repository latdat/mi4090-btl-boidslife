
namespace BoidsLife.Core.Model;

/// <summary>Chiến lược tính một lực lái cho tác tử (Strategy Pattern).</summary>
public interface ISteeringBehavior
{
    Vector2D CalculateForce(AutonomousAgent self, World world);
}

/// <summary>Tách đàn: F_sep = - Σ (r_j - r_i) / |r_j - r_i|² với các lân cận cùng loài có d_ij &lt; r_s.</summary>
public sealed class Separation : ISteeringBehavior
{
    private const double MinDistanceSquared = 1e-6;

    public Vector2D CalculateForce(AutonomousAgent self, World world)
    {
        Vector2D force = Vector2D.Zero;
        foreach (AutonomousAgent other in world.GetNeighbors(self.Position, world.Params.SeparationRadius, self.Kind, self))
        {
            Vector2D delta = world.Space.MinImageDelta(self.Position, other.Position);
            if (delta.LengthSquared > MinDistanceSquared)
            {
                force -= delta / delta.LengthSquared;
            }
        }

        return force;
    }
}

/// <summary>Đồng hướng: F_align = (1/k) Σ v_j - v_i trên k lân cận cùng loài trong tầm nhìn.</summary>
public sealed class Alignment : ISteeringBehavior
{
    public Vector2D CalculateForce(AutonomousAgent self, World world)
    {
        List<AutonomousAgent> neighbors = world.GetNeighbors(self.Position, self.Genes.VisionRadius, self.Kind, self);
        if (neighbors.Count == 0)
        {
            return Vector2D.Zero;
        }

        Vector2D sum = Vector2D.Zero;
        foreach (AutonomousAgent other in neighbors)
        {
            sum += other.Velocity;
        }

        return sum / neighbors.Count - self.Velocity;
    }
}

/// <summary>Hướng tâm: F_coh = (1/k) Σ r_j - r_i (tính qua khoảng cách ngắn nhất trên mặt xuyến).</summary>
public sealed class Cohesion : ISteeringBehavior
{
    public Vector2D CalculateForce(AutonomousAgent self, World world)
    {
        List<AutonomousAgent> neighbors = world.GetNeighbors(self.Position, self.Genes.VisionRadius, self.Kind, self);
        if (neighbors.Count == 0)
        {
            return Vector2D.Zero;
        }

        Vector2D sum = Vector2D.Zero;
        foreach (AutonomousAgent other in neighbors)
        {
            sum += world.Space.MinImageDelta(self.Position, other.Position);
        }

        return sum / neighbors.Count;
    }
}

/// <summary>Tìm thức ăn: vector đơn vị hướng tới mục tiêu gần nhất (0 nếu không thấy mục tiêu).</summary>
public sealed class SeekFood : ISteeringBehavior
{
    private const double ArrivedDistance = 1e-6;

    public Vector2D CalculateForce(AutonomousAgent self, World world)
    {
        Vector2D? target = self.FindFoodTarget(world);
        if (target is null)
        {
            return Vector2D.Zero;
        }

        Vector2D delta = world.Space.MinImageDelta(self.Position, target.Value);
        return delta.Length < ArrivedDistance ? Vector2D.Zero : delta.Normalize();
    }
}

/// <summary>Trốn kẻ săn mồi: F_flee = - Σ (r_p - r_i) / |r_p - r_i|² trên các kẻ săn mồi trong tầm nhìn.</summary>
public sealed class FleePredator : ISteeringBehavior
{
    private const double MinDistanceSquared = 1e-6;

    public Vector2D CalculateForce(AutonomousAgent self, World world)
    {
        Vector2D force = Vector2D.Zero;
        foreach (AutonomousAgent predator in world.GetNeighbors(self.Position, self.Genes.VisionRadius, AgentKind.Predator, self))
        {
            Vector2D delta = world.Space.MinImageDelta(self.Position, predator.Position);
            if (delta.LengthSquared > MinDistanceSquared)
            {
                force -= delta / delta.LengthSquared;
            }
        }

        return force;
    }
}
