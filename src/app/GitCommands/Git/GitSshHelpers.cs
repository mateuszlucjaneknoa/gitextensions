namespace GitCommands;

public static class GitSshHelpers
{
    /// <summary>Sets the git SSH command path.</summary>
    public static void SetGitSshEnvironmentVariable(string path)
    {
        // Git will use the embedded OpenSSH ssh.exe if empty/unset
        Environment.SetEnvironmentVariable("GIT_SSH", path?.Length is > 0 ? path : null, EnvironmentVariableTarget.Process);
    }
}
