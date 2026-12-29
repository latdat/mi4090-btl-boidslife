using BoidsLife.Core.Config;
using BoidsLife.Core.Model;

namespace BoidsLife.App;

internal static class Program
{
    /// <summary>
    /// Chạy bình thường: <c>BoidsLife.exe</c>.
    /// Chụp ảnh tự động: <c>BoidsLife.exe --screenshot out.png [--preset 02_typical.json] [--ticks 1500] [--select prey|predator]</c>.
    /// Đo tải giao diện: <c>BoidsLife.exe --stress-log frames.csv [--preset 03_stress.json] [--speed 10] [--seconds 20]</c>.
    /// </summary>
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        string baseDirectory = AppContext.BaseDirectory;
        try
        {
            AppConfig config = ConfigLoader.LoadAppConfig(Path.Combine(baseDirectory, "config.json"));
            if (config.SampleEveryTicks <= 0)
            {
                throw new CustomConfigException(
                    $"config.json: SampleEveryTicks = {config.SampleEveryTicks} không hợp lệ, phải là số nguyên dương.");
            }

            string? screenshotPath = ReadOption(args, "--screenshot");
            string? stressLogPath = ReadOption(args, "--stress-log");
            using var form = new WorkbenchForm(config, baseDirectory, ReadOption(args, "--preset"));
            if (stressLogPath is not null)
            {
                return RunStressLog(form, stressLogPath, args);
            }

            if (screenshotPath is null)
            {
                Application.Run(form);
                return 0;
            }

            return CaptureScreenshot(form, screenshotPath, args);
        }
        catch (Exception ex) when (ex is SimulationException or IOException or UnauthorizedAccessException or FormatException or OverflowException)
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

    private static int RunStressLog(WorkbenchForm form, string path, string[] args)
    {
        int speed = int.Parse(ReadOption(args, "--speed") ?? "10", System.Globalization.CultureInfo.InvariantCulture);
        int seconds = int.Parse(ReadOption(args, "--seconds") ?? "20", System.Globalization.CultureInfo.InvariantCulture);
        form.StartFrameLog(speed);
        using var stop = new System.Windows.Forms.Timer { Interval = seconds * 1000 };
        stop.Tick += (_, _) => form.Close();
        stop.Start();
        Application.Run(form);
        WorkbenchExportActions.EnsureDirectory(path);
        File.WriteAllLines(path, form.FrameLog);
        Console.WriteLine($"Đã ghi {form.FrameLog.Count - 1} khung hình: {Path.GetFullPath(path)}");
        return 0;
    }

    private static string? ReadOption(string[] args, string name)
    {
        int index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}
