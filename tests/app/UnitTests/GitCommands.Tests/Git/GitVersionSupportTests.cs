using GitCommands.Git;
using GitExtensions.Extensibility;
using GitExtensions.Extensibility.Git;
using NSubstitute;

namespace GitCommandsTests.Git;

/// <summary>
///  GitCommands shows no UI: an old git version is reported through <see cref="GitVersion.IsSupported"/>,
///  and the front end warns the user.
/// </summary>
[TestFixture]
public sealed class GitVersionSupportTests
{
    [TestCase("git version 2.43.0", ExpectedResult = true)]
    [TestCase("git version 2.15.2", ExpectedResult = true)]
    [TestCase("git version 2.15.1", ExpectedResult = false)]
    [TestCase("git version 1.9.5", ExpectedResult = false)]
    public bool IsSupported_should_compare_with_the_last_version_without_known_limitations(string output)
        => new GitVersion(output).IsSupported;

    [Test]
    public void IsSupported_should_be_true_for_an_unknown_version()
    {
        // A missing git executable is reported separately, not as an unsupported version.
        IExecutable missingGit = Substitute.For<IExecutable>();
        missingGit.Command.Returns($"missing-git-{Guid.NewGuid():N}");
        missingGit.Start().ReturnsForAnyArgs(_ => throw new FileNotFoundException("git"));

        IGitVersion unknown = GitVersion.CurrentVersion(missingGit);

        unknown.IsUnknown.Should().BeTrue();
        unknown.IsSupported.Should().BeTrue();
    }
}
