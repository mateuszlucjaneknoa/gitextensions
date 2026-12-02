using System.Diagnostics;
using System.Text;
using GitCommands;

namespace GitUI.AvaloniaTests.AskPass;

/// <summary>
///  The askpass the way ssh and git use it (D93): git fetches over a fake <c>ssh</c> that runs <c>$SSH_ASKPASS</c> with
///  the prompt as its only argument, reads the answer from its standard output and checks the exit code, as OpenSSH does.
///  The askpass program is the test host: the app's own <c>AskPassEntryPoint</c> on the headless platform, with real key
///  presses. The variables come from the app's <see cref="EnvironmentConfiguration"/>.
/// </summary>
[TestFixture]
[Platform(Exclude = "Win", Reason = "The fake ssh is a POSIX shell script; Windows is best effort (D34, D96).")]
public sealed class AskPassProcessTests
{
    private const string HostName = "GitUI.Avalonia.AskPassTestHost";
    private const string TextVariable = "GE_ASKPASS_TEST_TEXT";
    private const string KeyVariable = "GE_ASKPASS_TEST_KEY";
    private const string OpenedSignal = "askpass-test-host: opened";
    private const string Passphrase = "zażółć gęślą jaźń";
    private const string PermissionDenied = "Permission denied (publickey)";
    private const int NotAskPassExitCode = 2;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    // Like OpenSSH with SSH_ASKPASS_REQUIRE=force: ask the askpass program (prompt as argv[1], no shell), take its
    // standard output as the passphrase, give up on a non-zero exit, then run the remote command locally.
    private const string FakeSsh = """
        #!/bin/sh
        [ "$SSH_ASKPASS_REQUIRE" = force ] || { echo "fake ssh: SSH_ASKPASS_REQUIRE is not force" >&2; exit 255; }
        for command; do :; done
        unset SSH_ASKPASS_PROMPT
        "$SSH_ASKPASS" "Enter passphrase for key '/home/user/.ssh/id_test': " > "$FAKE_SSH_ANSWER_FILE"
        status=$?
        echo "$status" > "$FAKE_SSH_STATUS_FILE"
        if [ "$status" -ne 0 ]; then echo "user@fakehost: Permission denied (publickey)." >&2; exit 255; fi
        if [ "$(cat "$FAKE_SSH_ANSWER_FILE")" != "$FAKE_SSH_PASSPHRASE" ]; then echo "fake ssh: wrong passphrase" >&2; exit 255; fi
        exec sh -c "$command"

        """;

    private string _root = string.Empty;
    private string _remote = string.Empty;
    private string _local = string.Empty;
    private string _answerFile = string.Empty;
    private string _statusFile = string.Empty;
    private string _fakeSsh = string.Empty;

