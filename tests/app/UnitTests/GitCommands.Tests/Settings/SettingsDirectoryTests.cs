using GitCommands.Settings;

namespace GitCommandsTests.Settings;

[TestFixture]
public sealed class SettingsDirectoryTests
{
    private const string Home = "/home/user";
    private const string ConfigHome = "/home/user/.config";
    private const string DataHome = "/home/user/.local/share";
    private const string AppData = @"C:\Users\user\AppData\Roaming";
    private const string LocalAppData = @"C:\Users\user\AppData\Local";

    private static string GetFolder(Environment.SpecialFolder folder)
        => folder switch
        {
            Environment.SpecialFolder.UserProfile => Home,
            Environment.SpecialFolder.ApplicationData => ConfigHome,
            Environment.SpecialFolder.LocalApplicationData => DataHome,
            _ => throw new ArgumentOutOfRangeException(nameof(folder)),
        };

    private static string GetWindowsFolder(Environment.SpecialFolder folder)
        => folder switch
        {
            Environment.SpecialFolder.ApplicationData => AppData,
            Environment.SpecialFolder.LocalApplicationData => LocalAppData,
            _ => throw new ArgumentOutOfRangeException(nameof(folder)),
        };

    [Test]
    public void ResolveSettings_on_Linux_should_use_the_XDG_config_folder()
    {
        SettingsDirectory.ResolveSettings(DesktopPlatform.Linux, GetFolder).Should().Be(Path.Join(ConfigHome, "gitextensions"));
    }

    [Test]
    public void ResolveLocalData_on_Linux_should_use_the_XDG_data_folder()
    {
        SettingsDirectory.ResolveLocalData(DesktopPlatform.Linux, GetFolder).Should().Be(Path.Join(DataHome, "gitextensions"));
    }

    [Test]
    public void ResolveSettings_and_ResolveLocalData_on_macOS_should_use_Application_Support()
    {
        string expected = Path.Join(Home, "Library", "Application Support", "GitExtensions");

        SettingsDirectory.ResolveSettings(DesktopPlatform.MacOS, GetFolder).Should().Be(expected);
        SettingsDirectory.ResolveLocalData(DesktopPlatform.MacOS, GetFolder).Should().Be(expected);
    }

    [Test]
    public void ResolveSettings_and_ResolveLocalData_on_Windows_should_use_AppData()
    {
        SettingsDirectory.ResolveSettings(DesktopPlatform.Windows, GetWindowsFolder).Should().Be(Path.Join(AppData, "GitExtensions"));
        SettingsDirectory.ResolveLocalData(DesktopPlatform.Windows, GetWindowsFolder).Should().Be(Path.Join(LocalAppData, "GitExtensions"));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("relative/cache")]
    public void ResolveCache_on_Linux_should_default_to_dot_cache_when_XDG_CACHE_HOME_is_unset_or_relative(string? cacheHome)
    {
        SettingsDirectory.ResolveCache(DesktopPlatform.Linux, GetFolder, _ => cacheHome)
            .Should().Be(Path.Join(Home, ".cache", "gitextensions"));
    }

    [Test]
    public void ResolveCache_on_Linux_should_use_XDG_CACHE_HOME()
    {
        SettingsDirectory.ResolveCache(DesktopPlatform.Linux, GetFolder, name => name == "XDG_CACHE_HOME" ? "/var/cache/user" : null)
            .Should().Be(Path.Join("/var/cache/user", "gitextensions"));
    }

    [Test]
    public void ResolveCache_on_macOS_should_use_Library_Caches()
    {
        SettingsDirectory.ResolveCache(DesktopPlatform.MacOS, GetFolder, _ => null)
            .Should().Be(Path.Join(Home, "Library", "Caches", "GitExtensions"));
    }

    [Test]
    public void ResolveCache_on_Windows_should_use_LocalAppData()
    {
        SettingsDirectory.ResolveCache(DesktopPlatform.Windows, GetWindowsFolder, _ => null)
            .Should().Be(Path.Join(LocalAppData, "GitExtensions", "Cache"));
    }

    [Test]
    [Platform(Include = "Linux", Reason = "Checks that .NET maps the XDG variable on Linux")]
    public void ResolveSettings_on_Linux_should_follow_XDG_CONFIG_HOME_through_the_runtime()
    {
        const string variable = "XDG_CONFIG_HOME";
        string? original = Environment.GetEnvironmentVariable(variable);
        string configHome = Path.Join(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            Environment.SetEnvironmentVariable(variable, configHome);

            // The folder does not exist yet, as on a fresh system: DoNotVerify keeps .NET from returning "".
            SettingsDirectory.ResolveSettings(DesktopPlatform.Linux, folder => Environment.GetFolderPath(folder, Environment.SpecialFolderOption.DoNotVerify))
                .Should().Be(Path.Join(configHome, "gitextensions"));
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, original);
        }
    }

    [Test]
    public void Current_should_match_the_running_platform()
    {
        DesktopPlatform expected = OperatingSystem.IsWindows() ? DesktopPlatform.Windows
            : OperatingSystem.IsMacOS() ? DesktopPlatform.MacOS
            : DesktopPlatform.Linux;

        SettingsDirectory.Current.Should().Be(expected);
    }
}
