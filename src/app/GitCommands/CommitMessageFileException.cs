namespace GitCommands;

/// <summary>
///  Thrown by <see cref="CommitMessageManager"/> when a commit message or amend-state file cannot be read or written.
///  The caller shows <see cref="Exception.Message"/> under <see cref="Title"/> to the user.
/// </summary>
public sealed class CommitMessageFileException : IOException
{
    public CommitMessageFileException(string title, string message, Exception innerException)
        : base(message, innerException)
    {
        Title = title;
    }

    /// <summary>
    ///  Gets the title of the failed operation, for example "Cannot save commit message".
    /// </summary>
    public string Title { get; }
}
