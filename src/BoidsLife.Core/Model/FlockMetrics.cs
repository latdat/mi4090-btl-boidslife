namespace BoidsLife.Core.Model;

/// <summary>Các chỉ số thuần toán học của quần thể, không làm thay đổi trạng thái mô phỏng.</summary>
public static class FlockMetrics
{
    /// <summary>
    /// Tính chỉ số phân cực Vicsek của các con mồi còn sống
    /// φ = ‖Σ(v/‖v‖)‖ / N. Con mồi đứng yên không thuộc N; khi N = 0, kết quả là 0.
    /// </summary>
    public static double Polarization(IEnumerable<AutonomousAgent> agents)
    {
        ArgumentNullException.ThrowIfNull(agents);

        double sumX = 0;
        double sumY = 0;
        int movingPrey = 0;
        foreach (AutonomousAgent agent in agents)
        {
            if (agent.Kind != AgentKind.Prey || agent.IsDead)
            {
                continue;
            }

            double speed = agent.Velocity.Length;
            if (speed <= 0)
            {
                continue;
            }

            sumX += agent.Velocity.X / speed;
            sumY += agent.Velocity.Y / speed;
            movingPrey++;
        }

        return movingPrey == 0
            ? 0
            : Math.Sqrt(sumX * sumX + sumY * sumY) / movingPrey;
    }
}
