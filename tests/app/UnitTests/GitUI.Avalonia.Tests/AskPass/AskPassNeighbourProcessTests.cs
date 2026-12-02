using System.Diagnostics;
using System.Text;
using GitCommands;

namespace GitUI.AvaloniaTests.AskPass;

/// <summary>
///  Neighbour cases of the askpass process (GE-016, G12): non-ASCII and very long prompts, an empty answer, prompts that
///  must not start the prompt mode, SIGTERM in each mode, git's own credential flow and two prompts in a row.
///  The program is the test host (headless, real key presses); no real ssh, no display.
/// </summary>
[TestFixture]
[Platform(Exclude = "Win", Reason = "POSIX shell, kill and script are used; Windows is best effort (D34, D96).")]
public sealed class AskPassNeighbourProcessTests
{
    private const string HostName = "GitUI.Avalonia.AskPassTestHost";
    private const string TextVariable = "GE_ASKPASS_TEST_TEXT";
    private const string KeyVariable = "GE_ASKPASS_TEST_KEY";
    private const string OpenedSignal = "askpass-test-host: opened";
    private const string PromptModeVariable = "SSH_ASKPASS_PROMPT";
    private const string HostKeyPrompt = "The authenticity of host 'example.com (192.0.2.1)' can't be established.\nED25519 key fingerprint is SHA256:abc.\nAre you sure you want to continue connecting (yes/no/[fingerprint])? ";
    private const string PassphrasePrompt = "Enter passphrase for key '/home/user/.ssh/id_test': ";
    private const int NotAskPassExitCode = 2;
    private const int LongPromptLength = 20_000;
    private const int MaxStartSeconds = 15;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    private string _root = string.Empty;

