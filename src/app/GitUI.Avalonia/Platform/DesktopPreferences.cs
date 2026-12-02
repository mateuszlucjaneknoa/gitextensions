namespace GitUI.Avalonia.Platform;

/// <summary>A font named by the desktop: family and size in points.</summary>
/// <param name="Family">The family name.</param>
/// <param name="SizeInPoints">The size in points.</param>
public sealed record DesktopFont(string Family, double SizeInPoints);

/// <summary>The desktop settings the app follows that Avalonia does not report itself (design sheets §1.6, §2.3, §7.5).</summary>
/// <param name="HighContrast">Whether the user asked for high contrast.</param>
/// <param name="OverlayScrollBars">Whether scroll bars may hide until used (GNOME overlay scrolling).</param>
/// <param name="UiFont">The desktop's interface font, if it names one.</param>
/// <param name="MonospaceFont">The desktop's monospace font, if it names one.</param>
public sealed record DesktopPreferences(bool HighContrast, bool OverlayScrollBars, DesktopFont? UiFont, DesktopFont? MonospaceFont)
{
    /// <summary>Gets the preferences used until (or unless) the desktop answers: normal contrast, scroll bars always visible.</summary>
    public static DesktopPreferences Default { get; } = new(HighContrast: false, OverlayScrollBars: false, UiFont: null, MonospaceFont: null);
}

/// <summary>Reads the desktop preferences and reports their changes.</summary>
public interface IDesktopSettings : IDisposable
{
    /// <summary>Gets the current preferences; <see cref="DesktopPreferences.Default"/> until loaded.</summary>
    DesktopPreferences Current { get; }

    /// <summary>Raised, on any thread, when <see cref="Current"/> changes.</summary>
    event EventHandler? Changed;

    /// <summary>Loads the preferences and starts listening for changes. Never throws; never blocks the caller's thread.</summary>
    Task LoadAsync(CancellationToken cancellationToken);
}

/// <summary>Desktop settings for platforms where Avalonia reports what is needed, or nothing more is read.</summary>
public sealed class StaticDesktopSettings : IDesktopSettings
{
    /// <summary>Initializes a new instance of the <see cref="StaticDesktopSettings"/> class.</summary>
    public StaticDesktopSettings(DesktopPreferences preferences)
    {
        Current = preferences;
    }

    /// <inheritdoc/>
    public DesktopPreferences Current { get; private set; }

    /// <inheritdoc/>
    public event EventHandler? Changed;

    /// <summary>Replaces the preferences (macOS contrast from Avalonia, and tests).</summary>
    public void Update(DesktopPreferences preferences)
    {
        if (preferences != Current)
        {
            Current = preferences;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc/>
    public Task LoadAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <inheritdoc/>
    public void Dispose()
    {
    }
}

/// <summary>Reads the high-contrast preference the same way for the app and the askpass prompt.</summary>
internal static class HighContrastPreference
{
    /// <summary>Whether the desktop settings or the platform (macOS, Windows) ask for high contrast.</summary>
    public static bool IsHigh(DesktopPreferences preferences, global::Avalonia.Platform.IPlatformSettings? platformSettings)
        => preferences.HighContrast
            || platformSettings?.GetColorValues().ContrastPreference == global::Avalonia.Platform.ColorContrastPreference.High;
}
