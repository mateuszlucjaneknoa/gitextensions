using GitCommands;
using GitExtensions.Extensibility.UI;

namespace GitUI;

/// <summary>
///  The message for a command of the WinForms app that the Avalonia app does not have yet. English: a temporary text
///  until the commands are ported, so it has no translation key (D76).
/// </summary>
public static class NotPorted
{
    /// <summary>The message; <c>{0}</c> is the command (a command-line verb or a menu item's text).</summary>
    public const string MessageFormat = "The command \"{0}\" is not available in the Avalonia version of Git Extensions yet.";

    /// <summary>Returns the message for <paramref name="command"/>.</summary>
    public static string Message(string? command) => string.Format(MessageFormat, command);

    /// <summary>Tells the user that <paramref name="command"/> is not ported yet.</summary>
    public static Task ShowAsync(IMessageBoxService messageBoxes, object? owner, string? command)
    {
        ArgumentNullException.ThrowIfNull(messageBoxes);
        return messageBoxes.ShowAsync(owner, Message(command), AppSettings.ApplicationName, MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
