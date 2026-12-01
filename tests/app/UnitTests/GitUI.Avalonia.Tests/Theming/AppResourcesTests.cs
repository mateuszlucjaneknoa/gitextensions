using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Media;
using Avalonia.Styling;
using GitExtUtils.GitUI.Theming;
using GitUI.Avalonia.Fonts;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Theming;
using GitUI.Theming;

using DrawingColor = System.Drawing.Color;
using MediaColor = Avalonia.Media.Color;

namespace GitUI.AvaloniaTests.Theming;

[TestFixture]
public sealed class AppResourcesTests
{
    private static ThemeSettings DefaultLight => new(Theme.CreateDefaultTheme(), Theme.CreateDefaultTheme(), [], useSystemVisualStyle: true);

    private static MediaColor ColorOf(ResourceDictionary resources, string key)
        => ((ISolidColorBrush)resources[key]!).Color;

    [AvaloniaTest]
    public void ApplyTheme_should_fill_the_Simple_theme_keys_from_the_system_colours()
    {
        ResourceDictionary resources = new();
        ThemeSettings settings = DefaultLight;

        ThemeVariant variant = AppResources.ApplyTheme(resources, settings, highContrast: false);

        variant.Should().Be(ThemeVariant.Light);
        ColorOf(resources, "ThemeBackgroundBrush").Should().Be(AppResources.ToMedia(ThemeSystemColors.Resolve(settings, KnownColor.Control)));
        ColorOf(resources, "ThemeForegroundBrush").Should().Be(AppResources.ToMedia(ThemeSystemColors.Resolve(settings, KnownColor.ControlText)));
        resources["ThemeAccentColor"].Should().Be(AppResources.ToMedia(ThemeSystemColors.Resolve(settings, KnownColor.Highlight)));
    }

    [AvaloniaTest]
    public void ApplyTheme_should_provide_a_brush_for_every_AppColor_and_system_colour()
    {
        ResourceDictionary resources = new();

        AppResources.ApplyTheme(resources, DefaultLight, highContrast: false);

        foreach (AppColor name in Theme.AppColorNames)
        {
            resources.ContainsKey(AppResources.AppColorPrefix + name).Should().BeTrue(name.ToString());
        }

        resources.ContainsKey(AppResources.SysColorPrefix + KnownColor.Window).Should().BeTrue();
        resources.ContainsKey(AppResources.SysColorPrefix + KnownColor.GrayText).Should().BeTrue();
    }

    [AvaloniaTest]
    public void ApplyTheme_with_high_contrast_should_raise_text_to_7_to_1_and_leave_disabled_text()
    {
        Dictionary<KnownColor, DrawingColor> sysColors = new()
        {
            [KnownColor.Control] = DrawingColor.FromArgb(0xF0, 0xF0, 0xF0),
            [KnownColor.ControlText] = DrawingColor.FromArgb(0x80, 0x80, 0x80),
            [KnownColor.Window] = DrawingColor.White,
            [KnownColor.GrayText] = DrawingColor.FromArgb(0xA0, 0xA0, 0xA0),
        };
        Theme lowContrast = new(new Dictionary<AppColor, DrawingColor> { [AppColor.PanelBackground] = DrawingColor.White }, sysColors, new ThemeId("low"));
        ResourceDictionary resources = new();

        AppResources.ApplyTheme(resources, new ThemeSettings(lowContrast, lowContrast, [], false), highContrast: true);

        MediaColor foreground = ColorOf(resources, "ThemeForegroundBrush");
        ContrastAdjuster.ContrastRatio(DrawingColor.FromArgb(foreground.R, foreground.G, foreground.B), sysColors[KnownColor.Control])
            .Should().BeGreaterThanOrEqualTo(ContrastAdjuster.NormalTextRatio);
        MediaColor grayText = ColorOf(resources, AppResources.SysColorPrefix + KnownColor.GrayText);
        ContrastAdjuster.ContrastRatio(DrawingColor.FromArgb(grayText.R, grayText.G, grayText.B), DrawingColor.White)
            .Should().BeGreaterThanOrEqualTo(ContrastAdjuster.SecondaryTextRatio);
        ColorOf(resources, "ThemeForegroundLowBrush").Should().Be(AppResources.ToMedia(sysColors[KnownColor.GrayText]), "disabled text keeps its colour");
    }

    [AvaloniaTest]
    public void ApplyDesktop_should_set_fonts_and_the_scroll_bar_behaviour()
    {
        ResourceDictionary resources = new();
        ResolvedFont ui = new("Cantarell", 14);
        PlatformFontSet fonts = new(ui, ui, new ResolvedFont("monospace", 14), new ResolvedFont("monospace", 15.5));

        AppResources.ApplyDesktop(resources, fonts, DesktopPreferences.Default with { OverlayScrollBars = true });

        resources[AppResources.UiFontFamilyKey].Should().Be(FontFamily.Parse("Cantarell"));
        resources[AppResources.UiFontSizeKey].Should().Be(14.0);
        resources[AppResources.DiffFontSizeKey].Should().Be(15.5);
        resources[AppResources.AllowAutoHideScrollBarsKey].Should().Be(true);
    }

    [AvaloniaTest]
    public void The_dark_theme_file_should_give_a_dark_variant()
    {
        Helpers.AppThemes.Pin(ThemeId.DefaultDark);

        global::Avalonia.Application.Current!.RequestedThemeVariant.Should().Be(ThemeVariant.Dark);
        Helpers.AppThemes.Pin(ThemeId.DefaultLight);
    }
}
