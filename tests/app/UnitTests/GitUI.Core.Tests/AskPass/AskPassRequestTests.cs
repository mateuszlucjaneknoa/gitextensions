using GitUI.AskPass;

namespace GitUITests.AskPass;

[TestFixture]
public sealed class AskPassRequestTests
{
    private const string PassphrasePrompt = "Enter passphrase for key '/home/user/.ssh/id_ed25519': ";

    private static Func<string, string?> Environment(string? marker = "1", string? promptMode = null)
        => name => name switch
        {
            "GITEXT_ASKPASS" => marker,
            "SSH_ASKPASS_PROMPT" => promptMode,
            _ => null,
        };

    [Test]
    public void TryCreate_should_accept_a_prompt_from_ssh_with_the_marker()
    {
        AskPassRequest.TryCreate([PassphrasePrompt], Environment(), isOutputRedirected: true, out AskPassRequest? request).Should().BeTrue();

        request.Should().Be(new AskPassRequest(PassphrasePrompt, AskPassMode.Secret));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("0")]
    [TestCase("yes")]
    public void TryCreate_without_the_marker_should_be_a_normal_start(string? marker)
    {
        AskPassRequest.TryCreate([PassphrasePrompt], Environment(marker), isOutputRedirected: true, out AskPassRequest? request).Should().BeFalse();
        request.Should().BeNull();
    }

    [Test]
    public void TryCreate_with_a_terminal_on_standard_output_should_be_a_normal_start()
    {
        // ssh and git always read the answer through a pipe; a user typing in a terminal that inherited the marker does not.
        AskPassRequest.TryCreate([PassphrasePrompt], Environment(), isOutputRedirected: false, out _).Should().BeFalse();
    }

    private static readonly object[] AppCommands =
    [
        new object[] { Array.Empty<string>() },
        new object[] { new[] { "browse" } },
        new object[] { new[] { "fileeditor", "/repo/.git/COMMIT_EDITMSG" } },
        new object[] { new[] { "browse", "/home/user/my repo" } },
        new object[] { new[] { "Password: ", "extra" } },
    ];

    [TestCaseSource(nameof(AppCommands))]
    public void TryCreate_with_app_commands_should_be_a_normal_start_even_with_the_inherited_marker(string[] args)
    {
        // A hook, editor or terminal started by git or by the app inherits the marker.
        AskPassRequest.TryCreate(args, Environment(), isOutputRedirected: true, out _).Should().BeFalse();
    }

    [TestCase("Password: ")]
    [TestCase("user@host's password: ")]
    [TestCase("Password for 'https://user@example.com': ")]
    [TestCase("Enter PIN for ECDSA-SK key /home/user/.ssh/id_ecdsa_sk: ")]
    public void GetMode_of_a_text_prompt_should_mask_the_input(string prompt)
    {
        AskPassRequest.GetMode(prompt, promptMode: null).Should().Be(AskPassMode.Secret);
    }

    [Test]
    public void GetMode_of_gits_user_name_prompt_should_show_the_input()
    {
        AskPassRequest.GetMode("Username for 'https://example.com': ", promptMode: null).Should().Be(AskPassMode.Text);
    }

    [Test]
    public void GetMode_of_the_host_key_question_should_ask_yes_or_no()
    {
        const string prompt = "The authenticity of host 'example.com (192.0.2.1)' can't be established.\nED25519 key fingerprint is SHA256:abc.\nAre you sure you want to continue connecting (yes/no/[fingerprint])? ";

        AskPassRequest.GetMode(prompt, promptMode: null).Should().Be(AskPassMode.HostKey);
    }

    [Test]
    public void GetMode_confirm_should_ask_yes_or_no()
    {
        AskPassRequest.GetMode("Allow use of key /home/user/.ssh/id_ed25519?", "confirm").Should().Be(AskPassMode.Confirm);
    }

    [Test]
    public void GetMode_none_should_be_a_notice()
    {
        AskPassRequest.GetMode("Confirm user presence for key ED25519-SK SHA256:abc", "none").Should().Be(AskPassMode.Notice);
    }

    [Test]
    public void TryCreate_should_take_the_mode_from_SSH_ASKPASS_PROMPT()
    {
        AskPassRequest.TryCreate(["Allow use of key?"], Environment(promptMode: "confirm"), isOutputRedirected: true, out AskPassRequest? request).Should().BeTrue();

        request!.Mode.Should().Be(AskPassMode.Confirm);
    }
}
