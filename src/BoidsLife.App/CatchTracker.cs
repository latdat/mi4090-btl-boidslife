using BoidsLife.Core.Model;
using BoidsLife.Core.Solver;

namespace BoidsLife.App;

/// <summary>Theo dõi các lần kẻ săn mồi bắt được con mồi dựa trên thay đổi năng lượng giữa hai ảnh chụp (Observer).</summary>
internal sealed class CatchTracker : ISimulationObserver
{
    public const int EffectTicks = 31;

    private readonly List<(Vector2D Position, int Tick)> _recent = new();
    private Dictionary<int, double> _previousEnergies = new();
    private int _lastTick = -1;

    public int Count { get; private set; }

    public IReadOnlyList<(Vector2D Position, int Tick)> Recent => _recent;

    public void OnSimulationTick(SimSnapshot snapshot)
    {
        if (snapshot.Tick <= _lastTick)
        {
            Count = 0;
            _recent.Clear();
            _previousEnergies.Clear();
        }

        _lastTick = snapshot.Tick;
        var currentEnergies = new Dictionary<int, double>();
        HashSet<double>? birthEnergies = null;

        foreach (AgentView agent in snapshot.Agents)
        {
            if (agent.Kind != AgentKind.Predator)
            {
                continue;
            }

            currentEnergies[agent.Id] = agent.Energy;
            if (!_previousEnergies.ContainsKey(agent.Id))
            {
                birthEnergies ??= new HashSet<double>();
                birthEnergies.Add(agent.Energy);
            }
        }

        foreach (AgentView agent in snapshot.Agents)
        {
            if (agent.Kind != AgentKind.Predator || !_previousEnergies.TryGetValue(agent.Id, out double previous))
            {
                continue;
            }

            // Khi sinh sản ngay trong tick bắt mồi, năng lượng cha bị chia đôi và con nhận đúng mức năng lượng đó.
            bool caught = agent.Energy > previous
                || (birthEnergies is not null && birthEnergies.Contains(agent.Energy) && 2 * agent.Energy > previous);
            if (caught)
            {
                Count++;
                _recent.Add((agent.Position, snapshot.Tick));
            }
        }

        // Bỏ hiệu ứng đã mờ hẳn (tuổi >= EffectTicks) để không giữ vòng tròn vô hình.
        _recent.RemoveAll(entry => snapshot.Tick - entry.Tick >= EffectTicks);
        _previousEnergies = currentEnergies;
    }
}
