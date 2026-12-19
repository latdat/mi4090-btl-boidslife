using System.Globalization;
using BoidsLife.Core.Model;
using BoidsLife.Core.Solver;

namespace BoidsLife.App;

/// <summary>Hiển thị thông tin tác tử đang được chọn.</summary>
internal sealed class WorkbenchInspector
{
    public WorkbenchInspector()
    {
        View = new Label { Dock = DockStyle.Fill, Font = Theme.Mono, BackColor = Theme.Cream, Padding = new Padding(8) };
    }

    public Label View { get; }

    public void Refresh(AgentInfo? info, CanvasRenderer canvas)
    {
        if (info is null)
        {
            canvas.SelectAgent(null, 0);
            View.Text = "Nhấp vào một cá thể trong viewport\nđể xem năng lượng, tốc độ và bộ gen.";
            return;
        }

        IReadOnlyList<double> weights = info.Weights;
        canvas.SelectAgent(info.Id, info.VisionRadius);
        View.Text = string.Create(CultureInfo.InvariantCulture,
            $"ID        : {(info.Kind == AgentKind.Prey ? "Boid" : "Predator")}_#{info.Id}\n" +
            $"Loài      : {(info.Kind == AgentKind.Prey ? "Con mồi" : "Kẻ săn mồi")}\n" +
            $"Vị trí    : ({info.Position.X:0}, {info.Position.Y:0}) px\n" +
            $"Năng lượng: {info.Energy:0.0} J\n" +
            $"Vận tốc   : {info.Speed:0} px/s\n" +
            $"Tối đa    : {info.MaxSpeed:0} px/s\n" +
            $"Tầm nhìn  : {info.VisionRadius:0} px\n" +
            $"Gen (tách/hướng/tâm/mồi):\n" +
            $"  {weights[Genome.SeparationIndex]:0.00} / {weights[Genome.AlignmentIndex]:0.00} / {weights[Genome.CohesionIndex]:0.00} / {weights[Genome.SeekIndex]:0.00}");
    }
}
