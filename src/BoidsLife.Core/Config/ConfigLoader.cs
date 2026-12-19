using System.Text.Json;
using System.Text.Json.Serialization;
using BoidsLife.Core.Model;

namespace BoidsLife.Core.Config;

/// <summary>Cấu hình ngoài của ứng dụng (config.json): đường dẫn và Preset mặc định, không hard-code trong mã.</summary>
public sealed record AppConfig
{
    public string PresetDirectory { get; init; } = "presets";
    public string ExportDirectory { get; init; } = "exports";
    public string DefaultPreset { get; init; } = "02_typical.json";
    public int SampleEveryTicks { get; init; } = 5;
}

/// <summary>Đọc và kiểm tra tệp JSON; mọi lỗi được chuyển thành <see cref="CustomConfigException"/> có thông điệp rõ ràng.</summary>
public static class ConfigLoader
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static AppConfig LoadAppConfig(string path) => Parse<AppConfig>(ReadFile(path), path);

    public static Scenario LoadScenario(string path)
    {
        Scenario scenario = Parse<Scenario>(ReadFile(path), path);
        ValidateScenario(scenario, path);
        return scenario;
    }

    public static Scenario ParseScenario(string json)
    {
        Scenario scenario = Parse<Scenario>(json, "<chuỗi JSON>");
        ValidateScenario(scenario, "<chuỗi JSON>");
        return scenario;
    }

    public static string ToJson(Scenario scenario) => JsonSerializer.Serialize(scenario, Options);

    private static string ReadFile(string path)
    {
        try
        {
            return File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new CustomConfigException($"Không đọc được tệp '{path}': {ex.Message}", ex);
        }
    }

    private static T Parse<T>(string json, string source)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(json, Options)
                ?? throw new CustomConfigException($"Tệp '{source}' rỗng.");
        }
        catch (JsonException ex)
        {
            throw new CustomConfigException($"Sai cú pháp JSON trong '{source}': {ex.Message}", ex);
        }
    }

    private static void ValidateScenario(Scenario scenario, string source)
    {
        try
        {
            scenario.Validate();
        }
        catch (InvalidParameterException ex)
        {
            throw new CustomConfigException($"Preset '{source}' có giá trị ngoài miền: {ex.Message}", ex);
        }
    }
}
