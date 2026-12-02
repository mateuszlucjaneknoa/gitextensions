using GitCommands.Git;
using GitUI;

namespace GitUITests;

[TestFixture]
public sealed class UserEnvironmentInformationTests
{
    private const string Sha = "0123456789abcdef0123456789abcdef01234567";
    private const int ItemCount = 7;

    // Newer than any recommended version, so the line carries no advice.
    private const string RecentGit = "99.0.0";

    [Test]
    public void GitVersion_is_good()
    {
        string gitString = UserEnvironmentInformation.GetGitVersionInfo("2.21.0.windows.1", new GitVersion("2.18.0"),
            new GitVersion("2.21.0"));
        gitString.Should().Be("2.21.0.windows.1");
    }

    [Test]
    public void GitVersion_is_old_but_supported()
    {
        string gitString = UserEnvironmentInformation.GetGitVersionInfo("2.20.1.windows.1", new GitVersion("2.18.0"),
            new GitVersion("2.21.0"));
        gitString.Should().Be("2.20.1.windows.1 (recommended: 2.21.0 or later)");
    }

    [Test]
    public void GitVersion_is_not_supported()
    {
        string gitString = UserEnvironmentInformation.GetGitVersionInfo("1.6.5.windows.1", new GitVersion("2.18.0"),
            new GitVersion("2.21.0"));
        gitString.Should().Be("1.6.5.windows.1 (minimum: 2.18.0, please update!)");
    }

    [Test]
    public void GitVersion_is_unknown_then_return_all_data()
    {
        string gitString = UserEnvironmentInformation.GetGitVersionInfo(null, new GitVersion("2.18.0"),
            new GitVersion("2.21.0"));
        gitString.Should().Be("- (minimum: 2.18.0, recommended: 2.21.0)");
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("Microsoft.WindowsDesktop.Other 1.2.3 ")]
    [TestCase("Microsoft.WindowsDesktop.App 1.2.3")] // not followed by whitespace
    [TestCase("Microsoft.WindowsDesktop.App \n")]
    [TestCase("Microsoft.WindowsDesktop.App x.y.z ")]
    [TestCase("Microsoft.WindowsDesktop.App 1.2.z ")]
    public void GetDotnetDesktopRuntimeVersions_shall_return_empty(string? versions)
    {
        UserEnvironmentInformation.GetDotnetDesktopRuntimeVersions(versions!)
            .Should().BeEmpty();
    }

    [TestCase("1.2")]
    [TestCase("1.2.3")]
    [TestCase("1.2.3.4")]
    public void GetDotnetDesktopRuntimeVersions_shall_parse_version(string version)
    {
        UserEnvironmentInformation.GetDotnetDesktopRuntimeVersions($"Microsoft.WindowsDesktop.App {version} whatever")
            .Select(v => v.ToString()).Should().BeEquivalentTo([version]);
    }

    [TestCase("1.2-rc3.42.17", "1.2")]
    [TestCase("1.2.3-", "1.2.3")]
    [TestCase("1.2.3.4-suffix", "1.2.3.4")]
    public void GetDotnetDesktopRuntimeVersions_shall_ignore_suffix(string version, string expected)
    {
        UserEnvironmentInformation.GetDotnetDesktopRuntimeVersions($"Microsoft.WindowsDesktop.App {version} whatever")
            .Select(v => v.ToString()).Should().BeEquivalentTo([expected]);
    }

    [Test]
    public void GetInformation_should_report_the_build_it_was_created_with()
    {
        UserEnvironmentInformation information = new(Sha, isDirty: true, () => RecentGit);

        string text = information.GetInformation(renderScaling: 1);

        text.Should().Contain($"- Build {Sha} (Dirty){Environment.NewLine}");
        text.Should().Contain($"- Git {RecentGit}{Environment.NewLine}");
        text.Should().StartWith("- Git Extensions ");
    }

    [Test]
    public void GetInformation_should_report_a_clean_build_without_marker()
    {
        UserEnvironmentInformation information = new(Sha, isDirty: false, () => RecentGit);

        information.GetInformation(renderScaling: 1).Should().Contain($"- Build {Sha}{Environment.NewLine}");
    }

    [TestCase(1.0, "- DPI 96dpi (no scaling)")]
    [TestCase(1.5, "- DPI 144dpi (150% scaling)")]
    [TestCase(2.0, "- DPI 192dpi (200% scaling)")]
    public void GetInformation_should_report_the_scaling_of_the_window(double renderScaling, string expectedLine)
    {
        UserEnvironmentInformation information = new(Sha, isDirty: false, () => RecentGit);

        information.GetInformation(renderScaling).Should().Contain(expectedLine + Environment.NewLine);
    }

    [Test]
    public void GetInformation_should_report_an_unknown_git_with_the_versions_needed()
    {
        UserEnvironmentInformation information = new(Sha, isDirty: false, () => null);

        information.GetInformation(renderScaling: 1).Should().Contain("- Git - (minimum: ");
    }

    [Test]
    public void GetInformation_should_have_one_line_per_item()
    {
        UserEnvironmentInformation information = new(Sha, isDirty: false, () => RecentGit);

        string[] lines = information.GetInformation(renderScaling: 1).Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        lines.Should().HaveCount(ItemCount).And.OnlyContain(line => line.StartsWith("- "));
    }
}
