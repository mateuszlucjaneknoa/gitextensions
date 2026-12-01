using System.Globalization;

namespace GitExtensions.Extensibility;

/// <summary>
///  Converts a <see cref="FontDescriptor"/> to and from its settings text, <c>Family;size;_IC_;bold;italic</c>.
/// </summary>
public static class FontParser
{
    private const string InvariantCultureId = "_IC_";

    /// <summary>
    ///  Returns the settings text of <paramref name="value"/>.
    /// </summary>
    public static string AsString(this FontDescriptor value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return string.Format(CultureInfo.InvariantCulture,
            "{0};{1};{2};{3};{4}", value.Family, value.SizeInPoints, InvariantCultureId, value.Bold ? 1 : 0, value.Italic ? 1 : 0);
    }

    /// <summary>
    ///  Parses settings text, or returns <paramref name="defaultValue"/> if the text is empty or invalid.
    /// </summary>
    public static FontDescriptor? Parse(this string? value, FontDescriptor? defaultValue)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return defaultValue;
        }

        string[] parts = value.Split(';');
        if (parts.Length < 2)
        {
            return defaultValue;
        }

        try
        {
            string fontSize;
            if (parts.Length == 3 && parts[2] == InvariantCultureId)
            {
                fontSize = parts[1];
            }
            else
            {
                fontSize = parts[1].Replace(",", CultureInfo.InvariantCulture.NumberFormat.NumberDecimalSeparator);
                fontSize = fontSize.Replace(".", CultureInfo.InvariantCulture.NumberFormat.NumberDecimalSeparator);
            }

            bool bold = parts.Length > 3 && parts[3] == "1";
            bool italic = parts.Length > 4 && parts[4] == "1";
            float size = float.Parse(fontSize, CultureInfo.InvariantCulture);
            if (string.IsNullOrWhiteSpace(parts[0]) || !float.IsFinite(size) || size <= 0)
            {
                return defaultValue;
            }

            return new FontDescriptor(parts[0], size, bold, italic);
        }
        catch
        {
            return defaultValue;
        }
    }
}
