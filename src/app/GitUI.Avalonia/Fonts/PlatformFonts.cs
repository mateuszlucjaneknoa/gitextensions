using GitCommands.Settings;
using GitExtensions.Extensibility;
using GitUI.Avalonia.Platform;

namespace GitUI.Avalonia.Fonts;

/// <summary>A resolved font: an Avalonia family name (a comma-separated fallback list) and a size in device-independent pixels.</summary>
/// <param name="Family">The family, as Avalonia's <c>FontFamily.Parse</c> accepts it; <see cref="PlatformFonts.SystemDefaultFamily"/> for the system default.</param>
/// <param name="Size">The size in device-independent pixels (1/96 inch).</param>
/// <param name="Bold">Whether the font is bold.</param>
/// <param name="Italic">Whether the font is italic.</param>
public sealed record ResolvedFont(string Family, double Size, bool Bold = false, bool Italic = false);

/// <summary>The fonts of the app's text roles (design sheets §2.1–§2.3).</summary>
/// <param name="Ui">The application font (<c>AppSettings.Font</c>).</param>
/// <param name="Commit">The commit message font (<c>AppSettings.CommitFont</c>).</param>
/// <param name="Monospace">SHAs and monospace commit info (<c>AppSettings.MonospaceFont</c>).</param>
/// <param name="Diff">Diff and file viewers (<c>AppSettings.FixedWidthFont</c>).</param>
public sealed record PlatformFontSet(ResolvedFont Ui, ResolvedFont Commit, ResolvedFont Monospace, ResolvedFont Diff);

/// <summary>
///  Resolves the font settings: a font chosen in Settings wins; <see langword="null"/> means the platform font at
///  the platform's size (D50), with sizes of the other roles as ratios of the base (design sheets §2.2).
/// </summary>
public static class PlatformFonts
{
    /// <summary>Avalonia's name for the system default family.</summary>
    public const string SystemDefaultFamily = "$Default";

    /// <summary>Ratio of the diff font to the base (Consolas 10 pt against 9 pt in WinForms).</summary>
    public const double DiffRatio = 10.0 / 9.0;

    private const double PointsPerInch = 72.0;
    private const double PixelsPerInch = 96.0;

    private const string LinuxUiFallback = "sans-serif";
    private const string LinuxMonospaceFallback = "monospace";
    private const double LinuxFallbackPoints = 9;
    private const string MacMonospace = "SF Mono, Menlo, monospace";
    private const double MacPoints = 13;
    private const string WindowsUi = "Segoe UI";
    private const string WindowsMonospace = "Consolas, Cascadia Mono";
    private const double WindowsPoints = 9;

    /// <summary>Converts points to device-independent pixels.</summary>
    public static double PointsToPixels(double points) => points * PixelsPerInch / PointsPerInch;

    /// <summary>Resolves the four text roles.</summary>
    public static PlatformFontSet Resolve(
        DesktopEnvironment environment,
        DesktopPreferences preferences,
        FontDescriptor? font,
        FontDescriptor? commitFont,
        FontDescriptor? monospaceFont,
        FontDescriptor? fixedWidthFont)
    {
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(preferences);

        (string uiFamily, double uiPoints, string monoFamily) = environment.Platform switch
        {
            DesktopPlatform.MacOS => (SystemDefaultFamily, MacPoints, MacMonospace),
            DesktopPlatform.Windows => (WindowsUi, WindowsPoints, WindowsMonospace),
            _ => (
                preferences.UiFont?.Family ?? LinuxUiFallback,
                preferences.UiFont?.SizeInPoints ?? LinuxFallbackPoints,
                preferences.MonospaceFont?.Family ?? LinuxMonospaceFallback),
        };

        ResolvedFont ui = FromSetting(font) ?? new ResolvedFont(uiFamily, PointsToPixels(uiPoints));
        ResolvedFont platformMono = new(monoFamily, ui.Size);
        return new PlatformFontSet(
            Ui: ui,
            Commit: FromSetting(commitFont) ?? ui,
            Monospace: FromSetting(monospaceFont) ?? platformMono,
            Diff: FromSetting(fixedWidthFont) ?? platformMono with { Size = ui.Size * DiffRatio });
    }

    private static ResolvedFont? FromSetting(FontDescriptor? font)
        => font is null ? null : new ResolvedFont(font.Family, PointsToPixels(font.SizeInPoints), font.Bold, font.Italic);
}
