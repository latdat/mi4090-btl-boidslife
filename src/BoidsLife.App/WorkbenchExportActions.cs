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
        RunExport(path, "Lưu số liệu", $"Đã lưu số liệu:\n{path}", () => _controller.ExportCsv(path));
    }

    public void SavePngSnapshot()
    {
        string path = Path.Combine(_exportDirectory, $"viewport-{DateTime.Now:yyyyMMdd-HHmmss}.png");
        RunExport(path, "Lưu ảnh", $"Đã lưu ảnh:\n{path}", () =>
        {
            using var bitmap = new Bitmap(_canvas.Width, _canvas.Height);
            _canvas.DrawToBitmap(bitmap, new Rectangle(Point.Empty, _canvas.Size));
            EnsureDirectory(path);
            bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        });
    }

    private void RunExport(string path, string caption, string successMessage, Action write)
    {
        try
        {
            write();
            MessageBox.Show(_owner, successMessage, caption, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        // GDI+ báo lỗi lưu ảnh bằng ExternalException thay vì IOException.
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.ExternalException)
        {
            MessageBox.Show(_owner, $"Không ghi được tệp:\n{path}\n\n{ex.Message}", caption, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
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
