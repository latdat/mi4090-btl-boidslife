using System.Diagnostics;

namespace BoidsLife.Core.Solver;

/// <summary>Giới hạn số bước mô phỏng thực hiện trong một lần gọi theo ngân sách thời gian.</summary>
public sealed class SimulationWorkBudget
{
    private readonly Func<long> _timestamp;
    private readonly long _budgetTicks;

    public SimulationWorkBudget(TimeSpan budget, Func<long>? timestamp = null)
    {
        if (budget <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(budget), "Ngân sách thời gian phải dương.");
        }

        _timestamp = timestamp ?? Stopwatch.GetTimestamp;
        _budgetTicks = Math.Max(1, (long)(budget.TotalSeconds * Stopwatch.Frequency));
    }

    public int Run(int requestedTicks, Action step)
    {
        ArgumentNullException.ThrowIfNull(step);
        if (requestedTicks <= 0)
        {
            return 0;
        }

        long started = _timestamp();
        int completed = 0;
        while (completed < requestedTicks)
        {
            if (completed > 0 && _timestamp() - started >= _budgetTicks)
            {
                break;
            }

            step();
            completed++;
        }

        return completed;
    }
}
