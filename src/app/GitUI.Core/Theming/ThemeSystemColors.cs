using GitExtUtils.GitUI.Theming;

namespace GitUI.Theming;

/// <summary>
///  Resolves the WinForms system colours (<see cref="KnownColor"/>) of a theme without the operating system:
///  WinForms took them from Windows, which .NET cannot do on Linux and macOS (it returns a fixed, older palette).
///  Order: a colour the theme file sets; for a dark theme, Windows' dark system palette (the one WinForms used with
///  <c>SystemColorMode.Dark</c>, listed in <c>Themes/dark.css</c>); otherwise the light colours of <c>invariant.css</c>.
/// </summary>
public static class ThemeSystemColors
{
    // Windows SystemColorMode.Dark, as listed in GitUI/Themes/dark.css.
    private static readonly IReadOnlyDictionary<KnownColor, Color> _windowsDark = new Dictionary<KnownColor, Color>
    {
        [KnownColor.ActiveBorder] = Color.FromArgb(0x46, 0x46, 0x46),
        [KnownColor.ActiveCaption] = Color.FromArgb(0x3c, 0x5f, 0x78),
        [KnownColor.ActiveCaptionText] = Color.FromArgb(0xff, 0xff, 0xff),
        [KnownColor.AppWorkspace] = Color.FromArgb(0x3c, 0x3c, 0x3c),
        [KnownColor.ButtonFace] = Color.FromArgb(0x20, 0x20, 0x20),
        [KnownColor.ButtonHighlight] = Color.FromArgb(0x10, 0x10, 0x10),
        [KnownColor.ButtonShadow] = Color.FromArgb(0x46, 0x46, 0x46),
        [KnownColor.Control] = Color.FromArgb(0x20, 0x20, 0x20),
        [KnownColor.ControlDark] = Color.FromArgb(0x4a, 0x4a, 0x4a),
        [KnownColor.ControlDarkDark] = Color.FromArgb(0x5a, 0x5a, 0x5a),
        [KnownColor.ControlLight] = Color.FromArgb(0x2e, 0x2e, 0x2e),
        [KnownColor.ControlLightLight] = Color.FromArgb(0x1f, 0x1f, 0x1f),
        [KnownColor.ControlText] = Color.FromArgb(0xff, 0xff, 0xff),
        [KnownColor.Desktop] = Color.FromArgb(0x10, 0x10, 0x10),
        [KnownColor.GradientActiveCaption] = Color.FromArgb(0x41, 0x64, 0x82),
        [KnownColor.GradientInactiveCaption] = Color.FromArgb(0x55, 0x73, 0x96),
        [KnownColor.GrayText] = Color.FromArgb(0x96, 0x96, 0x96),
        [KnownColor.Highlight] = Color.FromArgb(0x28, 0x64, 0xb4),
        [KnownColor.HighlightText] = Color.FromArgb(0x00, 0x00, 0x00),
        [KnownColor.HotTrack] = Color.FromArgb(0x2d, 0x5f, 0xaf),
        [KnownColor.InactiveBorder] = Color.FromArgb(0x3c, 0x3f, 0x41),
        [KnownColor.InactiveCaption] = Color.FromArgb(0x37, 0x4b, 0x5a),
        [KnownColor.InactiveCaptionText] = Color.FromArgb(0xbe, 0xbe, 0xbe),
        [KnownColor.Info] = Color.FromArgb(0x50, 0x50, 0x3c),
        [KnownColor.InfoText] = Color.FromArgb(0xbe, 0xbe, 0xbe),
        [KnownColor.Menu] = Color.FromArgb(0x37, 0x37, 0x37),
        [KnownColor.MenuBar] = Color.FromArgb(0x37, 0x37, 0x37),
        [KnownColor.MenuHighlight] = Color.FromArgb(0x2a, 0x80, 0xd2),
        [KnownColor.MenuText] = Color.FromArgb(0xf0, 0xf0, 0xf0),
        [KnownColor.ScrollBar] = Color.FromArgb(0x50, 0x50, 0x50),
        [KnownColor.Window] = Color.FromArgb(0x32, 0x32, 0x32),
        [KnownColor.WindowFrame] = Color.FromArgb(0x28, 0x28, 0x28),
        [KnownColor.WindowText] = Color.FromArgb(0xf0, 0xf0, 0xf0),
    };

    /// <summary>Returns the colour of the system colour <paramref name="name"/> in <paramref name="settings"/>.</summary>
    public static Color Resolve(ThemeSettings settings, KnownColor name)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Theme theme = settings.Theme;

        // The built-in light theme is created in code from the operating system's colours; use invariant.css instead.
        if (theme.Id != ThemeId.DefaultLight)
        {
            Color fromTheme = theme.GetColor(name);
            if (!fromTheme.IsEmpty)
            {
                return fromTheme;
            }
        }

        if (theme.IsDark && _windowsDark.TryGetValue(name, out Color dark))
        {
            return dark;
        }

        Color invariant = settings.InvariantTheme.GetColor(name);
        return invariant.IsEmpty ? settings.InvariantTheme.GetNonEmptyColor(name) : invariant;
    }
}
