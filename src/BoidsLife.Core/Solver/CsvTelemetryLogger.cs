using System.Globalization;
using System.Text;

namespace BoidsLife.Core.Solver;

/// <summary>Observer ghi số liệu quần thể theo thời gian để xuất ra CSV.</summary>
public sealed class CsvTelemetryLogger : ISimulationObserver
{
    private const int MaxRows = 500_000;

    private readonly int _sampleEveryTicks;
    private readonly List<string> _rows = new();

    public CsvTelemetryLogger(int sampleEveryTicks = 1)
    {
        if (sampleEveryTicks <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sampleEveryTicks), "Chu kỳ lấy mẫu phải dương.");
        }

        _sampleEveryTicks = sampleEveryTicks;
    }

    public int RowCount => _rows.Count;

    public void OnSimulationTick(SimSnapshot snapshot)
    {
        if (snapshot.Tick % _sampleEveryTicks != 0 || _rows.Count >= MaxRows)
        {
            return;
        }

        _rows.Add(string.Join(',',
            snapshot.Tick.ToString(CultureInfo.InvariantCulture),
            snapshot.Time.ToString("0.000", CultureInfo.InvariantCulture),
            snapshot.PreyCount.ToString(CultureInfo.InvariantCulture),
            snapshot.PredatorCount.ToString(CultureInfo.InvariantCulture),
            snapshot.AliveCells.ToString(CultureInfo.InvariantCulture),
            snapshot.AveragePreySpeed.ToString("0.00", CultureInfo.InvariantCulture),
            snapshot.AveragePredatorSpeed.ToString("0.00", CultureInfo.InvariantCulture),
            snapshot.PreyPolarization.ToString("0.000", CultureInfo.InvariantCulture)));
    }

    public void Clear() => _rows.Clear();

    public void WriteTo(string path)
    {
        string? directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var builder = new StringBuilder("tick,time_s,prey,predator,grass_cells,avg_prey_speed_px_s,avg_predator_speed_px_s,prey_polarization\n");
        foreach (string row in _rows)
        {
            builder.Append(row).Append('\n');
        }

        File.WriteAllText(path, builder.ToString(), new UTF8Encoding(false));
    }
}
