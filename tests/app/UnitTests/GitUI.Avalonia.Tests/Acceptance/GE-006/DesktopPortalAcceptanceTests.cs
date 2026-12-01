using GitUI.Avalonia.Platform;

namespace GitUI.AvaloniaTests.Acceptance.GE006;

/// <summary>
///  GE-006 AC2: the app starts on Linux with whatever the desktop's settings portal offers. A portal that does not
///  know a key answers with an error for that key; the other keys must still be read.
/// </summary>
[TestFixture]
public sealed class DesktopPortalAcceptanceTests
{
    private const string GnomeA11y = "org.gnome.desktop.a11y.interface";
    private const string GnomeInterface = "org.gnome.desktop.interface";
    private const string HighContrastKey = "high-contrast";
    private const string OverlayScrollingKey = "overlay-scrolling";

    // AC2: an unknown key (here the GNOME high-contrast key, which KDE's portal lacks) is skipped, and the
    // keys after it are still read.
    [Test]
    public async Task AC2_PortalKeyThatCannotBeRead_IsSkippedAndTheOtherKeysAreRead()
    {
        UnknownKeyPortal portal = new((GnomeA11y, HighContrastKey));
        portal.Values[(GnomeInterface, OverlayScrollingKey)] = true;
        using PortalDesktopSettings settings = new(portal, PortalDesktopSettings.DefaultTimeout);

        await settings.LoadAsync(CancellationToken.None);

        settings.Current.HighContrast.Should().BeFalse();
        settings.Current.OverlayScrollBars.Should().BeTrue();
    }

    private sealed class UnknownKeyPortal((string Namespace, string Key) unknown) : IPortalSettings
    {
        public event Action<string, string, object?>? SettingChanged
        {
            add { }
            remove { }
        }

        public Dictionary<(string Namespace, string Key), object?> Values { get; } = [];

        public Task ConnectAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<object?> ReadAsync(string settingNamespace, string key, CancellationToken cancellationToken)
            => (settingNamespace, key) == unknown
                ? Task.FromException<object?>(new InvalidOperationException("org.freedesktop.portal.Error.NotFound"))
                : Task.FromResult(Values.GetValueOrDefault((settingNamespace, key)));

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
