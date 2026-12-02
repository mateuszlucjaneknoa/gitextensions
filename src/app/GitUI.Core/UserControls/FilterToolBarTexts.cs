using GitExtensions.Extensibility.Translations;
using ResourceManager;

namespace GitUI.UserControls;

/// <summary>
///  The texts the WinForms FilterToolBar took from GitUI's shared strings (<c>TranslatedStrings</c> category, same
///  ids): the tooltips of the reflog and first-parent buttons. Translated with the main window's localizer.
/// </summary>
[TranslationCategory(Category)]
public sealed class FilterToolBarTexts
{
    /// <summary>The translation category: WinForms GitUI's <c>TranslatedStrings</c>.</summary>
    public const string Category = "TranslatedStrings";

    private readonly TranslationString _showOnlyFirstParent = new("Show only first parent");
    private readonly TranslationString _showReflogTooltip = new("Show all reflog references");

    /// <summary>Gets the tooltip of the first-parent button.</summary>
    public string ShowOnlyFirstParent => _showOnlyFirstParent.Text;

    /// <summary>Gets the tooltip of the reflog button.</summary>
    public string ShowReflogTooltip => _showReflogTooltip.Text;
}
