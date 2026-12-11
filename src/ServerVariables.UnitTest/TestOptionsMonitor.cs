using Microsoft.Extensions.Options;

namespace ServerVariables.UnitTest;

/// <summary>An options monitor whose value a test can change, as a reloaded appsettings.json would.</summary>
public class TestOptionsMonitor<T>(T value) : IOptionsMonitor<T>
{
    public T CurrentValue { get; set; } = value;

    public T Get(string? name) => CurrentValue;

    public IDisposable? OnChange(Action<T, string?> listener) => null;
}