    private static string HostPath
    {
        get
        {
            DirectoryInfo testOutput = new(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory));
            return Path.GetFullPath(Path.Join(testOutput.FullName, "..", "..", HostName, testOutput.Name, HostName));
        }
    }

    [SetUp]
    public async Task SetUp()
    {
        _root = Path.Join(Path.GetTempPath(), "GE-016-askpass-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
        _answerFile = Path.Join(_root, "answer");
        _statusFile = Path.Join(_root, "status");
        _fakeSsh = Path.Join(_root, "ssh");
        File.WriteAllText(_fakeSsh, FakeSsh.ReplaceLineEndings("\n"), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(_fakeSsh, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        string source = Path.Join(_root, "source");
        _remote = Path.Join(_root, "remote.git");
        _local = Path.Join(_root, "local");
        (await GitAsync(_root, null, "init", "-q", source)).ExitCode.Should().Be(0);
        (await GitAsync(source, null, "-c", "user.name=Test", "-c", "user.email=test@example.com", "commit", "-q", "--allow-empty", "-m", "initial")).ExitCode.Should().Be(0);
        (await GitAsync(_root, null, "clone", "-q", "--bare", source, _remote)).ExitCode.Should().Be(0);
        (await GitAsync(_root, null, "init", "-q", _local)).ExitCode.Should().Be(0);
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
    public void The_test_host_should_be_built()
    {
        File.Exists(HostPath).Should().BeTrue(HostPath);
    }

    [Test]
    public async Task AC1_git_fetch_over_ssh_should_take_the_passphrase_from_the_prompt_and_succeed()
    {
        ProcessResult fetch = await FetchAsync(text: Passphrase, key: "Enter");

        fetch.ExitCode.Should().Be(0, fetch.StandardError);
        File.ReadAllText(_statusFile).Trim().Should().Be("0");

        // Sanity S2: the whole standard output is the answer, once, UTF-8 without a byte-order mark, one line feed.
        File.ReadAllBytes(_answerFile).Should().Equal(new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(Passphrase + "\n"));
        (await GitAsync(_local, null, "rev-parse", "--verify", "-q", "FETCH_HEAD")).ExitCode.Should().Be(0);
    }

    [Test]
    public async Task AC3_cancelling_the_prompt_should_exit_non_zero_and_git_should_report_the_failure()
    {
        ProcessResult fetch = await FetchAsync(text: Passphrase, key: "Escape");

        File.ReadAllText(_statusFile).Trim().Should().Be("1");
        File.ReadAllBytes(_answerFile).Should().BeEmpty();
        fetch.ExitCode.Should().NotBe(0);
        fetch.StandardError.Should().Contain(PermissionDenied).And.Contain("Could not read from remote repository");
    }

    [Test]
    public async Task Confirm_mode_Yes_should_exit_0_and_print_nothing()
    {
        ProcessResult result = await RunHostAsync("Allow use of key /home/user/.ssh/id_test?", promptMode: "confirm", text: null, key: "Enter");

        result.ExitCode.Should().Be(0, result.StandardError);
        result.StandardOutput.Should().BeEmpty();
    }

    [Test]
    public async Task Without_the_marker_the_host_should_not_prompt()
    {
        ProcessResult result = await RunHostAsync("Enter passphrase: ", promptMode: null, text: null, key: "Enter", marker: null);

        result.ExitCode.Should().Be(NotAskPassExitCode);
        result.StandardOutput.Should().BeEmpty();
    }

    [Test]
    public async Task S7_a_notice_should_end_when_ssh_terminates_it()
    {
        ProcessStartInfo startInfo = HostStartInfo("Confirm user presence for key ED25519-SK SHA256:abc", promptMode: "none", text: null, key: "None", marker: EnvironmentConfiguration.AskPassMarkerValue);
        using Process host = Process.Start(startInfo)!;
        try
        {
            Task<string> output = host.StandardOutput.ReadToEndAsync();
            using CancellationTokenSource timeout = new(Timeout);
            string? line;
            do
            {
                line = await host.StandardError.ReadLineAsync(timeout.Token);
            }
            while (line is not null && line != OpenedSignal);

            line.Should().Be(OpenedSignal, "the notice must be open before ssh ends it");
            host.HasExited.Should().BeFalse("a notice stays until ssh ends it");

            // ssh ends the notice with SIGTERM once the key was touched.
            using Process kill = Process.Start("kill", ["-TERM", host.Id.ToString()])!;
            await kill.WaitForExitAsync(timeout.Token);

            await host.WaitForExitAsync(timeout.Token);
            host.HasExited.Should().BeTrue();
            (await output).Should().BeEmpty();
        }
        finally
        {
            if (!host.HasExited)
            {
                host.Kill(entireProcessTree: true);
            }
        }
    }

    private Task<ProcessResult> FetchAsync(string? text, string key)
    {
        Dictionary<string, string?> environment = AskPassEnvironment(text, key);
        environment["GIT_SSH_COMMAND"] = _fakeSsh;
        environment["GIT_SSH_VARIANT"] = "simple";
        environment["FAKE_SSH_ANSWER_FILE"] = _answerFile;
        environment["FAKE_SSH_STATUS_FILE"] = _statusFile;
        environment["FAKE_SSH_PASSPHRASE"] = Passphrase;
        return GitAsync(_local, environment, "fetch", "ssh://fakehost" + _remote);
    }

    private static Dictionary<string, string?> AskPassEnvironment(string? text, string key)
    {
        Dictionary<string, string?> environment = new()
        {
            [TextVariable] = text,
            [KeyVariable] = key,
            [AskPassPromptVariable] = null,
        };
        foreach ((string name, string value) in EnvironmentConfiguration.GetAskPassVariables(HostPath, currentSshAskPass: null))
        {
            environment[name] = value;
        }

        return environment;
    }

    private const string AskPassPromptVariable = "SSH_ASKPASS_PROMPT";

    private static ProcessStartInfo HostStartInfo(string prompt, string? promptMode, string? text, string key, string? marker)
    {
        ProcessStartInfo startInfo = new(HostPath)
        {
            ArgumentList = { prompt },
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        startInfo.Environment[EnvironmentConfiguration.AskPassMarkerVariable] = marker;
        startInfo.Environment[AskPassPromptVariable] = promptMode;
        startInfo.Environment[TextVariable] = text;
        startInfo.Environment[KeyVariable] = key;
        return startInfo;
    }

    private static Task<ProcessResult> RunHostAsync(string prompt, string? promptMode, string? text, string key, string? marker = EnvironmentConfiguration.AskPassMarkerValue)
        => RunAsync(HostStartInfo(prompt, promptMode, text, key, marker));

    private async Task<ProcessResult> GitAsync(string workingDirectory, Dictionary<string, string?>? environment, params string[] args)
    {
        ProcessStartInfo startInfo = new("git")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (string arg in args)
        {
            startInfo.ArgumentList.Add(arg);
        }

        // No user or system configuration: only this test's settings.
        startInfo.Environment["HOME"] = _root;
        startInfo.Environment["XDG_CONFIG_HOME"] = _root;
        startInfo.Environment["GIT_CONFIG_NOSYSTEM"] = "1";
        startInfo.Environment["GIT_TERMINAL_PROMPT"] = "0";

        // English messages from git; the askpass then also runs in the C locale, so its UTF-8 output cannot lean on it.
        startInfo.Environment["LC_ALL"] = "C";
        startInfo.Environment["LANGUAGE"] = null;
        foreach ((string name, string? value) in environment ?? [])
        {
            startInfo.Environment[name] = value;
        }

        return await RunAsync(startInfo);
    }

    private static async Task<ProcessResult> RunAsync(ProcessStartInfo startInfo)
    {
        using Process process = Process.Start(startInfo)!;
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();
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

    private sealed record ProcessResult(int ExitCode, string StandardOutput, string StandardError);
}
