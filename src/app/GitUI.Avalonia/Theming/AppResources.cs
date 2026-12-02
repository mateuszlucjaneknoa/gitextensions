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

    /// <summary>Button background.</summary>
    public const string ButtonBackgroundKey = "GE.Button.Background";

    /// <summary>Button text.</summary>
    public const string ButtonForegroundKey = "GE.Button.Foreground";

    /// <summary>Button border.</summary>
    public const string ButtonBorderKey = "GE.Button.Border";

    /// <summary>Border of the default (accept) and of the focused button.</summary>
    public const string ButtonBorderDefaultKey = "GE.Button.BorderDefault";

    /// <summary>Background of an editable input (Window).</summary>
    public const string InputBackgroundKey = "GE.Input.Background";

    /// <summary>Border of the focused input.</summary>
    public const string InputBorderFocusKey = "GE.Input.BorderFocus";

    /// <summary>Check box tick.</summary>
    public const string CheckGlyphKey = "GE.Check.Glyph";

    /// <summary>Background of a dialog's button band.</summary>
    public const string DialogFooterBackgroundKey = "GE.Dialog.FooterBackground";

    /// <summary>Width of the default-button and focused-button border (Thickness).</summary>
    public const string CueThicknessKey = "GE.Cue.Thickness";

    /// <summary>Width of the focused input's border (Thickness).</summary>
    public const string InputFocusThicknessKey = "GE.Input.FocusThickness";

    /// <summary>Resource key <c>GE.Button.BackgroundHover</c> (a brush).</summary>
    public const string ButtonBackgroundHoverKey = "GE.Button.BackgroundHover";

    /// <summary>Resource key <c>GE.Button.BorderHover</c> (a brush).</summary>
    public const string ButtonBorderHoverKey = "GE.Button.BorderHover";

    /// <summary>Resource key <c>GE.Button.BackgroundPressed</c> (a brush).</summary>
    public const string ButtonBackgroundPressedKey = "GE.Button.BackgroundPressed";

    /// <summary>Resource key <c>GE.Button.BorderPressed</c> (a brush).</summary>
    public const string ButtonBorderPressedKey = "GE.Button.BorderPressed";

    /// <summary>Resource key <c>GE.Button.BackgroundDisabled</c> (a brush).</summary>
    public const string ButtonBackgroundDisabledKey = "GE.Button.BackgroundDisabled";

    /// <summary>Resource key <c>GE.Button.BorderDisabled</c> (a brush).</summary>
    public const string ButtonBorderDisabledKey = "GE.Button.BorderDisabled";

    /// <summary>Resource key <c>GE.Button.ForegroundDisabled</c> (a brush).</summary>
    public const string ButtonForegroundDisabledKey = "GE.Button.ForegroundDisabled";

    /// <summary>Resource key <c>GE.Input.Foreground</c> (a brush).</summary>
    public const string InputForegroundKey = "GE.Input.Foreground";

    /// <summary>Resource key <c>GE.Input.BackgroundReadOnly</c> (a brush).</summary>
    public const string InputBackgroundReadOnlyKey = "GE.Input.BackgroundReadOnly";

    /// <summary>Resource key <c>GE.Input.Border</c> (a brush).</summary>
    public const string InputBorderKey = "GE.Input.Border";

    /// <summary>Resource key <c>GE.Input.BorderHover</c> (a brush).</summary>
    public const string InputBorderHoverKey = "GE.Input.BorderHover";

    /// <summary>Resource key <c>GE.Input.BackgroundDisabled</c> (a brush).</summary>
    public const string InputBackgroundDisabledKey = "GE.Input.BackgroundDisabled";

    /// <summary>Resource key <c>GE.Input.BorderDisabled</c> (a brush).</summary>
    public const string InputBorderDisabledKey = "GE.Input.BorderDisabled";

    /// <summary>Resource key <c>GE.Check.Background</c> (a brush).</summary>
    public const string CheckBackgroundKey = "GE.Check.Background";

    /// <summary>Resource key <c>GE.Check.Border</c> (a brush).</summary>
    public const string CheckBorderKey = "GE.Check.Border";

    /// <summary>Resource key <c>GE.Check.BorderHover</c> (a brush).</summary>
    public const string CheckBorderHoverKey = "GE.Check.BorderHover";

    /// <summary>Resource key <c>GE.Check.GlyphDisabled</c> (a brush).</summary>
    public const string CheckGlyphDisabledKey = "GE.Check.GlyphDisabled";

    /// <summary>Resource key <c>GE.Dialog.FooterDivider</c> (a brush).</summary>
    public const string DialogFooterDividerKey = "GE.Dialog.FooterDivider";

    /// <summary>Resource key <c>GE.Link.Foreground</c> (a brush): link text, at least 4.5:1 on Control (§5.4, R9).</summary>
    public const string LinkForegroundKey = "GE.Link.Foreground";

    /// <summary>Resource key <c>GE.Menu.Separator</c> (a brush): menu separator line (§5.5).</summary>
    public const string MenuSeparatorKey = "GE.Menu.Separator";

    /// <summary>Resource key <c>GE.Toolbar.HoverBackground</c> (a brush): toolbar item under the pointer (§5.6).</summary>
    public const string ToolbarHoverBackgroundKey = "GE.Toolbar.HoverBackground";

    /// <summary>Resource key <c>GE.Toolbar.HoverBorder</c> (a brush): toolbar item under the pointer, border.</summary>
    public const string ToolbarHoverBorderKey = "GE.Toolbar.HoverBorder";

    /// <summary>Resource key <c>GE.Toolbar.PressedBackground</c> (a brush): toolbar item pressed, checked or with its drop-down open.</summary>
    public const string ToolbarPressedBackgroundKey = "GE.Toolbar.PressedBackground";

    /// <summary>Resource key <c>GE.Toolbar.PressedBorder</c> (a brush): toolbar item pressed, border.</summary>
    public const string ToolbarPressedBorderKey = "GE.Toolbar.PressedBorder";

    /// <summary>Resource key <c>GE.Tab.Background</c> (a brush): tab header (§5.8).</summary>
    public const string TabBackgroundKey = "GE.Tab.Background";

    /// <summary>Resource key <c>GE.Tab.BackgroundHover</c> (a brush): tab header under the pointer.</summary>
    public const string TabBackgroundHoverKey = "GE.Tab.BackgroundHover";

    /// <summary>Resource key <c>GE.Tab.BackgroundSelected</c> (a brush): selected tab header and page.</summary>
    public const string TabBackgroundSelectedKey = "GE.Tab.BackgroundSelected";

    /// <summary>Resource key <c>GE.Tab.Border</c> (a brush): tab header and page border.</summary>
    public const string TabBorderKey = "GE.Tab.Border";

    /// <summary>Resource key <c>GE.Menu.HighlightBackground</c> (a brush): menu item under the pointer or keyboard focus (§5.5).</summary>
    public const string MenuHighlightBackgroundKey = "GE.Menu.HighlightBackground";

    /// <summary>Resource key <c>GE.Menu.HighlightBorder</c> (a brush): frame of the highlighted menu item: the state cue, at least 3:1 in dark and high contrast.</summary>
    public const string MenuHighlightBorderKey = "GE.Menu.HighlightBorder";

    /// <summary>Resource key <c>GE.Focus.Stroke</c> (a brush): the dotted focus rectangle (--ge-focus-color: ControlText).</summary>
    public const string FocusStrokeKey = "GE.Focus.Stroke";

    /// <summary>Resource key of the PanelBackground brush (dialog content panels).</summary>
    public const string PanelBackgroundKey = AppColorPrefix + nameof(AppColor.PanelBackground);

    private const double CueWidth = 2;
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
            ["ThemeAccent"] = highContrast
                ? ContrastAdjuster.EnsureContrast(ContrastAdjuster.EnsureContrast(highlight, window, ContrastAdjuster.NonTextRatio), control, ContrastAdjuster.NonTextRatio)
                : highlight,
            ["Highlight"] = highlight,
            ["HighlightForeground"] = Text(KnownColor.HighlightText, highlight),
        };

        foreach ((string name, DrawingColor color) in simple)
        {
            resources[name + ColorSuffix] = ToMedia(color);
            resources[name + BrushSuffix] = new SolidColorBrush(ToMedia(color));
        }

        ApplyControlTokens(resources, theme.IsDark ? ControlTokens.Dark : ControlTokens.Light, highContrast, Sys(KnownColor.ControlText), window, control);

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

    /// <summary>
    ///  Sets the per-state brushes of buttons, inputs, check boxes and the dialog footer (<c>GE.Button.*</c>,
    ///  <c>GE.Input.*</c>, <c>GE.Check.*</c>, <c>GE.Dialog.*</c>) and the cue thicknesses. With high contrast (D45):
    ///  text at 7:1, ordinary borders in ControlText, and the default-button and focused-input borders in the accent
    ///  at 3:1 and 2 px wide, so they still differ from ordinary borders.
    /// </summary>
    private static void ApplyControlTokens(IResourceDictionary resources, ControlTokens tokens, bool highContrast, DrawingColor controlText, DrawingColor window, DrawingColor control)
    {
        DrawingColor Text(DrawingColor background) => highContrast ? ContrastAdjuster.EnsureContrast(controlText, background, ContrastAdjuster.NormalTextRatio) : controlText;
        DrawingColor Border(DrawingColor border) => highContrast ? Text(control) : border;
        DrawingColor Cue(DrawingColor accent, DrawingColor background) => highContrast ? ContrastAdjuster.EnsureContrast(accent, background, ContrastAdjuster.NonTextRatio) : accent;

        void Brush(string key, DrawingColor color) => resources[key] = new SolidColorBrush(ToMedia(color));
        DrawingColor CueOnBoth(DrawingColor accent) => ContrastAdjuster.EnsureContrast(ContrastAdjuster.EnsureContrast(accent, window, ContrastAdjuster.NonTextRatio), control, ContrastAdjuster.NonTextRatio);

        Brush(ButtonBackgroundKey, tokens.ButtonBackground);
        Brush(ButtonForegroundKey, Text(tokens.ButtonBackground));
        Brush(ButtonBorderKey, Border(tokens.ButtonBorder));
        Brush(ButtonBackgroundHoverKey, tokens.ButtonBackgroundHover);
        Brush(ButtonBorderHoverKey, Cue(tokens.ButtonBorderHover, tokens.ButtonBackgroundHover));
        Brush(ButtonBackgroundPressedKey, tokens.ButtonBackgroundPressed);
        Brush(ButtonBorderPressedKey, Cue(tokens.ButtonBorderPressed, tokens.ButtonBackgroundPressed));
        Brush(ButtonBackgroundDisabledKey, tokens.ButtonBackgroundDisabled);
        Brush(ButtonBorderDisabledKey, tokens.ButtonBorderDisabled);

        // Disabled text is never adjusted, so enabled and disabled stay apart (D45).
        Brush(ButtonForegroundDisabledKey, tokens.ButtonTextDisabled);
        Brush(ButtonBorderDefaultKey, Cue(tokens.ButtonBorderDefault, tokens.ButtonBackground));
        Brush(InputBackgroundKey, window);
        Brush(InputForegroundKey, Text(window));
        Brush(InputBackgroundReadOnlyKey, control);
        Brush(InputBorderKey, Border(tokens.InputBorder));
        Brush(InputBorderHoverKey, highContrast ? Text(window) : tokens.InputBorderHover);
        Brush(InputBorderFocusKey, Cue(tokens.InputBorderFocus, window));
        Brush(InputBackgroundDisabledKey, control);
        Brush(InputBorderDisabledKey, tokens.InputBorderDisabled);
        Brush(CheckBackgroundKey, window);
        Brush(CheckBorderKey, Border(tokens.CheckBorder));
        Brush(CheckBorderHoverKey, Cue(tokens.CheckBorderHover, window));
        Brush(CheckGlyphKey, highContrast ? Text(window) : tokens.CheckGlyph);
        Brush(CheckGlyphDisabledKey, tokens.CheckGlyphDisabled);
        Brush(DialogFooterBackgroundKey, tokens.DialogFooterBackground);
        Brush(DialogFooterDividerKey, tokens.DialogFooterDivider);

        Brush(MenuSeparatorKey, Border(tokens.MenuSeparator));
        Brush(ToolbarHoverBackgroundKey, tokens.ToolbarHoverBackground);
        Brush(ToolbarHoverBorderKey, Cue(tokens.ToolbarHoverBorder, tokens.ToolbarHoverBackground));
        Brush(ToolbarPressedBackgroundKey, tokens.ToolbarPressedBackground);
        Brush(ToolbarPressedBorderKey, Cue(tokens.ToolbarPressedBorder, tokens.ToolbarPressedBackground));
        Brush(TabBackgroundKey, tokens.TabBackground);
        Brush(TabBackgroundHoverKey, tokens.TabBackgroundHover);
        Brush(TabBackgroundSelectedKey, tokens.TabBackgroundSelected);
        Brush(TabBorderKey, Border(tokens.TabBorder));

        // The highlighted menu item's frame carries the state: 3:1 against the menus (Control) and the menu bar (Window)
        // in high contrast (D45); the dark token already gives 3.97:1 on the drop-down (GE-012-D9).
        Brush(MenuHighlightBackgroundKey, tokens.MenuHighlightBackground);
        Brush(MenuHighlightBorderKey, highContrast ? CueOnBoth(tokens.MenuHighlightBorder) : tokens.MenuHighlightBorder);
        Brush(FocusStrokeKey, Text(control));

        // Links always pass through the contrast check against their background, as WinForms ThemeFix did (R9).
        Brush(LinkForegroundKey, ContrastAdjuster.EnsureContrast(tokens.Link, control, highContrast ? ContrastAdjuster.NormalTextRatio : ContrastAdjuster.SecondaryTextRatio));

        // The default and focused button: "1 px accent border + inner 1 px" (§5.1) = 2 px. A focused input: 1 px accent,
        // 2 px with high contrast so it differs from the ControlText borders around it.
        resources[CueThicknessKey] = new Thickness(CueWidth);
        resources[InputFocusThicknessKey] = new Thickness(highContrast ? CueWidth : 1);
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
