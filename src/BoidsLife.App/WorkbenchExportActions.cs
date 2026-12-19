using BoidsLife.Core.Solver;

namespace BoidsLife.App;

/// <summary>Các thao tác xuất dữ liệu của Workbench.</summary>
internal sealed class WorkbenchExportActions
{
    private readonly Form _owner;
    private readonly SimulationController _controller;
    private readonly CanvasRenderer _canvas;
    private readonly string _exportDirectory;

    public WorkbenchExportActions(Form owner, SimulationController controller, CanvasRenderer canvas, string exportDirectory)
    {
        _owner = owner;
        _controller = controller;
        _canvas = canvas;
        _exportDirectory = exportDirectory;
    }

    public void ExportCsv()
    {
        string path = Path.Combine(_exportDirectory, $"telemetry-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
        _controller.ExportCsv(path);
        MessageBox.Show(_owner, $"Đã xuất số liệu:\n{path}", "Xuất CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    public void SavePngSnapshot()
    {
        string path = Path.Combine(_exportDirectory, $"viewport-{DateTime.Now:yyyyMMdd-HHmmss}.png");
        using var bitmap = new Bitmap(_canvas.Width, _canvas.Height);
        _canvas.DrawToBitmap(bitmap, new Rectangle(Point.Empty, _canvas.Size));
        EnsureDirectory(path);
        bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        MessageBox.Show(_owner, $"Đã lưu ảnh:\n{path}", "Chụp PNG", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    public static void EnsureDirectory(string filePath)
    {
        string? directory = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }
}
