using GitCommands;
using GitExtensions.Extensibility;

namespace ResourceManager.CommitDataRenders;

/// <summary>
/// Renders commit information in a tabular format with data columns aligned with spaces.
/// </summary>
public sealed class MonospacedHeaderRenderStyleProvider : IHeaderRenderStyleProvider
{
    private readonly int _maxLength;

    public MonospacedHeaderRenderStyleProvider()
    {
        string[] strings =
        [
            TranslatedStrings.Author,
            TranslatedStrings.AuthorDate,
            TranslatedStrings.Committer,
            TranslatedStrings.CommitDate,
            TranslatedStrings.CommitHash,
            TranslatedStrings.GetChildren(10), // assume text for plural case is longer
            TranslatedStrings.GetParents(10)
        ];

        _maxLength = strings.Select(s => s.Length).Max() + 2;
    }

    /// <summary>
    ///  Gets the user's monospace font; <see langword="null"/> means the platform's monospace font.
    /// </summary>
    public FontDescriptor? Font => AppSettings.MonospaceFont;

    public bool IsMonospaced => true;

    public int GetMaxWidth() => _maxLength;

    public IEnumerable<int> GetTabStops() => [];
}
