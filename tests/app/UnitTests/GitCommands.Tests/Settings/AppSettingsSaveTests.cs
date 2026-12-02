using GitCommands;
using GitCommands.Settings;

namespace GitCommandsTests.Settings;

/// <summary>
///  GE-003 AC3: settings are saved and read back on every platform. The settings mutex name used to contain the
///  file path, which throws on Linux and macOS, and the error was swallowed, so nothing was ever saved there.
/// </summary>
[TestFixture]
public sealed class AppSettingsSaveTests
{
    private const string SettingName = "GE003.SaveRoundTrip";

    [TearDown]
    public void TearDown()
    {
        AppSettings.SettingsContainer.SetString(SettingName, null);
        AppSettings.SaveSettings();
    }

    [TestCase("/home/user/.config/gitextensions/GitExtensions.settings")]
    [TestCase(@"C:\Users\user\AppData\Roaming\GitExtensions\GitExtensions.settings")]
    public void GetSettingsMutexName_should_have_no_path_separator_after_the_prefix(string path)
    {
        string name = AppSettings.GetSettingsMutexName(path);

        name.Should().StartWith(@"Global\GitExtensions-settings-");
        name[@"Global\".Length..].Should().NotContainAny("/", @"\");
    }

    [Test]
    public void GetSettingsMutexName_should_be_stable_per_path_and_differ_between_paths()
    {
        AppSettings.GetSettingsMutexName("/a/GitExtensions.settings").Should().Be(AppSettings.GetSettingsMutexName("/a/GitExtensions.settings"));
        AppSettings.GetSettingsMutexName("/a/GitExtensions.settings").Should().NotBe(AppSettings.GetSettingsMutexName("/b/GitExtensions.settings"));
    }

    [Test]
    public void GetSettingsMutexName_should_create_a_mutex_on_this_platform()
    {
        string name = AppSettings.GetSettingsMutexName(Path.Join(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "GitExtensions.settings"));

        using Mutex mutex = new(initiallyOwned: false, name);
        mutex.WaitOne(TimeSpan.FromSeconds(5)).Should().BeTrue();
        mutex.ReleaseMutex();
    }

    [Test]
    public void SaveSettings_should_write_a_value_that_a_fresh_cache_reads_back()
    {
        string value = Guid.NewGuid().ToString("N");
        AppSettings.SetString(SettingName, value);

        AppSettings.SaveSettings();

        using GitExtSettingsCache freshCache = new(AppSettings.SettingsFilePath, autoSave: false);
        freshCache.TryGetValue(SettingName, out string? readBack).Should().BeTrue();
        readBack.Should().Be(value);
    }
}
