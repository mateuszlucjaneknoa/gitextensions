using System.Diagnostics;
using System.Globalization;

namespace GitUI.Avalonia.Platform;

/// <summary>
///  Linux desktop preferences from the settings portal, which Avalonia 12.2.1 does not read (design sheets §1.6,
///  §2.3, §7.5): contrast (<c>org.freedesktop.appearance contrast</c>, falling back to GNOME's
///  <c>high-contrast</c>), GNOME overlay scrolling and the interface and monospace fonts. Reading happens off the
///  caller's thread with a short timeout; until then, or without a portal, <see cref="DesktopPreferences.Default"/> applies.
/// </summary>
public sealed class PortalDesktopSettings : IDesktopSettings
{
    internal const string AppearanceNamespace = "org.freedesktop.appearance";
    internal const string ContrastKey = "contrast";
    internal const string GnomeA11yNamespace = "org.gnome.desktop.a11y.interface";
    internal const string HighContrastKey = "high-contrast";
    internal const string GnomeInterfaceNamespace = "org.gnome.desktop.interface";
    internal const string OverlayScrollingKey = "overlay-scrolling";
    internal const string FontNameKey = "font-name";
    internal const string MonospaceFontNameKey = "monospace-font-name";
    internal const string TextScalingFactorKey = "text-scaling-factor";

    /// <summary>The time the portal gets to answer before the defaults stay in place.</summary>
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(2);

    private const uint HighContrastValue = 1;

    private readonly IPortalSettings _portal;
    private readonly TimeSpan _timeout;
    private readonly Lock _lock = new();
    private readonly Dictionary<(string Namespace, string Key), object?> _values = [];
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="PortalDesktopSettings"/> class.</summary>
    public PortalDesktopSettings(IPortalSettings portal, TimeSpan timeout)
    {
        _portal = portal;
        _timeout = timeout;

        // Subscribed once, however often LoadAsync runs.
        _portal.SettingChanged += OnSettingChanged;
    }

    /// <inheritdoc/>
    public DesktopPreferences Current { get; private set; } = DesktopPreferences.Default;

    /// <inheritdoc/>
    public event EventHandler? Changed;

    private static IEnumerable<(string Namespace, string Key)> Keys =>
    [
        (AppearanceNamespace, ContrastKey),
        (GnomeA11yNamespace, HighContrastKey),
        (GnomeInterfaceNamespace, OverlayScrollingKey),
        (GnomeInterfaceNamespace, FontNameKey),
        (GnomeInterfaceNamespace, MonospaceFontNameKey),
        (GnomeInterfaceNamespace, TextScalingFactorKey),
    ];

    /// <inheritdoc/>
    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_timeout);
        try
        {
            // Off the caller's (UI) thread: connecting to the bus is synchronous in parts.
            await Task.Run(() => LoadCoreAsync(timeout.Token), timeout.Token).WaitAsync(timeout.Token).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // No bus, no portal, or too slow: keep the defaults.
            Trace.WriteLine($"Desktop settings portal not available: {ex.Message}");
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _portal.SettingChanged -= OnSettingChanged;
        _ = _portal.DisposeAsync().AsTask();
    }

    /// <summary>Parses a GNOME font name such as <c>Cantarell 11</c> or <c>Noto Sans Bold 10.5</c>.</summary>
    internal static DesktopFont? ParseFontName(string? fontName, double scalingFactor)
    {
        if (string.IsNullOrWhiteSpace(fontName))
        {
            return null;
        }

        string trimmed = fontName.Trim();
        int lastSpace = trimmed.LastIndexOf(' ');
        if (lastSpace <= 0
            || !double.TryParse(trimmed[(lastSpace + 1)..], NumberStyles.Float, CultureInfo.InvariantCulture, out double size)
            || size <= 0)
        {
            return null;
        }

        return new DesktopFont(trimmed[..lastSpace].Trim(), size * scalingFactor);
    }

    internal static DesktopPreferences Compute(IReadOnlyDictionary<(string Namespace, string Key), object?> values)
    {
        bool highContrast = values.GetValueOrDefault((AppearanceNamespace, ContrastKey)) switch
        {
            uint contrast => contrast == HighContrastValue,
            int contrast => contrast == HighContrastValue,
            _ => values.GetValueOrDefault((GnomeA11yNamespace, HighContrastKey)) is true,
        };

        bool overlay = values.GetValueOrDefault((GnomeInterfaceNamespace, OverlayScrollingKey)) is true;
        double scaling = values.GetValueOrDefault((GnomeInterfaceNamespace, TextScalingFactorKey)) is double factor and > 0 ? factor : 1;
        DesktopFont? uiFont = ParseFontName(values.GetValueOrDefault((GnomeInterfaceNamespace, FontNameKey)) as string, scaling);
        DesktopFont? monoFont = ParseFontName(values.GetValueOrDefault((GnomeInterfaceNamespace, MonospaceFontNameKey)) as string, scaling);
        return new DesktopPreferences(highContrast, overlay, uiFont, monoFont);
    }

    private async Task LoadCoreAsync(CancellationToken cancellationToken)
    {
        await _portal.ConnectAsync(cancellationToken).ConfigureAwait(false);
        foreach ((string ns, string key) in Keys)
        {
            object? value;
            try
            {
                value = await _portal.ReadAsync(ns, key, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
            {
                // The portal does not know this key (for example the GNOME keys on some desktops).
                value = null;
            }

            lock (_lock)
            {
                _values[(ns, key)] = value;
            }
        }

        Recompute();
    }

    private void OnSettingChanged(string settingNamespace, string key, object? value)
    {
        if (!Keys.Contains((settingNamespace, key)))
        {
            return;
        }

        lock (_lock)
        {
            _values[(settingNamespace, key)] = value;
        }

        Recompute();
    }

    private void Recompute()
    {
        DesktopPreferences preferences;
        lock (_lock)
        {
            preferences = Compute(_values);
        }

        if (preferences != Current)
        {
            Current = preferences;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
