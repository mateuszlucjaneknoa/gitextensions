namespace GitUI.AskPass;

/// <summary>The outcome of an askpass prompt: the exit code and the answer to print, if any.</summary>
/// <param name="ExitCode">0 for OK or Yes, <see cref="CancelledExitCode"/> otherwise.</param>
/// <param name="Answer">The text to write to standard output, or <see langword="null"/> to write nothing.</param>
public sealed record AskPassResult(int ExitCode, string? Answer)
{
    /// <summary>The exit code of an accepted prompt.</summary>
    public const int AcceptedExitCode = 0;

    /// <summary>The exit code of a cancelled or declined prompt, or of a failure: ssh and git then give up.</summary>
    public const int CancelledExitCode = 1;

    /// <summary>Gets the result of a cancelled, declined or closed prompt.</summary>
    public static AskPassResult Cancelled { get; } = new(CancelledExitCode, null);

    /// <summary>Returns the result of an accepted prompt that prints <paramref name="answer"/> (or nothing).</summary>
    public static AskPassResult Accepted(string? answer) => new(AcceptedExitCode, answer);
}
