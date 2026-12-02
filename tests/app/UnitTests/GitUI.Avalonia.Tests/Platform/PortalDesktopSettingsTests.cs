using System.Diagnostics;
using GitUI.Avalonia.Platform;

namespace GitUI.AvaloniaTests.Platform;

[TestFixture]
public sealed class PortalDesktopSettingsTests
{
    private const string Appearance = "org.freedesktop.appearance";
    private const string GnomeA11y = "org.gnome.desktop.a11y.interface";
    private const string GnomeInterface = "org.gnome.desktop.interface";
    private static readonly TimeSpan _shortTimeout = TimeSpan.FromMilliseconds(200);

    private static async Task<PortalDesktopSettings> LoadAsync(FakePortalSettings portal)
    {
        PortalDesktopSettings settings = new(portal, PortalDesktopSettings.DefaultTimeout);
        await settings.LoadAsync(CancellationToken.None);
        return settings;
    }

    [Test]
    public async Task High_contrast_should_come_from_the_appearance_portal()
    {
        using PortalDesktopSettings settings = await LoadAsync(new FakePortalSettings().With(Appearance, "contrast", 1u));

        settings.Current.HighContrast.Should().BeTrue();
    }

    [Test]
    public async Task Normal_contrast_in_the_portal_should_win_over_the_GNOME_key()
    {
        using PortalDesktopSettings settings = await LoadAsync(new FakePortalSettings()
            .With(Appearance, "contrast", 0u)
            .With(GnomeA11y, "high-contrast", true));

        settings.Current.HighContrast.Should().BeFalse();
    }

    [Test]
    public async Task High_contrast_should_fall_back_to_the_GNOME_key()
    {
        using PortalDesktopSettings settings = await LoadAsync(new FakePortalSettings().With(GnomeA11y, "high-contrast", true));

        settings.Current.HighContrast.Should().BeTrue();
    }

    [TestCase(true, true)]
    [TestCase(false, false)]
    [TestCase(null, false)]
    public async Task Overlay_scroll_bars_should_follow_GNOME_and_default_to_always_visible(bool? overlayScrolling, bool expected)
    {
        using PortalDesktopSettings settings = await LoadAsync(new FakePortalSettings().With(GnomeInterface, "overlay-scrolling", overlayScrolling));

        settings.Current.OverlayScrollBars.Should().Be(expected);
    }

    [Test]
    public async Task Fonts_should_come_from_GNOME_font_names_and_the_text_scaling_factor()
    {
        using PortalDesktopSettings settings = await LoadAsync(new FakePortalSettings()
            .With(GnomeInterface, "font-name", "Noto Sans  10")
            .With(GnomeInterface, "monospace-font-name", "Source Code Pro 10")
            .With(GnomeInterface, "text-scaling-factor", 1.5));

        settings.Current.UiFont.Should().Be(new DesktopFont("Noto Sans", 15));
        settings.Current.MonospaceFont.Should().Be(new DesktopFont("Source Code Pro", 15));
    }

    [TestCase("Cantarell 11", "Cantarell", 11)]
    [TestCase("Noto Sans Bold 10.5", "Noto Sans Bold", 10.5)]
    public void ParseFontName_should_split_family_and_size(string fontName, string family, double size)
    {
        PortalDesktopSettings.ParseFontName(fontName, scalingFactor: 1).Should().Be(new DesktopFont(family, size));
    }

    [TestCase("")]
    [TestCase("Cantarell")]
    [TestCase("Cantarell big")]
    public void ParseFontName_should_reject_names_without_a_size(string fontName)
    {
        PortalDesktopSettings.ParseFontName(fontName, scalingFactor: 1).Should().BeNull();
    }

    [Test]
    public async Task A_change_signal_should_update_the_preferences_and_raise_Changed()
    {
        FakePortalSettings portal = new();
        using PortalDesktopSettings settings = await LoadAsync(portal);
        int changes = 0;
        settings.Changed += (_, _) => changes++;

        portal.Raise(Appearance, "contrast", 1u);
        portal.Raise("org.example.unrelated", "key", true);

        settings.Current.HighContrast.Should().BeTrue();
        changes.Should().Be(1);
    }

    [Test]
    public async Task No_portal_should_keep_the_defaults()
    {
        FakePortalSettings portal = new() { Connect = _ => throw new InvalidOperationException("No D-Bus session bus.") };

        using PortalDesktopSettings settings = await LoadAsync(portal);

        settings.Current.Should().Be(DesktopPreferences.Default);
    }

    [Test]
    public async Task A_portal_that_never_answers_should_time_out_and_keep_the_defaults()
    {
        FakePortalSettings portal = new() { Connect = token => Task.Delay(Timeout.Infinite, token) };
        using PortalDesktopSettings settings = new(portal, _shortTimeout);
        Stopwatch stopwatch = Stopwatch.StartNew();

        await settings.LoadAsync(CancellationToken.None);

        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(5));
        settings.Current.Should().Be(DesktopPreferences.Default);
    }

    [Test]
    public async Task Dispose_should_dispose_the_portal()
    {
        FakePortalSettings portal = new();
        PortalDesktopSettings settings = await LoadAsync(portal);

        settings.Dispose();

        portal.Disposed.Should().BeTrue();
    }
}
