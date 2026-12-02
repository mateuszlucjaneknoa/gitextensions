using DrawingColor = System.Drawing.Color;

namespace GitUI.Avalonia.Theming;

/// <summary>
///  Per-state colours of the primitives from the design sheets (<c>.scrum/design/tokens.css</c>, §3.1, §5.1–§5.8):
///  WinForms' stock rendering of buttons, inputs, check boxes and the dialog footer, in light and dark.
/// </summary>
internal sealed record ControlTokens(
    DrawingColor ButtonBackground,
    DrawingColor ButtonBorder,
    DrawingColor ButtonBackgroundHover,
    DrawingColor ButtonBorderHover,
    DrawingColor ButtonBackgroundPressed,
    DrawingColor ButtonBorderPressed,
    DrawingColor ButtonBackgroundDisabled,
    DrawingColor ButtonBorderDisabled,
    DrawingColor ButtonTextDisabled,
    DrawingColor ButtonBorderDefault,
    DrawingColor InputBorder,
    DrawingColor InputBorderHover,
    DrawingColor InputBorderFocus,
    DrawingColor InputBorderDisabled,
    DrawingColor CheckBorder,
    DrawingColor CheckBorderHover,
    DrawingColor CheckGlyph,
    DrawingColor CheckGlyphDisabled,
    DrawingColor DialogFooterBackground,
    DrawingColor DialogFooterDivider,
    DrawingColor Link,
    DrawingColor MenuSeparator,
    DrawingColor ToolbarHoverBackground,
    DrawingColor ToolbarHoverBorder,
    DrawingColor ToolbarPressedBackground,
    DrawingColor ToolbarPressedBorder,
    DrawingColor TabBackground,
    DrawingColor TabBackgroundHover,
    DrawingColor TabBackgroundSelected,
    DrawingColor TabBorder)
{
    /// <summary>Gets the light values (light, light+).</summary>
    public static ControlTokens Light { get; } = new(
        ButtonBackground: Hex(0xe1e1e1),
        ButtonBorder: Hex(0xadadad),
        ButtonBackgroundHover: Hex(0xe5f1fb),
        ButtonBorderHover: Hex(0x0078d7),
        ButtonBackgroundPressed: Hex(0xcce4f7),
        ButtonBorderPressed: Hex(0x005499),
        ButtonBackgroundDisabled: Hex(0xcccccc),
        ButtonBorderDisabled: Hex(0xbfbfbf),
        ButtonTextDisabled: Hex(0x838383),
        ButtonBorderDefault: Hex(0x0078d7),
        InputBorder: Hex(0x7a7a7a),
        InputBorderHover: Hex(0x171717),
        InputBorderFocus: Hex(0x0078d7),
        InputBorderDisabled: Hex(0xcccccc),
        CheckBorder: Hex(0x333333),
        CheckBorderHover: Hex(0x0078d7),
        CheckGlyph: Hex(0x333333),
        CheckGlyphDisabled: Hex(0xbcbcbc),
        DialogFooterBackground: Hex(0xe6e6e6),
        DialogFooterDivider: Hex(0xdadada),
        Link: Hex(0x0000ff),
        MenuSeparator: Hex(0xd7d7d7),
        ToolbarHoverBackground: Hex(0xe5f3ff),
        ToolbarHoverBorder: Hex(0xcce8ff),
        ToolbarPressedBackground: Hex(0xcce8ff),
        ToolbarPressedBorder: Hex(0x99d1ff),
        TabBackground: Hex(0xf0f0f0),
        TabBackgroundHover: Hex(0xd8eaf9),
        TabBackgroundSelected: Hex(0xffffff),
        TabBorder: Hex(0xd9d9d9));

    /// <summary>Gets the dark values (dark, dark+).</summary>
    public static ControlTokens Dark { get; } = new(
        ButtonBackground: Hex(0x333333),
        ButtonBorder: Hex(0x9b9b9b),
        ButtonBackgroundHover: Hex(0x454545),
        ButtonBorderHover: Hex(0xc8c8c8),
        ButtonBackgroundPressed: Hex(0x5a5a5a),
        ButtonBorderPressed: Hex(0xc8c8c8),
        ButtonBackgroundDisabled: Hex(0x2b2b2b),
        ButtonBorderDisabled: Hex(0x4a4a4a),
        ButtonTextDisabled: Hex(0x969696),
        ButtonBorderDefault: Hex(0x2a80d2),
        InputBorder: Hex(0x7a7a7a),
        InputBorderHover: Hex(0xc8c8c8),
        InputBorderFocus: Hex(0x2a80d2),
        InputBorderDisabled: Hex(0x4a4a4a),
        CheckBorder: Hex(0xc8c8c8),
        CheckBorderHover: Hex(0x2a80d2),
        CheckGlyph: Hex(0xffffff),
        CheckGlyphDisabled: Hex(0x5a5a5a),
        DialogFooterBackground: Hex(0x252525),
        DialogFooterDivider: Hex(0x373737),
        Link: Hex(0x6b9bff),
        MenuSeparator: Hex(0x464646),
        ToolbarHoverBackground: Hex(0x454545),
        ToolbarHoverBorder: Hex(0x5a5a5a),
        ToolbarPressedBackground: Hex(0x5a5a5a),
        ToolbarPressedBorder: Hex(0x6a6a6a),
        TabBackground: Hex(0x202020),
        TabBackgroundHover: Hex(0x2e2e2e),
        TabBackgroundSelected: Hex(0x323232),
        TabBorder: Hex(0x4a4a4a));

    private static DrawingColor Hex(int rgb) => DrawingColor.FromArgb((rgb >> 16) & 0xff, (rgb >> 8) & 0xff, rgb & 0xff);
}
