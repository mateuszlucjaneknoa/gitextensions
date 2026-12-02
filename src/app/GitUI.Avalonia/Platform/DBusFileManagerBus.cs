using Tmds.DBus.Protocol;

namespace GitUI.Avalonia.Platform;

/// <summary>The file manager service over the session D-Bus; one short-lived connection per call.</summary>
public sealed class DBusFileManagerBus : IFileManagerBus
{
    private const string Destination = "org.freedesktop.FileManager1";
    private const string ObjectPath = "/org/freedesktop/FileManager1";
    private const string Interface = "org.freedesktop.FileManager1";
    private const string ShowItemsMethod = "ShowItems";
    private const string ArrayOfStringAndString = "ass";
    private static readonly string[] MissingServiceErrors =
    [
        "org.freedesktop.DBus.Error.ServiceUnknown",
        "org.freedesktop.DBus.Error.NameHasNoOwner",
        "org.freedesktop.DBus.Error.UnknownMethod",
        "org.freedesktop.DBus.Error.UnknownObject",
        "org.freedesktop.DBus.Error.UnknownInterface",
    ];

    /// <inheritdoc/>
    public async Task ShowItemsAsync(IReadOnlyList<string> uris, CancellationToken cancellationToken)
    {
        string address = DBusAddress.Session ?? throw new FileManagerServiceMissingException("No D-Bus session bus.");
        using DBusConnection connection = new(address);
        try
        {
            await connection.ConnectAsync().AsTask().WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new FileManagerServiceMissingException("Could not connect to the D-Bus session bus.", exception);
        }

        MessageBuffer message;
        using (MessageWriter writer = connection.GetMessageWriter())
        {
            writer.WriteMethodCallHeader(Destination, ObjectPath, Interface, ShowItemsMethod, ArrayOfStringAndString, MessageFlags.None);
            writer.WriteArray(uris);
            writer.WriteString(string.Empty);
            message = writer.CreateMessage();
        }

        try
        {
            await connection.CallMethodAsync(message).WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DBusErrorReplyException exception) when (MissingServiceErrors.Contains(exception.ErrorName))
        {
            throw new FileManagerServiceMissingException($"The file manager service is missing ({exception.ErrorName}).", exception);
        }
    }
}
