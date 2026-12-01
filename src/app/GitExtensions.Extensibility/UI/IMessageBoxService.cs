namespace GitExtensions.Extensibility.UI;

/// <summary>
///  Shows message boxes. Implemented by each front end and obtained from <see cref="Git.IGitUICommands"/>
///  (an <see cref="IServiceProvider"/>).
/// </summary>
/// <remarks>
///  Callers name the button roles only. The front end lays the buttons out in the platform's order,
///  maps the requested default result to the matching button, and styles a destructive action;
///  a destructive action is never the default button.
/// </remarks>
public interface IMessageBoxService
{
    /// <summary>
    ///  Shows a message box and returns the button the user chose.
    /// </summary>
    /// <param name="owner">The opaque owner window provided by the front end, or <see langword="null"/> for the active window.</param>
    /// <param name="text">The message.</param>
    /// <param name="caption">The caption.</param>
    /// <param name="buttons">The buttons to show.</param>
    /// <param name="icon">The kind of message.</param>
    /// <param name="defaultResult">The button that is the default, by its result; <see cref="MessageBoxResult.None"/> for the platform default.</param>
    /// <param name="isDestructive">Whether the affirmative button performs a destructive action.</param>
    /// <returns>The button the user chose, or <see cref="MessageBoxResult.None"/> if the box was closed without a choice.</returns>
    Task<MessageBoxResult> ShowAsync(
        object? owner,
        string text,
        string caption,
        MessageBoxButtons buttons,
        MessageBoxIcon icon,
        MessageBoxResult defaultResult = MessageBoxResult.None,
        bool isDestructive = false);
}
