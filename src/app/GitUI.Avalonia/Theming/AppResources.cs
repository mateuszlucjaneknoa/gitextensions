using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using GitExtUtils.GitUI.Theming;
using GitUI.Avalonia.Fonts;
using GitUI.Avalonia.Platform;
using GitUI.Theming;
using DrawingColor = System.Drawing.Color;
using MediaColor = Avalonia.Media.Color;

namespace GitUI.Avalonia.Theming;

/// <summary>
///  Turns the loaded Git Extensions theme, the desktop preferences and the resolved fonts into application resources:
///  the Simple theme's colour keys, <c>GE.AppColor.*</c> and <c>GE.Sys.*</c> brushes for views, font keys and the
///  scroll-bar behaviour. Views use them through <c>DynamicResource</c>, so a change applies at once.
/// </summary>
public static class AppResources
{
    /// <summary>Prefix of the brush of each <see cref="AppColor"/>.</summary>
    public const string AppColorPrefix = "GE.AppColor.";

    /// <summary>Prefix of the brush of each themed system colour (<see cref="System.Drawing.KnownColor"/>).</summary>
    public const string SysColorPrefix = "GE.Sys.";

    /// <summary>Whether scroll bars may hide until used (bool).</summary>
    public const string AllowAutoHideScrollBarsKey = "GE.ScrollBars.AllowAutoHide";

    /// <summary>The application font family.</summary>
    public const string UiFontFamilyKey = "ContentControlThemeFontFamily";

    /// <summary>The application font size.</summary>
    public const string UiFontSizeKey = "FontSizeNormal";

    /// <summary>The commit message font family.</summary>
    public const string CommitFontFamilyKey = "GE.Font.Commit";

    /// <summary>The commit message font size.</summary>
    public const string CommitFontSizeKey = "GE.FontSize.Commit";

    /// <summary>The monospace font family.</summary>
    public const string MonospaceFontFamilyKey = "GE.Font.Monospace";

    /// <summary>The monospace font size.</summary>
    public const string MonospaceFontSizeKey = "GE.FontSize.Monospace";

    /// <summary>The diff font family.</summary>
    public const string DiffFontFamilyKey = "GE.Font.Diff";

    /// <summary>The diff font size.</summary>
    public const string DiffFontSizeKey = "GE.FontSize.Diff";

    private const string SmallFontSizeKey = "FontSizeSmall";
    private const string LargeFontSizeKey = "FontSizeLarge";
    private const double SmallRatio = 0.917;
    private const double LargeRatio = 1.333;
    private const string ColorSuffix = "Color";
    private const string BrushSuffix = "Brush";

