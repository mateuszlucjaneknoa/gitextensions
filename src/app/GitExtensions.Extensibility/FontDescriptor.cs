namespace GitExtensions.Extensibility;

/// <summary>
///  A UI-neutral description of a font. Each front end converts it to its own font type.
/// </summary>
/// <remarks>
///  A font setting that is not set is <see langword="null"/>, which means the platform's UI font or
///  monospace font; the front end resolves it.
/// </remarks>
/// <param name="Family">The font family name.</param>
/// <param name="SizeInPoints">The size in points.</param>
/// <param name="Bold">Whether the font is bold.</param>
/// <param name="Italic">Whether the font is italic.</param>
public sealed record FontDescriptor(string Family, float SizeInPoints, bool Bold = false, bool Italic = false);
