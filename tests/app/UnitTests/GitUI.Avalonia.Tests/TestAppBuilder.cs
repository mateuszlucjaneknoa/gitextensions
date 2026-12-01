using Avalonia;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Themes.Simple;
using GitUI.AvaloniaTests;

[assembly: AvaloniaTestApplication(typeof(TestAppBuilder))]

namespace GitUI.AvaloniaTests;

/// <summary>
///  The headless Avalonia application of the tests: Skia rendering and a bundled font (tests only), so that
///  rendering does not depend on the machine's fonts. The app itself uses the platform font.
/// </summary>
public sealed class TestAppBuilder
{
    private const string InterFontFamily = "avares://Avalonia.Fonts.Inter/Assets#Inter";

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<TestApplication>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .WithInterFont()
            .With(new FontManagerOptions { DefaultFamilyName = InterFontFamily });

    private sealed class TestApplication : Application
    {
        public override void Initialize() => Styles.Add(new SimpleTheme());
    }
}
