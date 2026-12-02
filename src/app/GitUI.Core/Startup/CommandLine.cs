using GitCommands;

namespace GitUI.Startup;

/// <summary>
///  Parses the command line of the Avalonia app. The arguments are those after the executable name
///  (WinForms used <c>Environment.GetCommandLineArgs()</c>, which starts with it). The working-directory
///  rules are those of <c>GitExtensions/Program.GetWorkingDir</c>.
/// </summary>
public sealed class CommandLine
{
    private const string BrowseCommand = "browse";
    private const string CompareCommand = "compare";

    private readonly Func<string?, string?> _tryFindGitWorkingDir;
    private readonly Func<string?, bool> _isValidGitWorkingDir;
    private readonly Func<string, bool> _directoryExists;
    private readonly Func<string> _getCurrentDirectory;
    private readonly Func<(bool StartWithRecent, string RecentWorkingDir)> _getRecentSettings;

    /// <summary>Initializes a new instance of the <see cref="CommandLine"/> class with the real file system and settings.</summary>
    public CommandLine()
        : this(
            GitModule.TryFindGitWorkingDir,
            GitModule.IsValidGitWorkingDir,
            Directory.Exists,
            () => Environment.CurrentDirectory,
            () => (AppSettings.StartWithRecentWorkingDir, AppSettings.RecentWorkingDir ?? string.Empty))
    {
    }

    internal CommandLine(
        Func<string?, string?> tryFindGitWorkingDir,
        Func<string?, bool> isValidGitWorkingDir,
        Func<string, bool> directoryExists,
        Func<string> getCurrentDirectory,
        Func<(bool StartWithRecent, string RecentWorkingDir)> getRecentSettings)
    {
        _tryFindGitWorkingDir = tryFindGitWorkingDir;
        _isValidGitWorkingDir = isValidGitWorkingDir;
        _directoryExists = directoryExists;
        _getCurrentDirectory = getCurrentDirectory;
        _getRecentSettings = getRecentSettings;
    }

    /// <summary>Parses <paramref name="args"/>.</summary>
    public StartupCommand Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        string? command = args.Count > 0 ? args[0] : null;
        StartupAction action = command is null || string.Equals(command, BrowseCommand, StringComparison.Ordinal)
            ? StartupAction.Browse
            : StartupAction.NotPorted;
        return new StartupCommand(action, command, GetWorkingDirectory(args));
    }

    private string? GetWorkingDirectory(IReadOnlyList<string> args)
    {
        string? workingDir = null;

        // The arguments of "compare" are revisions, not paths: find its repository from the current directory.
        if (args.Count >= 2 && args[0] != CompareCommand)
        {
            // .NET unescapes a trailing quote incorrectly (https://github.com/gitextensions/gitextensions/issues/3489).
            string dirArg = args[1].TrimEnd('"');
            if (!string.IsNullOrWhiteSpace(dirArg))
            {
                if (!_directoryExists(dirArg))
                {
                    dirArg = Path.GetDirectoryName(dirArg)!;
                }

                workingDir = _tryFindGitWorkingDir(dirArg);
                if (workingDir is not null && _directoryExists(workingDir))
                {
                    workingDir = Path.GetFullPath(workingDir);
                }
            }
        }

        if (args.Count == 0 && workingDir is null)
        {
            (bool startWithRecent, string recentWorkingDir) = _getRecentSettings();
            if (startWithRecent && _isValidGitWorkingDir(recentWorkingDir))
            {
                workingDir = recentWorkingDir;
            }
        }

        if (args.Count > 0 && workingDir is null)
        {
            // Find a repository relative to the current directory (fileeditor needs its configuration).
            workingDir = _tryFindGitWorkingDir(_getCurrentDirectory());
        }

        return workingDir;
    }
}