    /// <summary>Applies the theme colours to <paramref name="resources"/> and returns the theme variant to request.</summary>
    public static ThemeVariant ApplyTheme(IResourceDictionary resources, ThemeSettings settings, bool highContrast)
    {
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(settings);
        Theme theme = settings.Theme;

        DrawingColor Sys(KnownColor name) => ThemeSystemColors.Resolve(settings, name);
        DrawingColor control = Sys(KnownColor.Control);
        DrawingColor window = Sys(KnownColor.Window);
        DrawingColor highlight = Sys(KnownColor.Highlight);

        DrawingColor Text(KnownColor name, DrawingColor background)
            => highContrast ? ContrastAdjuster.EnsureContrast(Sys(name), background, ContrastAdjuster.NormalTextRatio) : Sys(name);
        DrawingColor Secondary(KnownColor name, DrawingColor background)
            => highContrast ? ContrastAdjuster.EnsureContrast(Sys(name), background, ContrastAdjuster.SecondaryTextRatio) : Sys(name);
        DrawingColor Border(KnownColor name) => highContrast ? Text(KnownColor.ControlText, control) : Sys(name);

        // The Simple theme's keys (Avalonia.Themes.Simple 12), from the WinForms system colours of the theme.
        Dictionary<string, DrawingColor> simple = new(StringComparer.Ordinal)
        {
            ["ThemeBackground"] = control,
            ["ThemeForeground"] = Text(KnownColor.ControlText, control),

            // Disabled text and watermarks: never adjusted, so enabled and disabled stay apart (D45).
            ["ThemeForegroundLow"] = Sys(KnownColor.GrayText),
            ["ThemeBorderLow"] = Border(KnownColor.ControlDark),
            ["ThemeBorderMid"] = Border(KnownColor.ControlDarkDark),
            ["ThemeBorderHigh"] = Text(KnownColor.ControlText, control),
            ["ThemeControlLow"] = Sys(KnownColor.ControlDark),
            ["ThemeControlMid"] = control,
            ["ThemeControlMidHigh"] = Sys(KnownColor.ControlDark),
            ["ThemeControlHigh"] = Sys(KnownColor.ControlDarkDark),
            ["ThemeControlVeryHigh"] = Text(KnownColor.ControlText, control),
            ["ThemeControlHighlightLow"] = Sys(KnownColor.ControlLight),
            ["ThemeControlHighlightMid"] = Sys(KnownColor.ControlDark),
            ["ThemeControlHighlightHigh"] = Sys(KnownColor.ControlDarkDark),

            // Focus and default-button cues stay in the accent colour, at 3:1 when contrast is high (D45).
            ["ThemeAccent"] = highContrast ? ContrastAdjuster.EnsureContrast(highlight, control, ContrastAdjuster.NonTextRatio) : highlight,
            ["Highlight"] = highlight,
            ["HighlightForeground"] = Text(KnownColor.HighlightText, highlight),
        };

        foreach ((string name, DrawingColor color) in simple)
        {
            resources[name + ColorSuffix] = ToMedia(color);
            resources[name + BrushSuffix] = new SolidColorBrush(ToMedia(color));
        }

        foreach (KnownColor name in Enum.GetValues<KnownColor>().Where(IsThemedSystemColor))
        {
            DrawingColor color = name switch
            {
                KnownColor.ControlText or KnownColor.MenuText or KnownColor.InfoText => Text(name, control),
                KnownColor.WindowText => Text(name, window),
                KnownColor.HighlightText => Text(name, highlight),
                KnownColor.GrayText => Secondary(name, window),
                _ => Sys(name),
            };
            resources[SysColorPrefix + name] = new SolidColorBrush(ToMedia(color));
        }

        foreach (AppColor name in Theme.AppColorNames)
        {
            DrawingColor color = theme.GetColor(name);
            if (color.IsEmpty)
            {
                color = AppColorDefaults.GetBy(name, settings.Variations);
            }

            resources[AppColorPrefix + name] = new SolidColorBrush(ToMedia(color));
        }

        return theme.IsDark ? ThemeVariant.Dark : ThemeVariant.Light;
    }

    /// <summary>Applies the fonts and the scroll-bar behaviour to <paramref name="resources"/>.</summary>
    public static void ApplyDesktop(IResourceDictionary resources, PlatformFontSet fonts, DesktopPreferences preferences)
    {
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(fonts);
        ArgumentNullException.ThrowIfNull(preferences);

        resources[UiFontFamilyKey] = FontFamily.Parse(fonts.Ui.Family);
        resources[UiFontSizeKey] = fonts.Ui.Size;
        resources[SmallFontSizeKey] = fonts.Ui.Size * SmallRatio;
        resources[LargeFontSizeKey] = fonts.Ui.Size * LargeRatio;
        resources[CommitFontFamilyKey] = FontFamily.Parse(fonts.Commit.Family);
        resources[CommitFontSizeKey] = fonts.Commit.Size;
        resources[MonospaceFontFamilyKey] = FontFamily.Parse(fonts.Monospace.Family);
        resources[MonospaceFontSizeKey] = fonts.Monospace.Size;
        resources[DiffFontFamilyKey] = FontFamily.Parse(fonts.Diff.Family);
        resources[DiffFontSizeKey] = fonts.Diff.Size;
        resources[AllowAutoHideScrollBarsKey] = preferences.OverlayScrollBars;
    }

    /// <summary>Converts a theme colour to an Avalonia colour.</summary>
    public static MediaColor ToMedia(DrawingColor color) => MediaColor.FromArgb(color.A, color.R, color.G, color.B);

    private static bool IsThemedSystemColor(KnownColor name) => name is (< KnownColor.Transparent or > KnownColor.YellowGreen);
}
