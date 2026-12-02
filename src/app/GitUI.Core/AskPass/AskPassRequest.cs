using System.Diagnostics.CodeAnalysis;
using GitCommands;

namespace GitUI.AskPass;

/// <summary>
///  A prompt request from ssh or git, which run the askpass program with the prompt as its only argument (no shell)
///  and read the answer from its standard output.
/// </summary>
/// <param name="Prompt">The prompt text from ssh or git.</param>
/// <param name="Mode">What the prompt asks for.</param>
public sealed record AskPassRequest(string Prompt, AskPassMode Mode)
{
    /// <summary>The OpenSSH variable that selects the kind of prompt.</summary>
    public const string PromptModeVariable = "SSH_ASKPASS_PROMPT";

    /// <summary>The <see cref="PromptModeVariable"/> value of a Yes/No question.</summary>
    public const string ConfirmPromptMode = "confirm";

    /// <summary>The <see cref="PromptModeVariable"/> value of a notice.</summary>
    public const string NoticePromptMode = "none";

    /// <summary>The start of git's user-name prompt (<c>Username for '…': </c>; git does not translate it).</summary>
    public const string UserNamePromptStart = "Username";

    /// <summary>The part of ssh's unknown-host-key question that asks for yes or no (<c>(yes/no/[fingerprint])?</c>).</summary>
    public const string HostKeyQuestion = "(yes/no";

    /// <summary>
    ///  Returns the request when the app was started as an askpass program: the marker
    ///  (<see cref="EnvironmentConfiguration.AskPassMarkerVariable"/>) is set, there is exactly one argument with
    ///  whitespace in it (every ssh and git prompt has some, no app command has any), and standard output is
    ///  redirected (ssh and git read it through a pipe). A hook, editor or terminal started by git or the app inherits
    ///  the marker, so a normal start with it set must not become a prompt.
    /// </summary>
    /// <param name="args">The command-line arguments after the executable.</param>
    /// <param name="getEnvironmentVariable">Reads an environment variable.</param>
    /// <param name="isOutputRedirected">Whether standard output is redirected.</param>
    /// <param name="request">The request, when the method returns <see langword="true"/>.</param>
    public static bool TryCreate(
        IReadOnlyList<string> args,
        Func<string, string?> getEnvironmentVariable,
        bool isOutputRedirected,
        [NotNullWhen(true)] out AskPassRequest? request)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(getEnvironmentVariable);
        request = null;
        if (!isOutputRedirected
            || args.Count != 1
            || !args[0].Any(char.IsWhiteSpace)
            || getEnvironmentVariable(EnvironmentConfiguration.AskPassMarkerVariable) != EnvironmentConfiguration.AskPassMarkerValue)
        {
            return false;
        }

        string prompt = args[0];
        request = new AskPassRequest(prompt, GetMode(prompt, getEnvironmentVariable(PromptModeVariable)));
        return true;
    }

    /// <summary>Returns the kind of prompt for <paramref name="prompt"/> and the value of <see cref="PromptModeVariable"/>.</summary>
    public static AskPassMode GetMode(string prompt, string? promptMode)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        if (string.Equals(promptMode, ConfirmPromptMode, StringComparison.Ordinal))
        {
            return AskPassMode.Confirm;
        }

        if (string.Equals(promptMode, NoticePromptMode, StringComparison.Ordinal))
        {
            return AskPassMode.Notice;
        }

        // ssh sends the host-key question as a text prompt (the mode is unset) and wants "yes" typed back.
        if (prompt.Contains(HostKeyQuestion, StringComparison.Ordinal))
        {
            return AskPassMode.HostKey;
        }

        return prompt.StartsWith(UserNamePromptStart, StringComparison.Ordinal) ? AskPassMode.Text : AskPassMode.Secret;
    }
}
