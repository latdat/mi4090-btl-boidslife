using System.Globalization;
using BoidsLife.Core.Model;
using BoidsLife.Core.Solver;

namespace BoidsLife.App;

/// <summary>Hiển thị thông tin tác tử đang được chọn và báo khi tác tử đó chết (Observer).</summary>
internal sealed class WorkbenchInspector : ISimulationObserver
{
    private const string EmptyHint = "Nhấp vào một cá thể trong viewport\nđể xem năng lượng, tốc độ và bộ gen.";

    private AgentKind? _selectedKind;
    private string? _deathNotice;

    public WorkbenchInspector()
    {
        View = new Label { Dock = DockStyle.Fill, Font = Theme.Mono, BackColor = Theme.Cream, Padding = new Padding(8, 4, 8, 4) };
    }

    public Label View { get; }

    public int? SelectedId { get; private set; }

    public void Select(AgentInfo? info)
    {
        SelectedId = info?.Id;
        _selectedKind = info?.Kind;
        _deathNotice = null;
    }

    public void OnSimulationTick(SimSnapshot snapshot)
    {
        if (SelectedId is not int id || _selectedKind is not AgentKind kind)
        {
            return;
        }

        foreach (AgentView agent in snapshot.Agents)
        {
            if (agent.Id == id)
            {
                return;
            }
        }

        _deathNotice = string.Create(CultureInfo.InvariantCulture, $"{SpeciesName(kind)} #{id} đã chết ở tick {snapshot.Tick:N0}.");
        SelectedId = null;
        _selectedKind = null;
    }

    public void Refresh(AgentInfo? info, CanvasRenderer canvas, SimParams parameters)
    {
        if (info is null)
        {
            canvas.SelectAgent(null, 0);
            View.Text = _deathNotice is null ? EmptyHint : $"{_deathNotice}\n{EmptyHint}";
            return;
        }

        bool isPrey = info.Kind == AgentKind.Prey;
        string name = SpeciesName(info.Kind);
        double reproduceEnergy = isPrey ? parameters.PreyReproduceEnergy : parameters.PredatorReproduceEnergy;
        canvas.SelectAgent(info.Id, info.VisionRadius);

        string text = string.Create(CultureInfo.InvariantCulture,
            $"Cá thể         : {name} #{info.Id}\n" +
            $"Vị trí         : ({info.Position.X:0}, {info.Position.Y:0}) px\n" +
            $"Tốc độ         : {info.Speed:0} px/s\n" +
            $"Tốc độ tối đa  : {info.MaxSpeed:0} px/s\n" +
            $"Tầm nhìn       : {info.VisionRadius:0} px\n" +
            $"Năng lượng     : {info.Energy:0.0} J\n" +
            $"Ngưỡng sinh sản: {reproduceEnergy:0} J");

        if (isPrey)
        {
            IReadOnlyList<double> weights = info.Weights;
            // Kẻ săn mồi không dùng Genome.Weights nên chỉ hiện cho con mồi.
            text += "\nGen (hệ số nhân trọng số):\n" + string.Create(CultureInfo.InvariantCulture,
                $" Tách đàn  {weights[Genome.SeparationIndex]:0.00}  Đồng hướng  {weights[Genome.AlignmentIndex]:0.00}\n" +
                $" Hướng tâm {weights[Genome.CohesionIndex]:0.00}  Tìm thức ăn {weights[Genome.SeekIndex]:0.00}");
        }

        View.Text = text;
    }

    private static string SpeciesName(AgentKind kind) => kind == AgentKind.Prey ? "Con mồi" : "Kẻ săn mồi";
}
