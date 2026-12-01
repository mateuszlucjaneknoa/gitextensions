using GitUI.Startup;

namespace GitUITests.Startup;

[TestFixture]
public sealed class CommandLineTests
{
    private const string Repository = "/home/user/repo";
    private const string Recent = "/home/user/recent";
    private const string CurrentDirectory = "/home/user/current";

    private static CommandLine Create(bool startWithRecent = false, string? repositoryFromCurrent = null)
        => new(
            tryFindGitWorkingDir: dir => dir == CurrentDirectory ? repositoryFromCurrent : dir == Repository ? Repository : null,
            isValidGitWorkingDir: dir => dir == Recent,
            directoryExists: dir => dir is Repository or CurrentDirectory,
            getCurrentDirectory: () => CurrentDirectory,
            getRecentSettings: () => (startWithRecent, Recent));

    [Test]
    public void Parse_without_arguments_should_browse_without_a_repository()
    {
        Create().Parse([]).Should().Be(new StartupCommand(StartupAction.Browse, Command: null, WorkingDirectory: null));
    }

    [Test]
    public void Parse_without_arguments_should_open_the_recent_repository_when_configured()
    {
        Create(startWithRecent: true).Parse([]).WorkingDirectory.Should().Be(Recent);
    }

    [Test]
    public void Parse_browse_with_a_path_should_open_that_repository()
    {
        Create().Parse(["browse", Repository]).Should().Be(new StartupCommand(StartupAction.Browse, "browse", Repository));
    }

    [Test]
    public void Parse_should_strip_a_trailing_quote_from_the_path()
    {
        Create().Parse(["browse", Repository + "\""]).WorkingDirectory.Should().Be(Repository);
    }

    [Test]
    public void Parse_browse_should_fall_back_to_the_repository_of_the_current_directory()
    {
        Create(repositoryFromCurrent: Repository).Parse(["browse"]).WorkingDirectory.Should().Be(Repository);
    }

    [TestCase("commit")]
    [TestCase("fileeditor")]
    [TestCase("compare")]
    public void Parse_should_report_commands_that_are_not_ported(string command)
    {
        Create().Parse([command]).Action.Should().Be(StartupAction.NotPorted);
    }

    [Test]
    public void Parse_compare_should_not_treat_revisions_as_paths()
    {
        Create(repositoryFromCurrent: Repository).Parse(["compare", Repository]).WorkingDirectory.Should().Be(Repository);
        Create().Parse(["compare", Repository]).WorkingDirectory.Should().BeNull();
    }
}
