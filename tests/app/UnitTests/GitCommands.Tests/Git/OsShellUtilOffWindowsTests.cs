using GitCommands;
using GitCommands.Settings;

namespace GitCommandsTests.Git;

[TestFixture]
public class OsShellUtilOffWindowsTests
{
    // GE-017 AC3: Open on a file the opener cannot open reports false (xdg-open exits 3/4) instead of throwing, and
    // never falls back to rundll32/OpenAs.
    [TestCase(DesktopPlatform.Linux)]
    [TestCase(DesktopPlatform.MacOS)]
    public async Task RunAsync_OpenerNotInstalled_ReturnsFalseWithoutThrowing(DesktopPlatform platform)
    {
        OsShellUtil.ShellCommand command = OsShellUtil.OpenCommand(platform, "/tmp/file.nothing");
        List<string> started = [];

        bool result = await OsShellUtil.RunAsync(
            command,
            c =>
            {
                started.Add(c.FileName);
                throw new FileNotFoundException(c.FileName);
            },
            TimeSpan.FromMilliseconds(100));

        result.Should().BeFalse();
        started.Should().ContainSingle().Which.Should().NotBe("rundll32.exe").And.NotBe("explorer.exe");
    }

    // GE-017 AC2: OpenWithFileExplorer (14 legacy call sites) starts nothing but the platform opener off Windows.
    [TestCase(DesktopPlatform.Linux, "xdg-open")]
    [TestCase(DesktopPlatform.MacOS, "open")]
    public void OpenFolderCommand_FolderWithSpecialCharacters_IsOneArgumentForTheOpener(DesktopPlatform platform, string opener)
    {
        OsShellUtil.ShellCommand command = OsShellUtil.OpenFolderCommand(platform, "/tmp/a b/#c%d?e");

        command.FileName.Should().Be(opener);
        command.Arguments.Should().Equal("/tmp/a b/#c%d?e");
    }

    [Test]
    public void OpenCommand_Windows_Throws()
    {
        Action act = () => OsShellUtil.OpenCommand(DesktopPlatform.Windows, "x");

        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
