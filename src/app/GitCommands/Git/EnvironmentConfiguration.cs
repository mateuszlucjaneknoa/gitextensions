namespace GitCommands;

public static class EnvironmentConfiguration
{
    /// <summary>The variable ssh reads its askpass program from.</summary>
    public const string SshAskPassVariable = "SSH_ASKPASS";

    /// <summary>The variable that tells ssh when to use the askpass program.</summary>
    public const string SshAskPassRequireVariable = "SSH_ASKPASS_REQUIRE";

    /// <summary>The value of <see cref="SshAskPassRequireVariable"/> that makes ssh always use the askpass program, even with a terminal.</summary>
    public const string SshAskPassRequireForce = "force";

    /// <summary>The variable git reads its askpass program from (it wins over <c>core.askPass</c> and <see cref="SshAskPassVariable"/>).</summary>
    public const string GitAskPassVariable = "GIT_ASKPASS";

    /// <summary>
    ///  The marker that tells the app it was started by ssh or git as their askpass program, not by the user (GE-016).
    ///  Set together with <see cref="SshAskPassVariable"/> and <see cref="GitAskPassVariable"/>.
    /// </summary>
    public const string AskPassMarkerVariable = "GITEXT_ASKPASS";

    /// <summary>The value of <see cref="AskPassMarkerVariable"/>.</summary>
    public const string AskPassMarkerValue = "1";

    private static readonly IEnvironmentAbstraction Env = new EnvironmentAbstraction();

    /// <summary>
    /// The <c>USER</c> environment variable's value for the user/machine.
    /// </summary>
    private static readonly string? UserHomeDir
        = Env.GetEnvironmentVariable("HOME", EnvironmentVariableTarget.User)
       ?? Env.GetEnvironmentVariable("HOME", EnvironmentVariableTarget.Machine);

    /// <summary>
    ///  Gets or sets the program ssh and git run to ask for a passphrase or password: the app's own executable, which
    ///  shows its prompt when <see cref="AskPassMarkerVariable"/> is set. <see langword="null"/> (tests, other hosts,
    ///  or no app executable found) leaves a user's own <see cref="SshAskPassVariable"/> in place.
    /// </summary>
    public static string? AskPassProgram { get; set; }

    public static string? GetEnvironmentVariable(string name) => Env.GetEnvironmentVariable(name);

    /// <summary>
    ///  Returns the askpass variables to set for <paramref name="askPassProgram"/>: with a program, ssh and git use it
    ///  (also over a user's own askpass, D100), with the marker and <c>SSH_ASKPASS_REQUIRE=force</c>. Without one, only
    ///  <c>force</c> for a user's own <paramref name="currentSshAskPass"/>, if there is one.
    /// </summary>
    /// <param name="askPassProgram">The app's askpass program, or <see langword="null"/>.</param>
    /// <param name="currentSshAskPass">The current value of <see cref="SshAskPassVariable"/>.</param>
    public static IReadOnlyList<(string Name, string Value)> GetAskPassVariables(string? askPassProgram, string? currentSshAskPass)
    {
        if (!string.IsNullOrEmpty(askPassProgram))
        {
            return
            [
                (SshAskPassVariable, askPassProgram),
                (GitAskPassVariable, askPassProgram),
                (AskPassMarkerVariable, AskPassMarkerValue),
                (SshAskPassRequireVariable, SshAskPassRequireForce),
            ];
        }

        return string.IsNullOrEmpty(currentSshAskPass) ? [] : [(SshAskPassRequireVariable, SshAskPassRequireForce)];
    }

    /// <summary>
    /// Sets <c>PATH</c>, <c>HOME</c>, <c>TERM</c> and the askpass environment variables
    /// for the current process.
    /// </summary>
    public static void SetEnvironmentVariables()
    {
        // PATH variable

        if (!string.IsNullOrEmpty(AppSettings.LinuxToolsDir))
        {
            // Ensure the GNU/Linux tools dir is on the path
            string? path = Env.GetEnvironmentVariable("PATH");

            if (path is null)
            {
                Env.SetEnvironmentVariable("PATH", AppSettings.LinuxToolsDir);
            }
            else if (!path.Contains(AppSettings.LinuxToolsDir))
            {
                Env.SetEnvironmentVariable("PATH", $"{path}{Path.PathSeparator}{AppSettings.LinuxToolsDir}");
            }
        }

        // HOME variable
        Env.SetEnvironmentVariable("HOME", ComputeHomeLocation());

        if (OperatingSystem.IsWindows())
        {
            // TERM variable: to prevent from leaking processes see issue #1092 for details.
            // Git for Windows only; on Linux and macOS the user's terminal type is kept.
            Env.SetEnvironmentVariable("TERM", "msys");

            // Force a non-empty DISPLAY so ssh uses SSH_ASKPASS if it has no terminal.
            // On Linux and macOS DISPLAY belongs to the desktop session; a fake value would break X11 tools
            // such as meld or kdiff3, and SSH_ASKPASS_REQUIRE=force below makes ssh use the askpass anyway.
            if (string.IsNullOrEmpty(Env.GetEnvironmentVariable("DISPLAY")))
            {
                Env.SetEnvironmentVariable("DISPLAY", ":");
            }
        }

        // SSH_ASKPASS, GIT_ASKPASS and the askpass marker: the app's own prompt (GE-016)
        foreach ((string name, string value) in GetAskPassVariables(AskPassProgram, Env.GetEnvironmentVariable("SSH_ASKPASS")))
        {
            Env.SetEnvironmentVariable(name, value);
        }

        return;

        static string? ComputeHomeLocation()
        {
            if (!string.IsNullOrEmpty(AppSettings.CustomHomeDir))
            {
                return AppSettings.CustomHomeDir;
            }

            if (AppSettings.UserProfileHomeDir)
            {
                return Env.GetEnvironmentVariable("USERPROFILE");
            }

            return GetDefaultHomeDir();
        }
    }

    /// <summary>
    /// Gets the value of the current process's <c>HOME</c> environment variable.
    /// </summary>
    /// <returns>The variable's value, or an empty string if it is not present.</returns>
    public static string GetHomeDir()
    {
        return Env.GetEnvironmentVariable("HOME") ?? "";
    }

    public static string? GetDefaultHomeDir()
    {
        // Use the HOME property from the user or machine, as captured at startup
        if (!string.IsNullOrEmpty(UserHomeDir))
        {
            return UserHomeDir;
        }

        if (OperatingSystem.IsWindows())
        {
            // Use the Windows default home directory
            string? homeDrive = Env.GetEnvironmentVariable("HOMEDRIVE");

            if (!string.IsNullOrEmpty(homeDrive))
            {
                return homeDrive + Env.GetEnvironmentVariable("HOMEPATH");
            }

            return Env.GetEnvironmentVariable("USERPROFILE");
        }

        return Env.GetFolderPath(Environment.SpecialFolder.UserProfile);
    }
}
