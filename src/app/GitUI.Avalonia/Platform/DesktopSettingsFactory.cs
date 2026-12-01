namespace GitUI.Avalonia.Platform;

/// <summary>Creates the desktop settings reader for an environment.</summary>
public static class DesktopSettingsFactory
{
    /// <summary>
    ///  Linux reads the settings portal; macOS and Windows get contrast from Avalonia itself
    ///  (<c>PlatformColorValues.ContrastPreference</c>). macOS scroll bars hide until used, as with the system's
    ///  default "Show scroll bars: automatically" (design sheets §7.5; the setting itself is not read yet).
    /// </summary>
    public static IDesktopSettings Create(DesktopEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        return environment.IsLinux
            ? new PortalDesktopSettings(new DBusPortalSettings(), PortalDesktopSettings.DefaultTimeout)
            : new StaticDesktopSettings(DefaultsFor(environment));
    }

    /// <summary>Returns the preferences used on a platform before (or without) reading the desktop.</summary>
    public static DesktopPreferences DefaultsFor(DesktopEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        return environment.IsMacOS ? DesktopPreferences.Default with { OverlayScrollBars = true } : DesktopPreferences.Default;
    }
}
