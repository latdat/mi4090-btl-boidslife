namespace BoidsLife.Core.Model;

/// <summary>Gốc của cây ngoại lệ nghiệp vụ trong mô phỏng.</summary>
public class SimulationException : Exception
{
    public SimulationException(string message) : base(message)
    {
    }

    public SimulationException(string message, Exception inner) : base(message, inner)
    {
    }
}

/// <summary>Tham số mô phỏng nằm ngoài miền giá trị hợp lệ.</summary>
public sealed class InvalidParameterException : SimulationException
{
    public InvalidParameterException(string parameterName, string message)
        : base($"Tham số '{parameterName}' không hợp lệ: {message}")
    {
        ParameterName = parameterName;
    }

    public string ParameterName { get; }
}

/// <summary>Tệp cấu hình hoặc Preset bị thiếu, sai cú pháp hoặc sai nội dung.</summary>
public sealed class CustomConfigException : SimulationException
{
    public CustomConfigException(string message) : base(message)
    {
    }

    public CustomConfigException(string message, Exception inner) : base(message, inner)
    {
    }
}
