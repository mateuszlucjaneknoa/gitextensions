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
    private const string SpawnErrorPrefix = "org.freedesktop.DBus.Error.Spawn.";

    /// <summary>How long connecting to the session bus may take before the service counts as missing.</summary>
    public static readonly TimeSpan DefaultConnectTimeout = TimeSpan.FromSeconds(2);

    private static readonly string[] MissingServiceErrors =
    [
        "org.freedesktop.DBus.Error.ServiceUnknown",
        "org.freedesktop.DBus.Error.NameHasNoOwner",
        "org.freedesktop.DBus.Error.UnknownMethod",
        "org.freedesktop.DBus.Error.UnknownObject",
        "org.freedesktop.DBus.Error.UnknownInterface",
    ];

    private readonly string? _address;
    private readonly TimeSpan _connectTimeout;

    /// <summary>Initializes a new instance of the <see cref="DBusFileManagerBus"/> class.</summary>
    /// <param name="address">The bus address; <see langword="null"/> for the session bus.</param>
    /// <param name="connectTimeout">The bound on connecting; <see langword="null"/> for <see cref="DefaultConnectTimeout"/>.</param>
    public DBusFileManagerBus(string? address = null, TimeSpan? connectTimeout = null)
    {
        _address = address;
        _connectTimeout = connectTimeout ?? DefaultConnectTimeout;
    }

    /// <summary>
    ///  Returns whether a D-Bus error means the file manager service cannot be used: it is not there, or the bus
    ///  could not start it (a stale service file gives <c>Spawn.*</c> errors).
    /// </summary>
    /// <param name="errorName">The error name of the reply.</param>
    public static bool IsServiceMissingError(string? errorName)
        => errorName is not null
            && (MissingServiceErrors.Contains(errorName) || errorName.StartsWith(SpawnErrorPrefix, StringComparison.Ordinal));

    /// <inheritdoc/>
    public async Task ShowItemsAsync(IReadOnlyList<string> uris, CancellationToken cancellationToken)
    {
        string address = _address ?? DBusAddress.Session ?? throw new FileManagerServiceMissingException("No D-Bus session bus.");
        using DBusConnection connection = new(address);
        try
        {
            await connection.ConnectAsync().AsTask().WaitAsync(_connectTimeout, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is TimeoutException || exception is not OperationCanceledException)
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
        catch (DBusErrorReplyException exception) when (IsServiceMissingError(exception.ErrorName))
        {
            throw new FileManagerServiceMissingException($"The file manager service is missing ({exception.ErrorName}).", exception);
        }
    }
}
