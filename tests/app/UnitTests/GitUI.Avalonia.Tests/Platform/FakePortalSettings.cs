using GitUI.Avalonia.Platform;

namespace GitUI.AvaloniaTests.Platform;

/// <summary>An in-memory settings portal: values by namespace and key, a switchable connect behaviour and change raising.</summary>
internal sealed class FakePortalSettings : IPortalSettings
{
    private readonly Dictionary<(string Namespace, string Key), object?> _values = [];

    public event Action<string, string, object?>? SettingChanged;

    public Func<CancellationToken, Task> Connect { get; set; } = _ => Task.CompletedTask;

    public bool Disposed { get; private set; }

    public FakePortalSettings With(string settingNamespace, string key, object? value)
    {
        _values[(settingNamespace, key)] = value;
        return this;
    }

    public void Raise(string settingNamespace, string key, object? value)
    {
        _values[(settingNamespace, key)] = value;
        SettingChanged?.Invoke(settingNamespace, key, value);
    }

    public Task ConnectAsync(CancellationToken cancellationToken) => Connect(cancellationToken);

    public Task<object?> ReadAsync(string settingNamespace, string key, CancellationToken cancellationToken)
        => Task.FromResult(_values.GetValueOrDefault((settingNamespace, key)));

    public ValueTask DisposeAsync()
    {
        Disposed = true;
        return ValueTask.CompletedTask;
    }
}
