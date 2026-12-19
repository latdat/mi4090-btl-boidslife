using BoidsLife.Core.Config;
using BoidsLife.Core.Model;

namespace BoidsLife.App;

internal static class Program
{
    /// <summary>
    /// Chạy bình thường: <c>BoidsLife.exe</c>.
    /// Chụp ảnh tự động: <c>BoidsLife.exe --screenshot out.png [--preset 02_typical.json] [--ticks 1500] [--select prey|predator]</c>.
    /// </summary>
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        string baseDirectory = AppContext.BaseDirectory;
        try
        {
            AppConfig config = ConfigLoader.LoadAppConfig(Path.Combine(baseDirectory, "config.json"));
            string? screenshotPath = ReadOption(args, "--screenshot");
            using var form = new WorkbenchForm(config, baseDirectory, ReadOption(args, "--preset"));
            if (screenshotPath is null)
            {
                Application.Run(form);
                return 0;
            }

            return CaptureScreenshot(form, screenshotPath, args);
        }
        catch (SimulationException ex)
        {
            MessageBox.Show(ex.Message, "Không khởi động được", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    private static int CaptureScreenshot(WorkbenchForm form, string path, string[] args)
    {
        int ticks = int.Parse(ReadOption(args, "--ticks") ?? "0", System.Globalization.CultureInfo.InvariantCulture);
        AgentKind? select = ReadOption(args, "--select") switch
        {
            "prey" => AgentKind.Prey,
            "predator" => AgentKind.Predator,
            _ => null,
        };

        form.PreRun(ticks, select);
        form.Show();
        Application.DoEvents();
        form.SaveWindowPng(path);
        Console.WriteLine($"Đã lưu ảnh chụp: {Path.GetFullPath(path)}");
        return 0;
    }

    private static string? ReadOption(string[] args, string name)
    {
        int index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}
