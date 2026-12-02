using System.Text;

namespace GitUI.Avalonia.Translation;

/// <summary>Converts WinForms access-key text (<c>&amp;File</c>) to Avalonia access-key text (<c>_File</c>).</summary>
public static class AccessKeyText
{
    private const char WinFormsMarker = '&';
    private const char AvaloniaMarker = '_';

    /// <summary>Converts <paramref name="winFormsText"/>; <c>&amp;&amp;</c> becomes a literal <c>&amp;</c>, a literal <c>_</c> is escaped.</summary>
    public static string FromWinForms(string winFormsText)
    {
        ArgumentNullException.ThrowIfNull(winFormsText);
        StringBuilder result = new(winFormsText.Length + 1);
        for (int i = 0; i < winFormsText.Length; i++)
        {
            char c = winFormsText[i];
            if (c == WinFormsMarker)
            {
                if (i + 1 < winFormsText.Length && winFormsText[i + 1] == WinFormsMarker)
                {
                    result.Append(WinFormsMarker);
                    i++;
                }
                else
                {
                    result.Append(AvaloniaMarker);
                }
            }
            else if (c == AvaloniaMarker)
            {
                result.Append(AvaloniaMarker).Append(AvaloniaMarker);
            }
            else
            {
                result.Append(c);
            }
        }

        return result.ToString();
    }

    /// <summary>Converts Avalonia access-key text back to WinForms form (<c>_File</c> to <c>&amp;File</c>).</summary>
    public static string ToWinForms(string avaloniaText)
    {
        ArgumentNullException.ThrowIfNull(avaloniaText);
        StringBuilder result = new(avaloniaText.Length + 1);
        for (int i = 0; i < avaloniaText.Length; i++)
        {
            char c = avaloniaText[i];
            if (c == AvaloniaMarker)
            {
                if (i + 1 < avaloniaText.Length && avaloniaText[i + 1] == AvaloniaMarker)
                {
                    result.Append(AvaloniaMarker);
                    i++;
                }
                else
                {
                    result.Append(WinFormsMarker);
                }
            }
            else if (c == WinFormsMarker)
            {
                result.Append(WinFormsMarker).Append(WinFormsMarker);
            }
            else
            {
                result.Append(c);
            }
        }

        return result.ToString();
    }

    /// <summary>
    ///  Converts <paramref name="winFormsText"/> for a menu item, button or label: with access keys as on
    ///  Linux and Windows, or without them (macOS, D23), escaping literal underscores so Avalonia shows them.
    /// </summary>
    public static string ForDisplay(string winFormsText, bool showAccessKeys)
    {
        ArgumentNullException.ThrowIfNull(winFormsText);
        if (showAccessKeys)
        {
            return FromWinForms(winFormsText);
        }

        string escapedUnderscore = new(AvaloniaMarker, 2);
        return StripWinForms(winFormsText).Replace(AvaloniaMarker.ToString(), escapedUnderscore, StringComparison.Ordinal);
    }

    /// <summary>Removes WinForms access-key markers, for places without access keys (window titles).</summary>
    public static string StripWinForms(string winFormsText)
    {
        ArgumentNullException.ThrowIfNull(winFormsText);
        const string escaped = "&&";
        const string placeholder = "\0";
        return winFormsText.Replace(escaped, placeholder, StringComparison.Ordinal)
            .Replace(WinFormsMarker.ToString(), string.Empty, StringComparison.Ordinal)
            .Replace(placeholder, WinFormsMarker.ToString(), StringComparison.Ordinal);
    }
}
