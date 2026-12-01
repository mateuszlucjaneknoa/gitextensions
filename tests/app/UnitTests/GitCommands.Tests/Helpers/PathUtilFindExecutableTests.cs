using System.Runtime.Versioning;
using GitCommands;
using NSubstitute;

namespace GitCommandsTests.Helpers;

/// <summary>
///  GE-003 AC3: tools such as git, ssh and merge tools are found on PATH.
/// </summary>
[TestFixture]
public sealed class PathUtilFindExecutableTests
{
    private const string FirstFolder = "/first";
    private const string SecondFolder = "/second";

    private IEnvironmentPathsProvider _paths = null!;
    private IEnvironmentAbstraction _environment = null!;

    [SetUp]
    public void SetUp()
    {
        _paths = Substitute.For<IEnvironmentPathsProvider>();
        _paths.GetEnvironmentValidPaths().Returns([FirstFolder, SecondFolder]);
        _environment = Substitute.For<IEnvironmentAbstraction>();
    }

    [Test]
    public void TryFindExecutable_should_return_the_first_match_on_PATH()
    {
        HashSet<string> files = [Path.Join(SecondFolder, "meld")];

        PathUtil.TryFindExecutable("meld", _paths, _environment, isWindows: false, files.Contains, out string? fullPath).Should().BeTrue();

        fullPath.Should().Be(Path.Join(SecondFolder, "meld"));
    }

    [Test]
    public void TryFindExecutable_should_not_add_extensions_outside_Windows()
    {
        HashSet<string> files = [Path.Join(FirstFolder, "meld.exe")];

        PathUtil.TryFindExecutable("meld", _paths, _environment, isWindows: false, files.Contains, out _).Should().BeFalse();
    }

    [Test]
    public void TryFindExecutable_should_try_PATHEXT_on_Windows()
    {
        _environment.GetEnvironmentVariable("PATHEXT").Returns(".COM;.EXE;.CMD");
        HashSet<string> files = [Path.Join(SecondFolder, "code.cmd")];

        PathUtil.TryFindExecutable("code", _paths, _environment, isWindows: true, files.Contains, out string? fullPath).Should().BeTrue();

        fullPath.Should().Be(Path.Join(SecondFolder, "code.cmd"));
    }

    [Test]
    public void TryFindExecutable_should_use_a_default_PATHEXT_on_Windows()
    {
        HashSet<string> files = [Path.Join(FirstFolder, "git.exe")];

        PathUtil.TryFindExecutable("git", _paths, _environment, isWindows: true, files.Contains, out string? fullPath).Should().BeTrue();

        fullPath.Should().Be(Path.Join(FirstFolder, "git.exe"));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    public void TryFindExecutable_should_return_false_for_an_empty_name(string? name)
    {
        PathUtil.TryFindExecutable(name!, _paths, _environment, isWindows: false, _ => true, out string? fullPath).Should().BeFalse();

        fullPath.Should().BeNull();
    }

    [Test]
    [Platform(Exclude = "Win", Reason = "Checks the Unix execute permission")]
    [UnsupportedOSPlatform("windows")]
    public void TryFindExecutable_should_find_only_files_with_execute_permission_on_the_real_PATH()
    {
        string folder = Path.Join(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        string executable = Path.Join(folder, "ge-test-tool");
        string plainFile = Path.Join(folder, "ge-test-data");
        File.WriteAllText(executable, "#!/bin/sh\n");
        File.WriteAllText(plainFile, "data");
        File.SetUnixFileMode(executable, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        File.SetUnixFileMode(plainFile, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        string? originalPath = Environment.GetEnvironmentVariable("PATH");
        try
        {
            Environment.SetEnvironmentVariable("PATH", folder + Path.PathSeparator + originalPath);

            PathUtil.TryFindExecutable("ge-test-tool", out string? fullPath).Should().BeTrue();
            fullPath.Should().Be(executable);
            PathUtil.TryFindExecutable("ge-test-data", out _).Should().BeFalse();
        }
        finally
        {
            Environment.SetEnvironmentVariable("PATH", originalPath);
            Directory.Delete(folder, recursive: true);
        }
    }

    [Test]
    [Platform(Exclude = "Win", Reason = "git is on PATH on Linux and macOS")]
    public void TryFindExecutable_should_find_git_on_PATH()
    {
        PathUtil.TryFindExecutable("git", out string? fullPath).Should().BeTrue();

        Path.GetFileName(fullPath).Should().Be("git");
    }
}
