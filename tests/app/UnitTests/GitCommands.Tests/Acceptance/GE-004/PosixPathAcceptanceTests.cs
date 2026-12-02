using CommonTestUtils;
using GitCommands;
using GitCommands.Git;
using GitCommands.UserRepositoryHistory;
using GitExtensions.Extensibility.Git;
using NSubstitute;

namespace GitCommandsTests.Acceptance.GE004;

/// <summary>
///  GE-004 AC3: no test is weakened. Some tests became Windows-only because their data uses Windows paths;
///  these are their POSIX counterparts, so the same behaviour stays covered on Linux and macOS.
/// </summary>
[TestFixture]
[Platform(Exclude = "Win", Reason = "POSIX counterparts of tests that are Windows-only")]
public sealed class PosixPathAcceptanceTests
{
    private const string WorkingFolder = "/home/user/repo";
    private const string ParentRepo = "parentrepo";

    private string _tempDir = null!;

    [SetUp]
    public void SetUp()
    {
        _tempDir = Directory.CreateTempSubdirectory().FullName;
    }

    [TearDown]
    public void TearDown()
    {
        Directory.Delete(_tempDir, recursive: true);
    }

    // AC3 (FullPathResolverTests.Resolve_should_return_full_path): a relative path is combined with the working folder.
    [TestCase("file")]
    [TestCase("folder/folder/filename.txt")]
    [TestCase("folder/folder#/filename.txt")]
    public void AC3_FullPathResolver_RelativePosixPath_IsCombinedWithTheWorkingFolder(string path)
    {
        FullPathResolver resolver = new(() => WorkingFolder);

        resolver.Resolve(path).Should().Be($"{WorkingFolder}/{path}");
    }

    // AC3 (FullPathResolverTests.Resolve_should_return_original_path_if_rooted): a rooted path is returned unchanged.
    [Test]
    public void AC3_FullPathResolver_RootedPosixPath_IsReturnedUnchanged()
    {
        const string rooted = "/etc/gitconfig";
        FullPathResolver resolver = new(() => WorkingFolder);

        resolver.Resolve(rooted).Should().Be(rooted);
    }

    // AC3 (PathUtilTest.GetDisplayPath): a path in the home folder is shown with "~".
    [Test]
    public void AC3_GetDisplayPath_PathInTheHomeFolder_StartsWithTilde()
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        PathUtil.GetDisplayPath(Path.Join(home, "SomePath")).Should().Be("~/SomePath");
        PathUtil.GetDisplayPath("/opt/SomePath").Should().Be("/opt/SomePath");
    }

    // AC3 (RepositoryDescriptionProviderTests.RepositoryDescriptionProvider_should_handle_subrepos):
    // a submodule is described with its top repository.
    [Test]
    public void AC3_RepositoryDescription_PosixSubmodules_AreDescribedWithTheirTopRepository()
    {
        RepositoryDescriptionProvider provider = new(Substitute.For<IGitDirectoryResolver>());
        string repo = Path.Join(_tempDir, "test_repo");
        string submodule = Path.Join(repo, "submodule");
        string leafsubmodule = Path.Join(submodule, "nested", "leafsubmodule");
        Directory.CreateDirectory(leafsubmodule);

        provider.Get(repo, IsValidGitWorkingDir).Should().Be("test_repo");
        provider.Get(submodule, IsValidGitWorkingDir).Should().Be("submodule < test_repo");
        provider.Get(leafsubmodule, IsValidGitWorkingDir).Should().Be("leafsubmodule < test_repo");
    }

    // AC3 (RepositoryDescriptionProviderTests.…should_not_skip_uninformative_submodule_name_to_parent_repo):
    // an uninformative submodule name is kept and its parent repository is named.
    [TestCase("app")]
    [TestCase("repo")]
    public void AC3_RepositoryDescription_PosixUninformativeSubmodule_NamesItsParentRepository(string uninformative)
    {
        RepositoryDescriptionProvider provider = new(Substitute.For<IGitDirectoryResolver>());
        string repo = Path.Join(_tempDir, ParentRepo, uninformative);
        Directory.CreateDirectory(repo);

        provider.Get(repo, IsValidGitWorkingDir).Should().Be($"{uninformative} < {ParentRepo}");
    }

    // AC3 (GitModuleWorktreeTests.GetWorktrees_should_handle_path_with_spaces): a POSIX worktree path with spaces
    // is kept as git reports it.
    [Test]
    public void AC3_GetWorktrees_PosixPathWithSpaces_IsKeptAsGitReportsIt()
    {
        const string worktreePath = "/home/user/my repos/work tree";
        GitVersion.ResetVersion();
        MockExecutable executable = new();
        executable.StageOutput("--version", $"git version {GitVersion.LastRecommendedVersion}");
        GitModule module = new(new GitExecutorProvider(new GitDirectoryResolver()), "");
        GitExecutor.TestAccessor accessor = module.GetTestAccessor().Executor;
        accessor.GitExecutable = executable;
        accessor.GitWindowsExecutable = executable;
        accessor.GitCommandRunner = new GitCommandRunner(executable, () => GitModule.SystemEncoding);
        string output = string.Join('\0', $"worktree {worktreePath}", "HEAD abc1234abc1234abc1234abc1234abc1234abc12", "branch refs/heads/master", "", "");

        using (executable.StageOutput("worktree list --porcelain -z", output))
        {
            IReadOnlyList<GitWorktree> worktrees = module.GetWorktrees();

            worktrees.Should().ContainSingle().Which.Path.Should().Be(worktreePath);
        }

        executable.Verify();
    }

    private static bool IsValidGitWorkingDir(string path)
        => path.EndsWith("submodule") || path.EndsWith("repo");
}
