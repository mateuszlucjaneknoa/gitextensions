namespace GitUI.Avalonia.Platform;

/// <summary>The part of the freedesktop file manager service (<c>org.freedesktop.FileManager1</c>) the app uses.</summary>
public interface IFileManagerBus
{
    /// <summary>
    ///  Calls <c>ShowItems</c>: the file manager opens each item's folder with the item selected.
    /// </summary>
    /// <param name="uris">The <c>file://</c> addresses of the items.</param>
    /// <param name="cancellationToken">Cancels the wait for the reply.</param>
    /// <exception cref="FileManagerServiceMissingException">There is no session bus or no file manager service on it.</exception>
    Task ShowItemsAsync(IReadOnlyList<string> uris, CancellationToken cancellationToken);
}

/// <summary>The session bus or the file manager service is not there (as opposed to the call failing).</summary>
public sealed class FileManagerServiceMissingException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="FileManagerServiceMissingException"/> class.</summary>
    public FileManagerServiceMissingException(string message, Exception? inner = null)
        : base(message, inner)
    {
    }
}
