using System.Diagnostics;
using Avalonia;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Platform;
using Avalonia.Themes.Simple;
using GitUI.AskPass;
using GitUI.Avalonia.Fonts;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Theming;
using GitUI.Theming;

namespace GitUI.Avalonia.AskPass;

/// <summary>
///  The Avalonia application of the askpass process: the app's styles and the default theme in the platform's light or
///  dark variant, with the platform fonts. It loads no settings: the prompt must not touch them.
/// </summary>
internal sealed class AskPassApplication(DesktopEnvironment environment) : Application
{
    private const string AssemblyBaseUri = "avares://GitUI.Avalonia";
    private const string GitExtensionsStylesUri = "avares://GitUI.Avalonia/Styles/GitExtensionsStyles.axaml";

    /// <inheritdoc/>
    public override void Initialize()
    {
        Name = FormAskPassViewModel.Title;
        Styles.Add(new SimpleTheme());
        Styles.Add(new StyleInclude(new Uri(AssemblyBaseUri)) { Source = new Uri(GitExtensionsStylesUri) });
    }

    /// <inheritdoc/>
    public override void OnFrameworkInitializationCompleted()
    {
        bool prefersDark = PlatformSettings?.GetColorValues().ThemeVariant == PlatformThemeVariant.Dark;
        ThemePathProvider paths = new(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory));
        ThemeRepository repository = new(new ThemePersistence(new ThemeLoader(new ThemeCssUrlResolver(paths), new ThemeFileReader())), paths);
        ThemeLoadResult theme = ThemeSelection.Load(repository, ThemeSelection.FollowSystem, [], prefersDark);
        if (theme.Error is not null)
        {
            Trace.WriteLine(theme.Error);
        }

        RequestedThemeVariant = AppResources.ApplyTheme(Resources, theme.Settings, highContrast: false);
        PlatformFontSet fonts = PlatformFonts.Resolve(environment, DesktopSettingsFactory.DefaultsFor(environment), null, null, null, null);
        AppResources.ApplyDesktop(Resources, fonts, DesktopSettingsFactory.DefaultsFor(environment));
        base.OnFrameworkInitializationCompleted();
    }
}
