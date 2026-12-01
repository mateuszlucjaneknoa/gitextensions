using GitCommands.Settings;

namespace GitUI.Avalonia.Platform;

/// <summary>
///  The one platform seam of the Avalonia front end: the operating system and, on Linux, whether the desktop is
///  KDE Plasma. Everything that follows a platform convention takes it as a parameter, so tests can check the
///  macOS and KDE behaviour on any machine.
/// </summary>
/// <param name="Platform">The operating system.</param>
/// <param name="IsKde">Whether the Linux desktop is KDE Plasma (<c>XDG_CURRENT_DESKTOP</c> contains <c>KDE</c>).</param>
public sealed record DesktopEnvironment(DesktopPlatform Platform, bool IsKde = false)
{
    private const string CurrentDesktopVariable = "XDG_CURRENT_DESKTOP";
    private const string KdeDesktop = "KDE";

    /// <summary>Gets the environment the app runs in.</summary>
    public static DesktopEnvironment Current { get; } = Detect(SettingsDirectory.Current, Environment.GetEnvironmentVariable);

    /// <summary>Gets whether this is macOS.</summary>
    public bool IsMacOS => Platform == DesktopPlatform.MacOS;

    /// <summary>Gets whether this is Linux (any desktop).</summary>
    public bool IsLinux => Platform == DesktopPlatform.Linux;

    /// <summary>Gets whether menus, buttons and labels show access keys (macOS has none, D23).</summary>
    public bool ShowsAccessKeys => !IsMacOS;

    /// <summary>Detects the environment from <paramref name="platform"/> and the environment variables.</summary>
    public static DesktopEnvironment Detect(DesktopPlatform platform, Func<string, string?> getEnvironmentVariable)
    {
        ArgumentNullException.ThrowIfNull(getEnvironmentVariable);
        bool isKde = platform == DesktopPlatform.Linux
            && (getEnvironmentVariable(CurrentDesktopVariable) ?? string.Empty)
                .Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Contains(KdeDesktop, StringComparer.OrdinalIgnoreCase);
        return new DesktopEnvironment(platform, isKde);
    }
}
