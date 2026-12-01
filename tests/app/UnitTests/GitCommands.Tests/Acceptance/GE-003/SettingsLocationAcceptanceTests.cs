using GitCommands;
using GitCommands.Settings;

namespace GitCommandsTests.Acceptance.GE003;

/// <summary>
///  GE-003 AC3: settings resolve on Linux. These tests cover the folders the test host really uses, and how
///  the runtime maps the XDG variables that <see cref="SettingsDirectory"/> relies on.
/// </summary>
[TestFixture]
public sealed class SettingsLocationAcceptanceTests
{
    private const string XdgConfigHome = "XDG_CONFIG_HOME";
    private const string XdgDataHome = "XDG_DATA_HOME";
    private const string RelativeFolder = "relative/folder";
    private const string PortableCacheDirectoryName = "Cache";
    private const string LinuxReason = "Checks how .NET maps the XDG variables on Linux";

    // AC3, test isolation: the test host keeps settings, data and cache in its own output folder,
    // so a test run never reads or writes the user's real settings (~/.config/gitextensions).
    [Test]
    public void AC3_TestHost_ResolvesSettingsDataAndCacheInsideTheTestOutputFolder()
    {
        string testFolder = Path.GetFullPath(AppContext.BaseDirectory);

        AppSettings.IsPortable().Should().BeTrue();
        Path.GetFullPath(AppSettings.SettingsFilePath).Should().StartWith(testFolder);
        Path.GetFullPath(AppSettings.LocalApplicationDataPath.Value!).Should().StartWith(testFolder);
        Path.GetFullPath(AppSettings.CacheDirectoryPath.Value!).Should().StartWith(testFolder);
    }

    // AC3: like the settings and data folders, the cache folder exists once it is resolved, also in a portable installation.
    [Test]
    public void AC3_PortableCacheFolder_WhenResolved_Exists()
    {
        // A Cache folder left in the test output by an earlier run would hide a regression, so remove it while the
        // folder has not been resolved in this process yet. The portable cache is test output, never user data.
        string leftover = Path.Join(AppContext.BaseDirectory, PortableCacheDirectoryName);
        if (!AppSettings.CacheDirectoryPath.IsValueCreated && Directory.Exists(leftover))
        {
            Directory.Delete(leftover, recursive: true);
        }

        string cache = AppSettings.CacheDirectoryPath.Value!;

        Directory.Exists(cache).Should().BeTrue();
    }

    // AC3: a relative XDG_CONFIG_HOME must be ignored (XDG specification), so the settings stay in ~/.config.
    [Test]
    [Platform(Include = "Linux", Reason = LinuxReason)]
    public void AC3_RelativeXdgConfigHome_SettingsFallBackToDotConfig()
    {
        string expected = Path.Join(GetFolder(Environment.SpecialFolder.UserProfile), ".config", SettingsDirectory.LinuxDirectoryName);

        string resolved = WithVariable(XdgConfigHome, RelativeFolder, () => SettingsDirectory.ResolveSettings(DesktopPlatform.Linux, GetFolder));

        resolved.Should().Be(expected);
    }

    // AC3: local data (user plugins, window positions) follows XDG_DATA_HOME.
    [Test]
    [Platform(Include = "Linux", Reason = LinuxReason)]
    public void AC3_AbsoluteXdgDataHome_LocalDataFollowsIt()
    {
        string dataHome = Path.Join(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        string resolved = WithVariable(XdgDataHome, dataHome, () => SettingsDirectory.ResolveLocalData(DesktopPlatform.Linux, GetFolder));

        resolved.Should().Be(Path.Join(dataHome, SettingsDirectory.LinuxDirectoryName));
    }

    // AC3: with no XDG variables set, local data goes to ~/.local/share.
    [Test]
    [Platform(Include = "Linux", Reason = LinuxReason)]
    public void AC3_UnsetXdgDataHome_LocalDataGoesToDotLocalShare()
    {
        string expected = Path.Join(GetFolder(Environment.SpecialFolder.UserProfile), ".local", "share", SettingsDirectory.LinuxDirectoryName);

        string resolved = WithVariable(XdgDataHome, null, () => SettingsDirectory.ResolveLocalData(DesktopPlatform.Linux, GetFolder));

        resolved.Should().Be(expected);
    }

    // The same lookup as AppSettings: DoNotVerify, because the folders may not exist yet.
    private static string GetFolder(Environment.SpecialFolder folder)
        => Environment.GetFolderPath(folder, Environment.SpecialFolderOption.DoNotVerify);

    private static string WithVariable(string variable, string? value, Func<string> action)
    {
        string? original = Environment.GetEnvironmentVariable(variable);
        try
        {
            Environment.SetEnvironmentVariable(variable, value);
            return action();
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, original);
        }
    }
}
