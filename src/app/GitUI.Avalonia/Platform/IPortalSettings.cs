namespace GitUI.Avalonia.Platform;

/// <summary>
///  The part of the freedesktop settings portal (<c>org.freedesktop.portal.Settings</c>) the app uses:
///  <c>ReadOne</c> and the <c>SettingChanged</c> signal. Values are <see cref="bool"/>, <see cref="uint"/>,
///  <see cref="int"/>, <see cref="double"/> or <see cref="string"/>.
/// </summary>
public interface IPortalSettings : IAsyncDisposable
{
    /// <summary>Raised on a background thread when a setting changes: namespace, key, new value.</summary>
    event Action<string, string, object?>? SettingChanged;

    /// <summary>Connects and starts listening for changes.</summary>
    Task ConnectAsync(CancellationToken cancellationToken);

    /// <summary>Reads one setting, or returns <see langword="null"/> if the portal does not have it.</summary>
    Task<object?> ReadAsync(string settingNamespace, string key, CancellationToken cancellationToken);
}
