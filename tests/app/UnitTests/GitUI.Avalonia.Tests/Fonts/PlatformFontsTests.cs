using GitCommands.Settings;
using GitExtensions.Extensibility;
using GitUI.Avalonia.Fonts;
using GitUI.Avalonia.Platform;

namespace GitUI.AvaloniaTests.Fonts;

[TestFixture]
public sealed class PlatformFontsTests
{
    private static readonly DesktopEnvironment _linux = new(DesktopPlatform.Linux);
    private static readonly DesktopEnvironment _macOS = new(DesktopPlatform.MacOS);

    [Test]
    public void Linux_should_use_the_desktop_fonts_and_size()
    {
        DesktopPreferences preferences = DesktopPreferences.Default with
        {
            UiFont = new DesktopFont("Cantarell", 11),
            MonospaceFont = new DesktopFont("Source Code Pro", 10),
        };

        PlatformFontSet fonts = PlatformFonts.Resolve(_linux, preferences, null, null, null, null);

        fonts.Ui.Should().Be(new ResolvedFont("Cantarell", PlatformFonts.PointsToPixels(11)));
        fonts.Commit.Should().Be(fonts.Ui);
        fonts.Monospace.Family.Should().Be("Source Code Pro");
        fonts.Monospace.Size.Should().Be(fonts.Ui.Size);
        fonts.Diff.Size.Should().BeApproximately(fonts.Ui.Size * PlatformFonts.DiffRatio, 0.001);
    }

    [Test]
    public void Linux_without_desktop_fonts_should_use_the_fontconfig_aliases_at_9pt()
    {
        PlatformFontSet fonts = PlatformFonts.Resolve(_linux, DesktopPreferences.Default, null, null, null, null);

        fonts.Ui.Should().Be(new ResolvedFont("sans-serif", 12));
        fonts.Monospace.Family.Should().Be("monospace");
    }

    [Test]
    public void MacOS_should_use_the_system_font_at_13pt_and_SF_Mono()
    {
        PlatformFontSet fonts = PlatformFonts.Resolve(_macOS, DesktopPreferences.Default with { UiFont = new DesktopFont("Ignored", 20) }, null, null, null, null);

        fonts.Ui.Family.Should().Be(PlatformFonts.SystemDefaultFamily);
        fonts.Ui.Size.Should().BeApproximately(17.333, 0.001);
        fonts.Monospace.Family.Should().StartWith("SF Mono");
    }

    [Test]
    public void A_font_chosen_in_settings_should_win()
    {
        FontDescriptor chosen = new("DejaVu Sans", 12, Bold: true);

        PlatformFontSet fonts = PlatformFonts.Resolve(_linux, DesktopPreferences.Default, chosen, null, null, new FontDescriptor("Hack", 9));

        fonts.Ui.Should().Be(new ResolvedFont("DejaVu Sans", 16, Bold: true));
        fonts.Commit.Should().Be(fonts.Ui);
        fonts.Diff.Should().Be(new ResolvedFont("Hack", 12));
    }
}
