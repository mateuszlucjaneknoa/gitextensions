using GitCommands.Remotes;
using GitCommands.Settings;
using GitExtensions.Extensibility.Git;
using NSubstitute;

namespace GitCommandsTests.Acceptance.GE019;

/// <summary>
///  GE-019 AC1: PuTTY and telemetry are gone from the core libraries. Existing configuration that still holds the old
///  keys must keep working, and the removed remote key must be neither read nor written.
/// </summary>
[TestFixture]
public sealed class RemovedPuttyAndTelemetryAcceptanceTests
{
    private const string PuttyKeyName = "puttykeyfile";
    private const string RemoteName = "origin";
    private const string RemoteUrl = "https://example.org/repo.git";
    private const string KeptSettingName = "GE019.KeptSetting";
    private const string KeptSettingValue = "kept";

    private IGitModule _module = null!;
    private ConfigFileRemoteSettingsManager _manager = null!;

    [SetUp]
    public void SetUp()
    {
        _module = Substitute.For<IGitModule>();
        _manager = new ConfigFileRemoteSettingsManager(() => _module);
    }

    // AC1: a config that still has remote.<name>.puttykeyfile loads, and the key is not queried.
    [Test]
    public void AC1_LoadRemotes_ConfigHasPuttyKeyFile_LoadsRemoteAndNeverReadsTheKey()
    {
        _module.GetRemoteNames().Returns([RemoteName]);
        _module.GetSetting($"remote.{RemoteName}.url").Returns(RemoteUrl);
        _module.GetSetting($"remote.{RemoteName}.{PuttyKeyName}").Returns("/old/key.ppk");

        IEnumerable<ConfigFileRemote> remotes = _manager.LoadRemotes(loadDisabled: false);

        remotes.Should().ContainSingle().Which.Url.Should().Be(RemoteUrl);
        _module.DidNotReceive().GetSetting(Arg.Is<string>(key => key.Contains(PuttyKeyName, StringComparison.OrdinalIgnoreCase)));
    }

    // AC1: saving a remote neither reads, writes nor removes the old key (an existing value stays as it is).
    [TestCase(false)]
    [TestCase(true)]
    public void AC1_SaveRemote_ExistingRemoteWithPuttyKeyFile_DoesNotTouchTheKey(bool newRemote)
    {
        ConfigFileRemote? existing = newRemote ? null : new() { Name = RemoteName, Url = RemoteUrl };
        _module.GetSetting($"remote.{RemoteName}.{PuttyKeyName}").Returns("/old/key.ppk");

        _manager.SaveRemote(existing, RemoteName, RemoteUrl, "https://example.org/push.git", "red", "pre");

        _module.DidNotReceive().GetSetting(Arg.Is<string>(key => key.Contains(PuttyKeyName, StringComparison.OrdinalIgnoreCase)));
        _module.DidNotReceive().SetSetting(Arg.Is<string>(key => key.Contains(PuttyKeyName, StringComparison.OrdinalIgnoreCase)), Arg.Any<string>(), Arg.Any<bool>());
        _module.DidNotReceive().UnsetSetting(Arg.Is<string>(key => key.Contains(PuttyKeyName, StringComparison.OrdinalIgnoreCase)));
    }

    // AC1: a settings file that still has the old PuTTY and telemetry keys loads, and its other values are read.
    [Test]
    public void AC1_SettingsFile_HasOldPuttyAndTelemetryKeys_LoadsAndKeepsOtherValues()
    {
        string folder = Directory.CreateTempSubdirectory().FullName;
        try
        {
            string path = Path.Join(folder, "GitExtensions.settings");
            File.WriteAllText(path, $"""
                <?xml version="1.0" encoding="utf-8"?>
                <dictionary>
                  <item><key><string>plink</string></key><value><string>/old/plink</string></value></item>
                  <item><key><string>puttygen</string></key><value><string>/old/puttygen</string></value></item>
                  <item><key><string>pageant</string></key><value><string>/old/pageant</string></value></item>
                  <item><key><string>autostartpageant</string></key><value><string>True</string></value></item>
                  <item><key><string>TelemetryEnabled</string></key><value><string>True</string></value></item>
                  <item><key><string>{KeptSettingName}</string></key><value><string>{KeptSettingValue}</string></value></item>
                </dictionary>
                """);

            using GitExtSettingsCache cache = new(path, autoSave: false);

            cache.TryGetValue(KeptSettingName, out string? value).Should().BeTrue();
            value.Should().Be(KeptSettingValue);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
