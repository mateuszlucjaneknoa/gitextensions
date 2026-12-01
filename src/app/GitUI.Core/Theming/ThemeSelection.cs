using System.Diagnostics;
using GitExtUtils.GitUI.Theming;

namespace GitUI.Theming;

/// <summary>The theme the front end loads, and why loading fell back to the default theme.</summary>
/// <param name="Settings">The loaded theme settings.</param>
/// <param name="Error">A message for the user when the configured theme could not be loaded; otherwise <see langword="null"/>.</param>
public sealed record ThemeLoadResult(ThemeSettings Settings, string? Error);

/// <summary>
///  Chooses and loads the theme. The app follows the Git Extensions theme setting; the built-in
///  "follow system" theme (<see cref="ThemeId.WindowsAppColorModeId"/>) picks light or dark from the
///  operating system's preference (D57).
/// </summary>
public static class ThemeSelection
{
    private const string DarkModeHelp = "See also https://github.com/gitextensions/gitextensions/wiki/Dark-Mode";

    /// <summary>Gets the theme id that stands for "follow the system light/dark setting".</summary>
    public static ThemeId FollowSystem => ThemeId.WindowsAppColorModeId;

    /// <summary>Returns the theme to load for the <paramref name="configured"/> theme.</summary>
    public static ThemeId Resolve(ThemeId configured, bool systemPrefersDark)
    {
        if (string.IsNullOrEmpty(configured.Name))
        {
            return ThemeId.DefaultLight;
        }

        if (configured == FollowSystem)
        {
            return systemPrefersDark ? ThemeId.DefaultDark : ThemeId.DefaultLight;
        }

        return configured;
    }

    /// <summary>
    ///  Loads the theme for <paramref name="configured"/>. A theme that cannot be loaded falls back to the
    ///  default light theme, and the result carries the message the WinForms app showed.
    /// </summary>
    public static ThemeLoadResult Load(IThemeRepository repository, ThemeId configured, string[] variations, bool systemPrefersDark)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(variations);

        Theme invariantTheme;
        try
        {
            invariantTheme = repository.GetInvariantTheme();
        }
        catch (ThemeException ex)
        {
            Trace.WriteLine(ex);
            return new ThemeLoadResult(ThemeSettings.Default, $"Failed to load invariant theme: {ex.Message}{Environment.NewLine}{Environment.NewLine}{DarkModeHelp}");
        }

        ThemeId themeId = Resolve(configured, systemPrefersDark);
        if (themeId == ThemeId.DefaultLight)
        {
            return new ThemeLoadResult(CreateFallbackSettings(invariantTheme, variations), Error: null);
        }

        try
        {
            Theme theme = repository.GetTheme(themeId, variations);
            return new ThemeLoadResult(new ThemeSettings(theme, invariantTheme, variations, useSystemVisualStyle: false), Error: null);
        }
        catch (Exception ex) when (ex is ThemeException or InvalidOperationException or IOException)
        {
            string kind = themeId.IsBuiltin ? "preinstalled" : "user-defined";
            Trace.WriteLine($"Failed to load {kind} theme {themeId.Name}: {ex}");
            return new ThemeLoadResult(
                CreateFallbackSettings(invariantTheme, variations),
                $"Failed to load {kind} theme {themeId.Name}: {ex.Message}{Environment.NewLine}{Environment.NewLine}{DarkModeHelp}");
        }
    }

    private static ThemeSettings CreateFallbackSettings(Theme invariantTheme, string[] variations) =>
        new(Theme.CreateDefaultTheme(variations), invariantTheme, variations, useSystemVisualStyle: true);
}
