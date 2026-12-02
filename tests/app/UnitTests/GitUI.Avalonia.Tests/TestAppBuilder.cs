using Avalonia;
using Avalonia.Headless;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Avalonia.Themes.Simple;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Theming;
using GitUI.AvaloniaTests;
using GitUI.AvaloniaTests.Helpers;

[assembly: AvaloniaTestApplication(typeof(TestAppBuilder))]

namespace GitUI.AvaloniaTests;

/// <summary>
///  The headless Avalonia application of the tests: Skia rendering and a bundled font (tests only), so that
///  rendering does not depend on the machine's fonts. The app itself uses the platform font.
/// </summary>
public sealed class TestAppBuilder
{
    /// <summary>The bundled font of the tests.</summary>
    public const string InterFontFamily = "avares://Avalonia.Fonts.Inter/Assets#Inter";
    private const string GitExtensionsStylesUri = "avares://GitUI.Avalonia/Styles/GitExtensionsStyles.axaml";

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<TestApplication>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .WithInterFont()
            .With(new FontManagerOptions { DefaultFamilyName = InterFontFamily });

    private sealed class TestApplication : Application
    {
        public override void Initialize()
        {
            Styles.Add(new SimpleTheme());
            Styles.Add(new StyleInclude(new Uri("avares://GitUI.AvaloniaTests")) { Source = new Uri(GitExtensionsStylesUri) });

            // The app's styles take the font from these resources; tests pin Inter (AppThemes.Pin keeps it).
            AppResources.ApplyDesktop(Resources, AppThemes.TestFonts, DesktopPreferences.Default);
        }
    }
}
