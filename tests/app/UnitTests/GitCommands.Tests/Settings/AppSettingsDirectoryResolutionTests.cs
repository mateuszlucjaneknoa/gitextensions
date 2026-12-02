using System.Runtime.Versioning;
using GitCommands;
using GitCommands.Settings;

namespace GitCommandsTests.Settings;

/// <summary>
///  GE-003-D1: the folder resolution AppSettings uses outside portable mode. The test hosts are portable, so these
///  tests call the same functions with a scratch home folder instead of the real one.
/// </summary>
[TestFixture]
public sealed class AppSettingsDirectoryResolutionTests
{
    private string _root = null!;

    [SetUp]
    public void SetUp()
    {
        _root = Path.Join(Path.GetTempPath(), "ge-dirs-" + Guid.NewGuid().ToString("N"));
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private string GetFolder(Environment.SpecialFolder folder)
        => folder switch
        {
            Environment.SpecialFolder.UserProfile => Path.Join(_root, "home"),
            Environment.SpecialFolder.ApplicationData => Path.Join(_root, "home", ".config"),
            Environment.SpecialFolder.LocalApplicationData => Path.Join(_root, "home", ".local", "share"),
            _ => throw new ArgumentOutOfRangeException(nameof(folder)),
        };

    [TestCase(DesktopPlatform.Linux)]
    [TestCase(DesktopPlatform.MacOS)]
    [TestCase(DesktopPlatform.Windows)]
    public void Non_portable_folders_should_follow_the_platform_and_be_created(DesktopPlatform platform)
    {
        string settings = AppSettings.ResolveSettingsDirectory(isPortable: false, "unused", platform, GetFolder);
        string localData = AppSettings.ResolveLocalDataDirectory(isPortable: false, "unused", platform, GetFolder);
        string cache = AppSettings.ResolveCacheDirectory(isPortable: false, "unused", platform, GetFolder, _ => null);

        settings.Should().Be(SettingsDirectory.ResolveSettings(platform, GetFolder));
        localData.Should().Be(SettingsDirectory.ResolveLocalData(platform, GetFolder));
        cache.Should().Be(SettingsDirectory.ResolveCache(platform, GetFolder, _ => null));
        Directory.Exists(settings).Should().BeTrue();
        Directory.Exists(localData).Should().BeTrue();
        Directory.Exists(cache).Should().BeTrue();
    }

    [Test]
    public void Non_portable_cache_should_follow_XDG_CACHE_HOME_on_Linux()
    {
        string cacheHome = Path.Join(_root, "xdg-cache");

        string cache = AppSettings.ResolveCacheDirectory(isPortable: false, "unused", DesktopPlatform.Linux, GetFolder, name => name == "XDG_CACHE_HOME" ? cacheHome : null);

        cache.Should().Be(Path.Join(cacheHome, SettingsDirectory.LinuxDirectoryName));
        Directory.Exists(cache).Should().BeTrue();
    }

    [Test]
    public void Portable_folders_should_be_the_application_folder_and_its_Cache_folder()
    {
        string appFolder = Path.Join(_root, "app");
        Directory.CreateDirectory(appFolder);

        AppSettings.ResolveSettingsDirectory(isPortable: true, appFolder, DesktopPlatform.Linux, GetFolder).Should().Be(appFolder);
        AppSettings.ResolveLocalDataDirectory(isPortable: true, appFolder, DesktopPlatform.Linux, GetFolder).Should().Be(appFolder);
        string cache = AppSettings.ResolveCacheDirectory(isPortable: true, appFolder, DesktopPlatform.Linux, GetFolder, _ => null);

        cache.Should().Be(Path.Join(appFolder, "Cache"));
        Directory.Exists(cache).Should().BeTrue();
        Directory.Exists(Path.Join(_root, "home")).Should().BeFalse("a portable installation does not touch the home folder");
    }

    [Test]
    [Platform(Include = "Linux", Reason = "Checks the runtime's XDG mapping on Linux")]
    [SupportedOSPlatform("linux")]
    public void GetFolderPath_should_return_a_folder_that_does_not_exist_yet()
    {
        // On a fresh system ~/.config does not exist; without DoNotVerify .NET returns "" and the settings would go
        // to a relative folder.
        const string variable = "XDG_CONFIG_HOME";
        string missing = Path.Join(_root, "not-created", ".config");
        string? original = Environment.GetEnvironmentVariable(variable);
        try
        {
            Environment.SetEnvironmentVariable(variable, missing);

            AppSettings.GetFolderPath(Environment.SpecialFolder.ApplicationData).Should().Be(missing);
            Directory.Exists(missing).Should().BeFalse();
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, original);
        }
    }
}
