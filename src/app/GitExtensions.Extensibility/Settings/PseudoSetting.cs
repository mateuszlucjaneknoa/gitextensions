namespace GitExtensions.Extensibility.Settings;

/// <summary>
///  Not a real setting (it saves no value). The front end shows its <see cref="Text"/> as read-only text,
///  for example an explanation or a link.
/// </summary>
public class PseudoSetting : ISetting
{
    private const string DefaultCaption = "    ";

    /// <summary>
    ///  Creates a read-only text entry.
    /// </summary>
    /// <param name="text">The text to show.</param>
    /// <param name="caption">The caption.</param>
    /// <param name="height">The height of a multi-line text box, or <see langword="null"/> for a single line.</param>
    public PseudoSetting(string text, string caption = DefaultCaption, int? height = null)
    {
        Text = text;
        Caption = caption;
        Height = height;
    }

    public string Name { get; } = "PseudoSetting";
    public string Caption { get; }

    /// <summary>
    ///  Gets the text to show.
    /// </summary>
    public string Text { get; }

    /// <summary>
    ///  Gets the height of a multi-line text box, or <see langword="null"/> for a single line.
    /// </summary>
    public int? Height { get; }

    /// <summary>
    ///  Gets whether the text is shown on several lines.
    /// </summary>
    public bool IsMultiline => Height.HasValue;
}
