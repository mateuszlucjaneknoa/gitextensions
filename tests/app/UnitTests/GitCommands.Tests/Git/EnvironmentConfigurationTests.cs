using GitCommands;

namespace GitCommandsTests.Git;

[TestFixture]
public sealed class EnvironmentConfigurationTests
{
    private const string AppAskPass = "/opt/gitextensions/GitExtensions.Avalonia";
    private const string UserAskPass = "/usr/bin/ksshaskpass";

    [Test]
    public void GetAskPassVariables_with_the_app_program_should_point_ssh_and_git_at_it_with_the_marker_and_force()
    {
        EnvironmentConfiguration.GetAskPassVariables(AppAskPass, currentSshAskPass: null).Should().BeEquivalentTo(
        [
            ("SSH_ASKPASS", AppAskPass),
            ("GIT_ASKPASS", AppAskPass),
            ("GITEXT_ASKPASS", "1"),
            ("SSH_ASKPASS_REQUIRE", "force"),
        ]);
    }

    [Test]
    public void GetAskPassVariables_with_the_app_program_should_override_a_users_own_askpass()
    {
        // D100: the app's prompt, as the task says, until the product owner decides otherwise.
        EnvironmentConfiguration.GetAskPassVariables(AppAskPass, UserAskPass)
            .Should().Contain(("SSH_ASKPASS", AppAskPass));
    }

    [Test]
    public void GetAskPassVariables_without_the_app_program_should_keep_a_users_own_askpass_and_force_it()
    {
        EnvironmentConfiguration.GetAskPassVariables(askPassProgram: null, UserAskPass)
            .Should().Equal([("SSH_ASKPASS_REQUIRE", "force")]);
    }

    [TestCase(null)]
    [TestCase("")]
    public void GetAskPassVariables_without_any_askpass_should_set_nothing(string? currentSshAskPass)
    {
        // The old default "ssh-askpass" is often not installed: with force, ssh then failed every prompt (GE-011 X1).
        EnvironmentConfiguration.GetAskPassVariables(askPassProgram: null, currentSshAskPass).Should().BeEmpty();
        EnvironmentConfiguration.GetAskPassVariables(askPassProgram: string.Empty, currentSshAskPass).Should().BeEmpty();
    }
}
