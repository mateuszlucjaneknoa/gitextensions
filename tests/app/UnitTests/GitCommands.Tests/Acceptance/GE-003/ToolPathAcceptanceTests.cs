using System.Runtime.Versioning;
using GitCommands;
using GitCommands.DiffMergeTools;
using GitCommands.Settings;
using GitExtensions.Extensibility.Configurations;
using NSubstitute;

namespace GitCommandsTests.Acceptance.GE003;

/// <summary>
///  GE-003 AC3: tool paths resolve on Linux. Edge cases of the PATH lookup on a real Unix file system,
///  and of the diff and merge tool configuration outside Windows.
/// </summary>
[TestFixture]
public sealed class ToolPathAcceptanceTests
{
    private const string PathVariable = "PATH";
    private const string ToolName = "ge-acceptance-tool";
    private const string UnixReason = "Uses Unix permissions and symbolic links";
    private const string FirstFolder = "/first";
    private const string SecondFolder = "/second";

    private string _root = null!;
    private string? _originalPath;

    [SetUp]
    public void SetUp()
    {
        _root = Path.Join(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
        _originalPath = Environment.GetEnvironmentVariable(PathVariable);
    }

    [TearDown]
    public void TearDown()
    {
        Environment.SetEnvironmentVariable(PathVariable, _originalPath);
        Directory.Delete(_root, recursive: true);
    }

    // AC3: tools are often installed as symbolic links on PATH (for example /usr/bin/code); the link is found.
    [Test]
    [Platform(Exclude = "Win", Reason = UnixReason)]
    [UnsupportedOSPlatform("windows")]
    public void AC3_SymbolicLinkOnPathToAnExecutable_IsFound()
    {
        string target = CreateExecutable(CreateFolder("opt"), ToolName);
        string link = Path.Join(CreateFolder("bin"), ToolName);
        File.CreateSymbolicLink(link, target);
        SetPath(Path.GetDirectoryName(link)!);

        PathUtil.TryFindExecutable(ToolName, out string? fullPath).Should().BeTrue();

        fullPath.Should().Be(link);
    }

    // AC3: a folder on PATH with the tool's name (folders have the execute bit) is not taken for the tool.
    [Test]
    [Platform(Exclude = "Win", Reason = UnixReason)]
    [UnsupportedOSPlatform("windows")]
    public void AC3_FolderNamedLikeTheToolEarlierOnPath_IsSkipped()
    {
        string first = CreateFolder("first");
        Directory.CreateDirectory(Path.Join(first, ToolName));
        string executable = CreateExecutable(CreateFolder("second"), ToolName);
        SetPath(first, Path.GetDirectoryName(executable)!);

        PathUtil.TryFindExecutable(ToolName, out string? fullPath).Should().BeTrue();

        fullPath.Should().Be(executable);
    }

    // AC3: a configured absolute path to an executable is used as it is, without a PATH search.
    [Test]
    [Platform(Exclude = "Win", Reason = UnixReason)]
    [UnsupportedOSPlatform("windows")]
    public void AC3_AbsolutePathToAnExecutable_IsReturned()
    {
        string executable = CreateExecutable(CreateFolder("tools"), ToolName);
        SetPath();

        PathUtil.TryFindExecutable(executable, out string? fullPath).Should().BeTrue();

        fullPath.Should().Be(executable);
    }

    // AC3: an absolute path to a file without the execute bit is not an executable.
    [Test]
    [Platform(Exclude = "Win", Reason = UnixReason)]
    [UnsupportedOSPlatform("windows")]
    public void AC3_AbsolutePathToAFileWithoutExecuteBit_IsNotFound()
    {
        string file = Path.Join(CreateFolder("tools"), ToolName);
        File.WriteAllText(file, "data");
        File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.UserWrite);

        PathUtil.TryFindExecutable(file, out string? fullPath).Should().BeFalse();

        fullPath.Should().BeNull();
    }

    // AC3: an entry that cannot be checked (the code comment says: "An unreadable PATH entry is skipped like a
    // missing executable") must not end the search; the tool in a later folder is still found.
    [Test]
    public void AC3_PathEntryThatCannotBeChecked_IsSkippedAndTheSearchGoesOn()
    {
        IEnvironmentPathsProvider paths = Substitute.For<IEnvironmentPathsProvider>();
        paths.GetEnvironmentValidPaths().Returns([FirstFolder, SecondFolder]);
        string expected = Path.Join(SecondFolder, ToolName);

        bool found = PathUtil.TryFindExecutable(
            ToolName,
            paths,
            Substitute.For<IEnvironmentAbstraction>(),
            isWindows: false,
            path => path.StartsWith(FirstFolder, StringComparison.Ordinal) ? throw new UnauthorizedAccessException() : path == expected,
            out string? fullPath);

        found.Should().BeTrue();
        fullPath.Should().Be(expected);
    }

    // AC3: an unregistered tool that is not on PATH keeps its bare executable name outside Windows (no ".exe"),
    // and its path stays empty, as on master.
    [TestCase(DesktopPlatform.Linux)]
    [TestCase(DesktopPlatform.MacOS)]
    public void AC3_UnregisteredToolNotOnPath_OutsideWindows_HasTheBareNameAndNoPath(DesktopPlatform platform)
    {
        IConfigValueStore settings = Substitute.For<IConfigValueStore>();
        DiffMergeToolConfigurationManager manager = new(() => settings, (_, _) => string.Empty, _ => null, _ => false, platform);

        DiffMergeToolConfiguration config = manager.LoadDiffMergeToolConfig(ToolName, null);

        config.ExeFileName.Should().Be(ToolName);
        config.Path.Should().BeEmpty();
    }

    private string CreateFolder(string name)
    {
        string folder = Path.Join(_root, name);
        Directory.CreateDirectory(folder);
        return folder;
    }

    [UnsupportedOSPlatform("windows")]
    private static string CreateExecutable(string folder, string name)
    {
        string path = Path.Join(folder, name);
        File.WriteAllText(path, "#!/bin/sh\n");
        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        return path;
    }

    private static void SetPath(params string[] folders)
        => Environment.SetEnvironmentVariable(PathVariable, string.Join(Path.PathSeparator, folders));
}
