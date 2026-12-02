using Avalonia.Controls;
using Avalonia.Media;
using GitCommands.Settings;
using GitUI.Avalonia.AskPass;
using GitUI.Avalonia.Platform;

namespace GitUI.AvaloniaTests.AskPass;

/// <summary>The askpass prompt follows the desktop's high-contrast preference like the app (D50).</summary>
[TestFixture]
public sealed class AskPassApplicationTests
{
    private static readonly DesktopEnvironment Linux = new(DesktopPlatform.Linux);

    [Test]
    public void High_contrast_from_the_desktop_should_change_the_applied_theme()
    {
        IDesktopSettings normal = new StaticDesktopSettings(DesktopPreferences.Default);
        IDesktopSettings high = new StaticDesktopSettings(DesktopPreferences.Default with { HighContrast = true });
        ResourceDictionary plain = [];
        ResourceDictionary contrast = [];

        foreach (bool prefersDark in new[] { false, true })
        {
            AskPassApplication.ApplyLook(plain, Linux, normal.Current, prefersDark, platformSettings: null);
            AskPassApplication.ApplyLook(contrast, Linux, high.Current, prefersDark, platformSettings: null);

            ((SolidColorBrush)contrast["ThemeBorderMidBrush"]!).Color
                .Should().Be(((SolidColorBrush)contrast["ThemeForegroundBrush"]!).Color, "high contrast draws borders in the text colour");
            ((SolidColorBrush)plain["ThemeBorderMidBrush"]!).Color
                .Should().NotBe(((SolidColorBrush)plain["ThemeForegroundBrush"]!).Color);
        }
    }

    [Test]
    public void The_platform_contrast_preference_should_count_too()
    {
        HighContrastPreference.IsHigh(DesktopPreferences.Default, platformSettings: null).Should().BeFalse();
        HighContrastPreference.IsHigh(DesktopPreferences.Default with { HighContrast = true }, platformSettings: null).Should().BeTrue();
    }
}
