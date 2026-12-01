namespace GitUI.Avalonia.Platform;

/// <summary>Creates the desktop settings reader for an environment.</summary>
public static class DesktopSettingsFactory
{
    /// <summary>
    ///  Linux reads the settings portal; macOS and Windows get contrast from Avalonia itself
    ///  (<c>PlatformColorValues.ContrastPreference</c>) and need nothing more here.
    /// </summary>
    public static IDesktopSettings Create(DesktopEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        return environment.IsLinux
            ? new PortalDesktopSettings(new DBusPortalSettings(), PortalDesktopSettings.DefaultTimeout)
            : new StaticDesktopSettings(DesktopPreferences.Default);
    }
}
