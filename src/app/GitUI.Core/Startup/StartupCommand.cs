namespace GitUI.Startup;

/// <summary>What the command line asks the app to do.</summary>
public enum StartupAction
{
    /// <summary>Open the main window (no arguments, or <c>browse</c>).</summary>
    Browse,

    /// <summary>A command the Avalonia app does not support yet.</summary>
    NotPorted,
}

/// <summary>The parsed command line.</summary>
/// <param name="Action">What to do.</param>
/// <param name="Command">The command name, or <see langword="null"/> without arguments.</param>
/// <param name="WorkingDirectory">The repository to open, if one was found.</param>
public sealed record StartupCommand(StartupAction Action, string? Command, string? WorkingDirectory);
