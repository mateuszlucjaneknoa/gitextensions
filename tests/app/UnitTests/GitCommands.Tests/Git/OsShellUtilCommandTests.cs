using GitCommands;
using GitCommands.Settings;

namespace GitCommandsTests.Git;

[TestFixture]
public class OsShellUtilCommandTests
{
    private static readonly TimeSpan ShortTimeout = TimeSpan.FromMilliseconds(100);

    private sealed class FakeProcess(Task wait, int exitCode = 0) : OsShellUtil.IShellProcess
    {
        public int ExitCode => exitCode;

        public bool Disposed { get; private set; }

        public CancellationToken WaitToken { get; private set; }

        public Task WaitForExitAsync(CancellationToken cancellationToken)
        {
            WaitToken = cancellationToken;
            return wait.WaitAsync(cancellationToken);
        }

        public void Dispose() => Disposed = true;
    }

    [TestCase(DesktopPlatform.Linux, "xdg-open")]
    [TestCase(DesktopPlatform.MacOS, "open")]
    public void Off_Windows_no_command_starts_explorer_or_rundll32(DesktopPlatform platform, string expected)
    {
        OsShellUtil.ShellCommand[] commands =
        [
            OsShellUtil.RevealCommand(platform, "/home/u/repo/file.txt"),
            OsShellUtil.OpenFolderCommand(platform, "/home/u/repo"),
            OsShellUtil.OpenCommand(platform, "/home/u/repo/file.txt"),
        ];

        foreach (OsShellUtil.ShellCommand command in commands)
        {
            command.FileName.Should().Be(expected);
            command.ChecksExitCode.Should().BeTrue();
        }
    }

    [Test]
    public void Windows_commands_use_explorer_and_ignore_exit_code()
    {
        OsShellUtil.ShellCommand reveal = OsShellUtil.RevealCommand(DesktopPlatform.Windows, @"C:\a b\f.txt");
        reveal.FileName.Should().Be("explorer.exe");
        reveal.RawArguments.Should().Be(@"/select, ""C:\a b\f.txt""");
        reveal.ChecksExitCode.Should().BeFalse();
        OsShellUtil.OpenFolderCommand(DesktopPlatform.Windows, @"C:\a").ChecksExitCode.Should().BeFalse();
    }

    [Test]
    public void Reveal_on_Linux_opens_the_parent_folder_and_on_macOS_uses_open_R()
    {
        OsShellUtil.RevealCommand(DesktopPlatform.Linux, "/home/u/repo/file.txt").Arguments.Should().Equal("/home/u/repo");
        OsShellUtil.RevealCommand(DesktopPlatform.MacOS, "/Users/u/repo/file.txt").Arguments.Should().Equal("-R", "/Users/u/repo/file.txt");
    }

    [TestCase("/tmp/with space/f.txt")]
    [TestCase("/tmp/qu\"ote/f.txt")]
    [TestCase("/tmp/back\\slash/f.txt")]
    [TestCase("/tmp/zażółć/gęślą.txt")]
    public void Paths_are_passed_as_one_unmangled_argument(string path)
    {
        OsShellUtil.OpenCommand(DesktopPlatform.Linux, path).Arguments.Should().Equal(path);
        OsShellUtil.OpenCommand(DesktopPlatform.MacOS, path).Arguments.Should().Equal(path);
        OsShellUtil.RevealCommand(DesktopPlatform.MacOS, path).Arguments.Should().Equal("-R", path);
    }

    [Test]
    public void Relative_path_never_reaches_the_opener_starting_with_a_dash()
    {
        OsShellUtil.OpenCommand(DesktopPlatform.Linux, "-rf").Arguments.Single().Should().StartWith("/");
    }

    [Test]
    public void OpenAs_starts_nothing_off_Windows()
    {
        OsShellUtil.OpenAs(DesktopPlatform.Linux, "/tmp/f.txt").Should().BeFalse();
        OsShellUtil.OpenAs(DesktopPlatform.MacOS, "/tmp/f.txt").Should().BeFalse();
    }

    [TestCase(0, true)]
    [TestCase(3, false)]
    [TestCase(4, false)]
    [TestCase(1, false)]
    public async Task RunAsync_maps_the_exit_code(int exitCode, bool expected)
    {
        OsShellUtil.ShellCommand command = OsShellUtil.OpenCommand(DesktopPlatform.Linux, "/tmp/f.txt");
        FakeProcess process = new(Task.CompletedTask, exitCode);

        bool result = await OsShellUtil.RunAsync(command, _ => process, ShortTimeout);

        result.Should().Be(expected);
        process.Disposed.Should().BeTrue();
    }

    [Test]
    public async Task RunAsync_counts_a_process_that_does_not_exit_as_success_and_leaves_it_alone()
    {
        OsShellUtil.ShellCommand command = OsShellUtil.OpenCommand(DesktopPlatform.Linux, "/tmp/f.txt");
        TaskCompletionSource never = new();
        FakeProcess process = new(never.Task);

        bool result = await OsShellUtil.RunAsync(command, _ => process, ShortTimeout);

        // IShellProcess has no Kill and the starter takes no token, so "never killed" holds by construction and cannot
        // be asserted. What is checked: the wait was abandoned by its timeout token alone, and the handle was released.
        result.Should().BeTrue();
        process.WaitToken.IsCancellationRequested.Should().BeTrue();
        process.Disposed.Should().BeTrue();
    }

    [Test]
    public async Task RunAsync_returns_false_when_start_throws()
    {
        OsShellUtil.ShellCommand command = OsShellUtil.OpenCommand(DesktopPlatform.MacOS, "/tmp/f.txt");

        bool result = await OsShellUtil.RunAsync(command, _ => throw new System.ComponentModel.Win32Exception("no opener"), ShortTimeout);

        result.Should().BeFalse();
    }
}