    private static string HostPath
    {
        get
        {
            DirectoryInfo testOutput = new(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory));
            return Path.GetFullPath(Path.Join(testOutput.FullName, "..", "..", HostName, testOutput.Name, HostName));
        }
    }

    [SetUp]
    public void SetUp()
    {
        _root = Path.Join(Path.GetTempPath(), "GE-016-askpass-n-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Test]
    public async Task AC2_a_non_ASCII_prompt_should_still_be_a_prompt_and_answer_in_UTF8_in_the_C_locale()
    {
        ProcessResult result = await RunHostAsync("Hasło dla klucza 'żółć/id_ed25519': ", mode: null, text: "pässwörd-日本", key: "Enter");

        result.ExitCode.Should().Be(0, result.StandardError);
        result.Output.Should().Equal(Utf8.GetBytes("pässwörd-日本\n"));
    }

    [Test]
    public async Task AC2_an_empty_answer_with_Enter_should_exit_0_and_print_only_a_line_feed()
    {
        ProcessResult result = await RunHostAsync(PassphrasePrompt, mode: null, text: null, key: "Enter");

        result.ExitCode.Should().Be(0, result.StandardError);
        result.Output.Should().Equal(Utf8.GetBytes("\n"));
    }

    [TestCase(null)]
    [TestCase("unix:path=/nonexistent/ge016-bus")]
    public async Task D50_without_a_desktop_portal_the_prompt_should_still_open_and_answer_within_the_bound(string? busAddress)
    {
        // The settings read is bounded (2 s); an absent session bus must not stall ssh or git behind the prompt.
        ProcessStartInfo startInfo = HostStartInfo(PassphrasePrompt, mode: null, text: "secret", key: "Enter");
        startInfo.Environment["DBUS_SESSION_BUS_ADDRESS"] = busAddress;
        Stopwatch watch = Stopwatch.StartNew();

        ProcessResult result = await RunAsync(startInfo);

        result.ExitCode.Should().Be(0, result.StandardError);
        result.Output.Should().Equal(Utf8.GetBytes("secret\n"));
        watch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(MaxStartSeconds), "the portal read is bounded");
    }

    [Test]
    public async Task AC2_a_very_long_prompt_should_open_and_accept()
    {
        string prompt = "Enter passphrase for key '" + new string('k', LongPromptLength) + "': ";

        ProcessResult result = await RunHostAsync(prompt, mode: null, text: "x", key: "Enter");

        result.ExitCode.Should().Be(0, result.StandardError);
        result.Output.Should().Equal(Utf8.GetBytes("x\n"));
    }

    [TestCase("")]
    [TestCase("passphrase")]
    [TestCase("Passphrase:")]
    public async Task A_single_argument_without_whitespace_should_not_enter_prompt_mode(string argument)
    {
        ProcessResult result = await RunHostAsync(argument, mode: null, text: "secret", key: "Enter");

        result.ExitCode.Should().Be(NotAskPassExitCode);
        result.Output.Should().BeEmpty();
        result.StandardError.Should().NotContain(OpenedSignal);
    }

    [Test]
    public async Task Two_arguments_should_not_enter_prompt_mode()
    {
        ProcessStartInfo startInfo = HostStartInfo("a b", mode: null, text: "secret", key: "Enter");
        startInfo.ArgumentList.Add("c d");

        ProcessResult result = await RunAsync(startInfo);

        result.ExitCode.Should().Be(NotAskPassExitCode);
        result.Output.Should().BeEmpty();
    }

    [Test]
    public async Task The_marker_with_standard_output_not_redirected_should_not_enter_prompt_mode()
    {
        // script runs the host on a pseudo-terminal, so its standard output is a terminal, not a pipe.
        ProcessStartInfo startInfo = new("script")
        {
            ArgumentList = { "-qec", $"'{HostPath}' 'Enter passphrase: '", "/dev/null" },
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            UseShellExecute = false,
        };
        startInfo.Environment[EnvironmentConfiguration.AskPassMarkerVariable] = EnvironmentConfiguration.AskPassMarkerValue;
        startInfo.Environment[TextVariable] = "secret";
        startInfo.Environment[KeyVariable] = "Enter";
        startInfo.Environment[PromptModeVariable] = null;

        ProcessResult result = await RunAsync(startInfo);

        result.ExitCode.Should().Be(NotAskPassExitCode, result.StandardError);
        result.StandardError.Should().NotContain(OpenedSignal);
    }

    [TestCase(null, PassphrasePrompt)]
    [TestCase(null, "Username for 'https://example.com': ")]
    [TestCase("confirm", "Allow use of key /home/user/.ssh/id_test?")]
    [TestCase(null, HostKeyPrompt)]
    [TestCase("none", "Confirm user presence for key ED25519-SK SHA256:abc")]
    public async Task SIGTERM_in_each_mode_should_end_the_process_without_an_answer(string? mode, string prompt)
    {
        using Process host = Process.Start(HostStartInfo(prompt, mode, text: "secret", key: "None"))!;
        try
        {
            Task<byte[]> output = ReadAllAsync(host.StandardOutput.BaseStream);
            await WaitForOpenedAsync(host);

            using Process kill = Process.Start("kill", ["-TERM", host.Id.ToString()])!;
            using CancellationTokenSource timeout = new(Timeout);
            await kill.WaitForExitAsync(timeout.Token);
            await host.WaitForExitAsync(timeout.Token);

            host.ExitCode.Should().NotBe(0);
            (await output).Should().BeEmpty("a terminated prompt must not print the typed text");
        }
        finally
        {
            if (!host.HasExited)
            {
                host.Kill(entireProcessTree: true);
            }
        }
    }

    [Test]
    public async Task GIT_ASKPASS_should_supply_user_name_and_password_to_git_credential_fill()
    {
        // git asks "Username for '…': " and then "Password for '…': " through GIT_ASKPASS, as the prompt's only argument.
        string wrapper = Path.Join(_root, "askpass.sh");
        File.WriteAllText(
            wrapper,
            "#!/bin/sh\ncase \"$1\" in Username*) GE_ASKPASS_TEST_TEXT=alice ;; *) GE_ASKPASS_TEST_TEXT='sécret pass' ;; esac\nexport GE_ASKPASS_TEST_TEXT\nexec \"$GE_HOST\" \"$@\"\n",
            Utf8);
        MakeExecutable(wrapper);

        ProcessStartInfo startInfo = new("git")
        {
            ArgumentList = { "credential", "fill" },
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        IsolateGit(startInfo);
        foreach ((string name, string value) in EnvironmentConfiguration.GetAskPassVariables(wrapper, currentSshAskPass: null))
        {
            startInfo.Environment[name] = value;
        }

        startInfo.Environment["GE_HOST"] = HostPath;
        startInfo.Environment[KeyVariable] = "Enter";
        startInfo.Environment[PromptModeVariable] = null;
        startInfo.StandardOutputEncoding = Utf8;

        using Process git = Process.Start(startInfo)!;
        await git.StandardInput.WriteAsync("protocol=https\nhost=example.com\n\n");
        git.StandardInput.Close();
        Task<string> output = git.StandardOutput.ReadToEndAsync();
        Task<string> error = git.StandardError.ReadToEndAsync();
        using CancellationTokenSource timeout = new(Timeout);
        try
        {
            await git.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            git.Kill(entireProcessTree: true);
            Assert.Fail("git credential fill did not finish.");
        }

        git.ExitCode.Should().Be(0, await error);
        string text = await output;
        text.Should().Contain("username=alice\n").And.Contain("password=sécret pass\n");
    }

    [Test]
    public async Task GIT_ASKPASS_cancel_should_make_git_credential_fill_fail()
    {
        string wrapper = Path.Join(_root, "askpass.sh");
        File.WriteAllText(wrapper, "#!/bin/sh\nexec \"$GE_HOST\" \"$@\"\n", Utf8);
        MakeExecutable(wrapper);
        ProcessStartInfo startInfo = new("git")
        {
            ArgumentList = { "credential", "fill" },
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        IsolateGit(startInfo);
        foreach ((string name, string value) in EnvironmentConfiguration.GetAskPassVariables(wrapper, currentSshAskPass: null))
        {
            startInfo.Environment[name] = value;
        }

        startInfo.Environment["GE_HOST"] = HostPath;
        startInfo.Environment[KeyVariable] = "Escape";
        startInfo.Environment[PromptModeVariable] = null;

        using Process git = Process.Start(startInfo)!;
        await git.StandardInput.WriteAsync("protocol=https\nhost=example.com\n\n");
        git.StandardInput.Close();
        Task<string> output = git.StandardOutput.ReadToEndAsync();
        Task<string> error = git.StandardError.ReadToEndAsync();
        using CancellationTokenSource timeout = new(Timeout);
        await git.WaitForExitAsync(timeout.Token);

        git.ExitCode.Should().NotBe(0);
        (await output).Should().NotContain("password=");
        (await error).Should().Contain("fatal");
    }

    [Test]
    public async Task Two_prompts_in_a_row_a_passphrase_then_a_host_key_should_each_answer_on_its_own()
    {
        ProcessResult passphrase = await RunHostAsync(PassphrasePrompt, mode: null, text: "first", key: "Enter");
        ProcessResult hostKey = await RunHostAsync(HostKeyPrompt, mode: null, text: null, key: "Enter");

        passphrase.ExitCode.Should().Be(0, passphrase.StandardError);
        passphrase.Output.Should().Equal(Utf8.GetBytes("first\n"));
        hostKey.ExitCode.Should().Be(0, hostKey.StandardError);
        hostKey.Output.Should().Equal(Utf8.GetBytes("yes\n"));
    }

    [Test]
    public async Task Two_prompts_in_a_row_from_one_ssh_should_answer_the_host_key_then_the_passphrase()
    {
        // One process runs the askpass twice, as ssh does for a new host with a protected key.
        string script = Path.Join(_root, "twice.sh");
        File.WriteAllText(
            script,
            "#!/bin/sh\nGE_ASKPASS_TEST_TEXT= \"$SSH_ASKPASS\" \"$1\" > \"$3/hostkey\"; echo $? >> \"$3/hostkey.status\"\nunset SSH_ASKPASS_PROMPT\n\"$SSH_ASKPASS\" \"$2\" > \"$3/pass\"; echo $? >> \"$3/pass.status\"\n",
            Utf8);
        MakeExecutable(script);
        ProcessStartInfo startInfo = new(script) { ArgumentList = { HostKeyPrompt, PassphrasePrompt, _root }, RedirectStandardError = true, UseShellExecute = false };
        foreach ((string name, string value) in EnvironmentConfiguration.GetAskPassVariables(HostPath, currentSshAskPass: null))
        {
            startInfo.Environment[name] = value;
        }

        startInfo.Environment[TextVariable] = "pässphrase";
        startInfo.Environment[KeyVariable] = "Enter";
        startInfo.Environment[PromptModeVariable] = null;

        ProcessResult result = await RunAsync(startInfo);

        result.ExitCode.Should().Be(0, result.StandardError);
        File.ReadAllBytes(Path.Join(_root, "hostkey")).Should().Equal(Utf8.GetBytes("yes\n"));
        File.ReadAllBytes(Path.Join(_root, "pass")).Should().Equal(Utf8.GetBytes("pässphrase\n"));
        File.ReadAllText(Path.Join(_root, "hostkey.status")).Trim().Should().Be("0");
        File.ReadAllText(Path.Join(_root, "pass.status")).Trim().Should().Be("0");
    }

    private static void MakeExecutable(string path)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    private void IsolateGit(ProcessStartInfo startInfo)
    {
        startInfo.Environment["HOME"] = _root;
        startInfo.Environment["XDG_CONFIG_HOME"] = _root;
        startInfo.Environment["GIT_CONFIG_NOSYSTEM"] = "1";
        startInfo.Environment["GIT_TERMINAL_PROMPT"] = "0";
        startInfo.Environment["LC_ALL"] = "C";
        startInfo.Environment["LANGUAGE"] = null;
    }

    private static async Task WaitForOpenedAsync(Process host)
    {
        using CancellationTokenSource timeout = new(Timeout);
        string? line;
        do
        {
            line = await host.StandardError.ReadLineAsync(timeout.Token);
        }
        while (line is not null && line != OpenedSignal);

        line.Should().Be(OpenedSignal);
    }

    private static ProcessStartInfo HostStartInfo(string prompt, string? mode, string? text, string key)
    {
        ProcessStartInfo startInfo = new(HostPath)
        {
            ArgumentList = { prompt },
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        startInfo.Environment[EnvironmentConfiguration.AskPassMarkerVariable] = EnvironmentConfiguration.AskPassMarkerValue;
        startInfo.Environment[PromptModeVariable] = mode;
        startInfo.Environment[TextVariable] = text;
        startInfo.Environment[KeyVariable] = key;
        startInfo.Environment["LC_ALL"] = "C";
        startInfo.Environment["LANGUAGE"] = null;
        return startInfo;
    }

    private static Task<ProcessResult> RunHostAsync(string prompt, string? mode, string? text, string key)
        => RunAsync(HostStartInfo(prompt, mode, text, key));

    private static async Task<byte[]> ReadAllAsync(Stream stream)
    {
        using MemoryStream buffer = new();
        await stream.CopyToAsync(buffer);
        return buffer.ToArray();
    }

    private static async Task<ProcessResult> RunAsync(ProcessStartInfo startInfo)
    {
        using Process process = Process.Start(startInfo)!;
        Task<byte[]> output = startInfo.RedirectStandardOutput ? ReadAllAsync(process.StandardOutput.BaseStream) : Task.FromResult(Array.Empty<byte>());
        Task<string> error = startInfo.RedirectStandardError ? process.StandardError.ReadToEndAsync() : Task.FromResult(string.Empty);
        if (startInfo.RedirectStandardInput)
        {
            process.StandardInput.Close();
        }

        using CancellationTokenSource timeout = new(Timeout);
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
            Assert.Fail($"{startInfo.FileName} did not exit within {Timeout}.");
        }

        return new ProcessResult(process.ExitCode, await output, await error);
    }

    private sealed record ProcessResult(int ExitCode, byte[] Output, string StandardError);
}
