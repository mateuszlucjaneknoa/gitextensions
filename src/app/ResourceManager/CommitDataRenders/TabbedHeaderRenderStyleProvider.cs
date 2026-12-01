using GitCommands;
using GitExtensions.Extensibility;

namespace ResourceManager.CommitDataRenders;

public sealed class TabbedHeaderRenderStyleProvider : IHeaderRenderStyleProvider
{
    private readonly IReadOnlyList<int> _tabStops;

    /// <summary>
    ///  Creates the provider.
    /// </summary>
    /// <param name="measureTextWidth">Measures the width of a text in the header font, in pixels; provided by the front end.</param>
    public TabbedHeaderRenderStyleProvider(Func<string, int> measureTextWidth)
    {
        ArgumentNullException.ThrowIfNull(measureTextWidth);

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

        int tabStop = strings
            .Select(s => measureTextWidth(s + "  "))
            .Max();

        // simulate a two column layout even when there's more then one tab used
        _tabStops = new[] { tabStop, tabStop + 1, tabStop + 2, tabStop + 3 };
    }

    public FontDescriptor? Font => AppSettings.Font;

    public bool IsMonospaced => false;

    public int GetMaxWidth() => 16;

    public IEnumerable<int> GetTabStops() => _tabStops;
}
