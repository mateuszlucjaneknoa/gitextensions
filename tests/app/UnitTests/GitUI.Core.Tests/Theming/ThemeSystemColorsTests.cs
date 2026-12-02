using GitExtUtils.GitUI.Theming;
using GitUI.Theming;

namespace GitUITests.Theming;

[TestFixture]
public sealed class ThemeSystemColorsTests
{
    private static readonly Theme _invariant = new(
        new Dictionary<AppColor, Color>(),
        new Dictionary<KnownColor, Color> { [KnownColor.Control] = Color.FromArgb(0xf0, 0xf0, 0xf0) },
        ThemeId.DefaultLight);

    private static Theme Dark(Dictionary<KnownColor, Color>? sysColors = null)
        => new(new Dictionary<AppColor, Color> { [AppColor.PanelBackground] = Color.FromArgb(0x32, 0x32, 0x32) }, sysColors ?? [], ThemeId.DefaultDark);

    [Test]
    public void The_built_in_light_theme_should_take_the_colours_of_invariant_css()
    {
        Theme light = Theme.CreateDefaultTheme();

        ThemeSystemColors.Resolve(new ThemeSettings(light, _invariant, [], true), KnownColor.Control).Should().Be(Color.FromArgb(0xf0, 0xf0, 0xf0));
    }

    [Test]
    public void A_dark_theme_without_system_colours_should_take_the_Windows_dark_palette()
    {
        ThemeSystemColors.Resolve(new ThemeSettings(Dark(), _invariant, [], false), KnownColor.Control).Should().Be(Color.FromArgb(0x20, 0x20, 0x20));
        ThemeSystemColors.Resolve(new ThemeSettings(Dark(), _invariant, [], false), KnownColor.WindowText).Should().Be(Color.FromArgb(0xf0, 0xf0, 0xf0));
    }

    [Test]
    public void A_colour_set_by_the_theme_file_should_win()
    {
        Theme dark = Dark(new Dictionary<KnownColor, Color> { [KnownColor.Control] = Color.Red });

        ThemeSystemColors.Resolve(new ThemeSettings(dark, _invariant, [], false), KnownColor.Control).Should().Be(Color.Red);
    }
}
