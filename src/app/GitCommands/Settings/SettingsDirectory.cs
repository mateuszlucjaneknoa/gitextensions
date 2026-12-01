namespace GitCommands.Settings;

/// <summary>
///  The kind of desktop platform, which decides where settings, data and caches live.
/// </summary>
public enum DesktopPlatform
{
    /// <summary>Linux and other freedesktop.org (XDG) systems.</summary>
    Linux,

    /// <summary>macOS.</summary>
    MacOS,

    /// <summary>Windows.</summary>
    Windows,
}

/// <summary>
///  Resolves the per-user folders of Git Extensions according to each platform's conventions.
/// </summary>
/// <remarks>
///  <list type="bullet">
///   <item>Linux: settings in <c>$XDG_CONFIG_HOME/gitextensions</c> (default <c>~/.config</c>), data in
///   <c>$XDG_DATA_HOME/gitextensions</c> (default <c>~/.local/share</c>), cache in <c>$XDG_CACHE_HOME/gitextensions</c>
///   (default <c>~/.cache</c>).</item>
///   <item>macOS: settings and data in <c>~/Library/Application Support/GitExtensions</c>, cache in
///   <c>~/Library/Caches/GitExtensions</c>.</item>
///   <item>Windows: settings in <c>%APPDATA%\GitExtensions</c>, data in <c>%LOCALAPPDATA%\GitExtensions</c>,
///   cache in <c>%LOCALAPPDATA%\GitExtensions\Cache</c>.</item>
///  </list>
///  The functions are pure: the folder and environment lookups are passed in.
/// </remarks>
public static class SettingsDirectory
{
    /// <summary>The folder name on Linux (lower case, as XDG applications do).</summary>
    public const string LinuxDirectoryName = "gitextensions";

    /// <summary>The folder name on macOS and Windows.</summary>
    public const string DirectoryName = "GitExtensions";

    private const string XdgCacheHome = "XDG_CACHE_HOME";
    private const string LinuxCacheDirectory = ".cache";
    private const string MacOSLibrary = "Library";
    private const string MacOSApplicationSupport = "Application Support";
    private const string MacOSCaches = "Caches";
    private const string WindowsCacheDirectory = "Cache";

    /// <summary>
    ///  Gets the platform this process runs on.
    /// </summary>
    public static DesktopPlatform Current
        => OperatingSystem.IsWindows() ? DesktopPlatform.Windows
            : OperatingSystem.IsMacOS() ? DesktopPlatform.MacOS
            : DesktopPlatform.Linux;

    /// <summary>
    ///  Returns the folder of the settings file.
    /// </summary>
    public static string ResolveSettings(DesktopPlatform platform, Func<Environment.SpecialFolder, string> getFolder)
    {
        ArgumentNullException.ThrowIfNull(getFolder);
        return platform switch
        {
            // .NET maps ApplicationData to $XDG_CONFIG_HOME, or ~/.config if it is unset or not absolute.
            DesktopPlatform.Linux => Path.Join(getFolder(Environment.SpecialFolder.ApplicationData), LinuxDirectoryName),
            DesktopPlatform.MacOS => GetMacOSApplicationSupport(getFolder),
            _ => Path.Join(getFolder(Environment.SpecialFolder.ApplicationData), DirectoryName),
        };
    }

    /// <summary>
    ///  Returns the folder for local, non-roaming data (user plugins, window positions).
    /// </summary>
    public static string ResolveLocalData(DesktopPlatform platform, Func<Environment.SpecialFolder, string> getFolder)
    {
        ArgumentNullException.ThrowIfNull(getFolder);
        return platform switch
        {
            // .NET maps LocalApplicationData to $XDG_DATA_HOME, or ~/.local/share.
            DesktopPlatform.Linux => Path.Join(getFolder(Environment.SpecialFolder.LocalApplicationData), LinuxDirectoryName),
            DesktopPlatform.MacOS => GetMacOSApplicationSupport(getFolder),
            _ => Path.Join(getFolder(Environment.SpecialFolder.LocalApplicationData), DirectoryName),
        };
    }

    /// <summary>
    ///  Returns the folder for caches that can be deleted at any time (for example avatars).
    /// </summary>
    public static string ResolveCache(DesktopPlatform platform, Func<Environment.SpecialFolder, string> getFolder, Func<string, string?> getEnvironmentVariable)
    {
        ArgumentNullException.ThrowIfNull(getFolder);
        ArgumentNullException.ThrowIfNull(getEnvironmentVariable);
        switch (platform)
        {
            case DesktopPlatform.Linux:
                // The XDG specification says to ignore a relative path.
                string? cacheHome = getEnvironmentVariable(XdgCacheHome);
                if (string.IsNullOrEmpty(cacheHome) || !Path.IsPathRooted(cacheHome))
                {
                    cacheHome = Path.Join(getFolder(Environment.SpecialFolder.UserProfile), LinuxCacheDirectory);
                }

                return Path.Join(cacheHome, LinuxDirectoryName);

            case DesktopPlatform.MacOS:
                return Path.Join(getFolder(Environment.SpecialFolder.UserProfile), MacOSLibrary, MacOSCaches, DirectoryName);

            default:
                return Path.Join(getFolder(Environment.SpecialFolder.LocalApplicationData), DirectoryName, WindowsCacheDirectory);
        }
    }

    // .NET maps ApplicationData to ~/.config on macOS too, so the macOS folder is built from the home folder.
    private static string GetMacOSApplicationSupport(Func<Environment.SpecialFolder, string> getFolder)
        => Path.Join(getFolder(Environment.SpecialFolder.UserProfile), MacOSLibrary, MacOSApplicationSupport, DirectoryName);
}
