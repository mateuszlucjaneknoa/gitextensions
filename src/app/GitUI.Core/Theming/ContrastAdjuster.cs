namespace GitUI.Theming;

/// <summary>
///  WCAG 2.1 contrast helpers for the high-contrast preference on Linux and macOS, where the platform
///  provides no palette (design sheets §1.6, D45).
/// </summary>
public static class ContrastAdjuster
{
    /// <summary>The minimum ratio for normal text when high contrast is on.</summary>
    public const double NormalTextRatio = 7.0;

    /// <summary>The minimum ratio for secondary text (GrayText, commit body) when high contrast is on.</summary>
    public const double SecondaryTextRatio = 4.5;

    /// <summary>The minimum ratio for focus and default-button cues drawn in the accent colour.</summary>
    public const double NonTextRatio = 3.0;

    private const int Steps = 50;
    private const double MaxChannel = 255.0;
    private const double LinearThreshold = 0.03928;
    private const double LinearDivisor = 12.92;
    private const double GammaOffset = 0.055;
    private const double GammaDivisor = 1.055;
    private const double Gamma = 2.4;
    private const double RedWeight = 0.2126;
    private const double GreenWeight = 0.7152;
    private const double BlueWeight = 0.0722;
    private const double LuminanceOffset = 0.05;

    /// <summary>Returns the WCAG contrast ratio of two colours (1 to 21).</summary>
    public static double ContrastRatio(Color first, Color second)
    {
        double a = RelativeLuminance(first);
        double b = RelativeLuminance(second);
        return (Math.Max(a, b) + LuminanceOffset) / (Math.Min(a, b) + LuminanceOffset);
    }

    /// <summary>
    ///  Returns <paramref name="foreground"/> if it already reaches <paramref name="minimumRatio"/> against
    ///  <paramref name="background"/>; otherwise the closest colour on the way to black or white (whichever
    ///  contrasts more with the background) that reaches it.
    /// </summary>
    public static Color EnsureContrast(Color foreground, Color background, double minimumRatio)
    {
        if (ContrastRatio(foreground, background) >= minimumRatio)
        {
            return foreground;
        }

        Color target = ContrastRatio(Color.Black, background) >= ContrastRatio(Color.White, background) ? Color.Black : Color.White;
        for (int step = 1; step <= Steps; step++)
        {
            Color candidate = Blend(foreground, target, (double)step / Steps);
            if (ContrastRatio(candidate, background) >= minimumRatio)
            {
                return candidate;
            }
        }

        return target;
    }

    private static Color Blend(Color from, Color to, double amount)
    {
        return Color.FromArgb(
            from.A,
            Channel(from.R, to.R),
            Channel(from.G, to.G),
            Channel(from.B, to.B));

        int Channel(byte a, byte b) => (int)Math.Round(a + ((b - a) * amount));
    }

    private static double RelativeLuminance(Color color)
    {
        return (RedWeight * Linear(color.R)) + (GreenWeight * Linear(color.G)) + (BlueWeight * Linear(color.B));

        static double Linear(byte channel)
        {
            double c = channel / MaxChannel;
            return c <= LinearThreshold ? c / LinearDivisor : Math.Pow((c + GammaOffset) / GammaDivisor, Gamma);
        }
    }
}
