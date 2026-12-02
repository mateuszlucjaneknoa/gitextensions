using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Platform;
using Avalonia.Styling;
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
internal sealed class AskPassApplication(DesktopEnvironment environment, IDesktopSettings desktopSettings) : Application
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
        // Bounded by the reader's own timeout; off the UI thread so nothing waits on a context.
#pragma warning disable VSTHRD002 // No sync context here: the process has no main-thread owner to deadlock with.
        Task.Run(() => desktopSettings.LoadAsync(CancellationToken.None)).Wait();
#pragma warning restore VSTHRD002
        bool prefersDark = PlatformSettings?.GetColorValues().ThemeVariant == PlatformThemeVariant.Dark;
        RequestedThemeVariant = ApplyLook(Resources, environment, desktopSettings.Current, prefersDark, PlatformSettings);
        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Applies the default theme, with high contrast when the desktop asks for it, and the platform fonts; returns the theme variant to request.</summary>
    internal static ThemeVariant ApplyLook(IResourceDictionary resources, DesktopEnvironment environment, DesktopPreferences preferences, bool prefersDark, IPlatformSettings? platformSettings)
    {
        ThemePathProvider paths = new(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory));
        ThemeRepository repository = new(new ThemePersistence(new ThemeLoader(new ThemeCssUrlResolver(paths), new ThemeFileReader())), paths);
        ThemeLoadResult theme = ThemeSelection.Load(repository, ThemeSelection.FollowSystem, [], prefersDark);
        if (theme.Error is not null)
        {
            Trace.WriteLine(theme.Error);
        }

        ThemeVariant variant = AppResources.ApplyTheme(resources, theme.Settings, HighContrastPreference.IsHigh(preferences, platformSettings));
        PlatformFontSet fonts = PlatformFonts.Resolve(environment, preferences, null, null, null, null);
        AppResources.ApplyDesktop(resources, fonts, preferences);
        return variant;
    }
}
