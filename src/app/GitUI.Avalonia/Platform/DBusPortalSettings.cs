using Tmds.DBus.Protocol;

namespace GitUI.Avalonia.Platform;

/// <summary>The settings portal over the session D-Bus (<c>org.freedesktop.portal.Desktop</c>).</summary>
public sealed class DBusPortalSettings : IPortalSettings
{
    private const string Destination = "org.freedesktop.portal.Desktop";
    private const string ObjectPath = "/org/freedesktop/portal/desktop";
    private const string Interface = "org.freedesktop.portal.Settings";
    private const string ReadOneMethod = "ReadOne";
    private const string ReadMethod = "Read";
    private const string SettingChangedSignal = "SettingChanged";
    private const string TwoStrings = "ss";
    private const string UnknownMethodError = "org.freedesktop.DBus.Error.UnknownMethod";
    private const string NotFoundError = "org.freedesktop.portal.Error.NotFound";

    private DBusConnection? _connection;
    private IDisposable? _subscription;
    private bool _readOneMissing;

    /// <inheritdoc/>
    public event Action<string, string, object?>? SettingChanged;

    /// <inheritdoc/>
    public async Task ConnectAsync(CancellationToken cancellationToken)
    {
        string address = DBusAddress.Session ?? throw new InvalidOperationException("No D-Bus session bus.");
        DBusConnection connection = new(address);
        try
        {
            await connection.ConnectAsync().AsTask().WaitAsync(cancellationToken).ConfigureAwait(false);
            IDisposable subscription = await connection.WatchSignalAsync(
                Destination,
                ObjectPath,
                Interface,
                SettingChangedSignal,
                static (Message message, object? state) =>
                {
                    Reader reader = message.GetBodyReader();
                    return (reader.ReadString(), reader.ReadString(), ToObject(reader.ReadVariantValue()));
                },
                (Notification<(string Namespace, string Key, object? Value)> notification) =>
                {
                    if (notification.HasValue)
                    {
                        (string ns, string key, object? value) = notification.Value;
                        SettingChanged?.Invoke(ns, key, value);
                    }
                },
                ObserverFlags.None,
                emitOnCapturedContext: false,
                this).AsTask().WaitAsync(cancellationToken).ConfigureAwait(false);

            await DisposeAsync().ConfigureAwait(false);
            _connection = connection;
            _subscription = subscription;
        }
        catch
        {
            // Timed out or failed: do not leave a half-open connection behind (disposing also ends a pending connect).
            connection.Dispose();
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<object?> ReadAsync(string settingNamespace, string key, CancellationToken cancellationToken)
    {
        DBusConnection connection = _connection ?? throw new InvalidOperationException("Not connected.");
        try
        {
            if (!_readOneMissing)
            {
                try
                {
                    return await CallAsync(connection, ReadOneMethod, settingNamespace, key, cancellationToken).ConfigureAwait(false);
                }
                catch (DBusErrorReplyException ex) when (ex.ErrorName == UnknownMethodError)
                {
                    // Portal versions before 2 only have Read, which wraps the value in one more variant.
                    _readOneMissing = true;
                }
            }

            return await CallAsync(connection, ReadMethod, settingNamespace, key, cancellationToken).ConfigureAwait(false);
        }
        catch (DBusErrorReplyException ex) when (ex.ErrorName == NotFoundError)
        {
            return null;
        }
    }

    /// <inheritdoc/>
    public ValueTask DisposeAsync()
    {
        _subscription?.Dispose();
        _connection?.Dispose();
        _subscription = null;
        _connection = null;
        return ValueTask.CompletedTask;
    }

    private static async Task<object?> CallAsync(DBusConnection connection, string method, string settingNamespace, string key, CancellationToken cancellationToken)
    {
        MessageBuffer message;
        using (MessageWriter writer = connection.GetMessageWriter())
        {
            writer.WriteMethodCallHeader(Destination, ObjectPath, Interface, method, TwoStrings, MessageFlags.None);
            writer.WriteString(settingNamespace);
            writer.WriteString(key);
            message = writer.CreateMessage();
        }

        return await connection.CallMethodAsync(
            message,
            static (Message reply, object? state) => ToObject(reply.GetBodyReader().ReadVariantValue()),
            null).WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    private static object? ToObject(VariantValue value) => value.Type switch
    {
        VariantValueType.Variant => ToObject(value.GetVariantValue()),
        VariantValueType.Bool => value.GetBool(),
        VariantValueType.UInt32 => value.GetUInt32(),
        VariantValueType.Int32 => value.GetInt32(),
        VariantValueType.Double => value.GetDouble(),
        VariantValueType.String => value.GetString(),
        _ => null,
    };
}
