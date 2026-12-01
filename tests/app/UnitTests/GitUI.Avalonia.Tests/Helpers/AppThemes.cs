using Avalonia;
using Avalonia.Styling;
using GitExtUtils.GitUI.Theming;
using GitUI.Avalonia.Fonts;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Theming;
using GitUI.Theming;

namespace GitUI.AvaloniaTests.Helpers;

/// <summary>Pins the theme of a headless test (D57): screenshots never depend on the machine's light/dark setting or fonts.</summary>
public static class AppThemes
{
    /// <summary>Gets the bundled test font (Inter) at the WinForms base of 9 pt, for every text role.</summary>
    public static PlatformFontSet TestFonts { get; } = CreateTestFonts();

    /// <summary>Loads <paramref name="themeId"/> from the app's own Themes folder (the test output) and applies it.</summary>
    public static ThemeSettings Pin(ThemeId themeId, bool highContrast = false)
    {
        Application application = Application.Current ?? throw new InvalidOperationException("No Avalonia application.");
        ThemePathProvider paths = new(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory));
        ThemeRepository repository = new(new ThemePersistence(new ThemeLoader(new ThemeCssUrlResolver(paths), new ThemeFileReader())), paths);
        ThemeLoadResult result = ThemeSelection.Load(repository, themeId, [], systemPrefersDark: false);
        result.Error.Should().BeNull();
        ThemeVariant variant = AppResources.ApplyTheme(application.Resources, result.Settings, highContrast);
        application.RequestedThemeVariant = variant;
        AppResources.ApplyDesktop(application.Resources, TestFonts, DesktopPreferences.Default);
        return result.Settings;
    }

    private static PlatformFontSet CreateTestFonts()
    {
        ResolvedFont inter = new(TestAppBuilder.InterFontFamily, PlatformFonts.PointsToPixels(9));
        return new PlatformFontSet(inter, inter, inter, inter with { Size = inter.Size * PlatformFonts.DiffRatio });
    }
}
