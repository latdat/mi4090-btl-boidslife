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

    public void Refresh(AgentInfo? info, CanvasRenderer canvas, SimParams parameters)
    {
        if (info is null)
        {
            canvas.SelectAgent(null, 0);
            View.Text = "Nhấp vào một cá thể trong viewport\nđể xem năng lượng, tốc độ và bộ gen.";
            return;
        }

        bool isPrey = info.Kind == AgentKind.Prey;
        string name = isPrey ? "Con mồi" : "Kẻ săn mồi";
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
}
