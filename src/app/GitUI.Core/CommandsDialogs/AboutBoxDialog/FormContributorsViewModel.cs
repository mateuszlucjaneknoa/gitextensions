using GitExtensions.Extensibility.Translations;
using ResourceManager;

namespace GitUI.CommandsDialogs.AboutBoxDialog;

/// <summary>
///  The contributors dialog (WinForms <c>FormContributors</c>), opened from the About box: one tab each for the
///  developers (the team, then the contributors), the translators and the designers.
/// </summary>
/// <remarks>
///  Its texts have no entries in the existing translations (the WinForms form built its controls in code), so they
///  stay English in every language, as in WinForms.
/// </remarks>
[TranslationCategory(Category)]
public sealed class FormContributorsViewModel
{
    /// <summary>The translation category: the WinForms form name.</summary>
    public const string Category = "FormContributors";

    private const string DevelopersFormat = "{0}:{4}{1}{4}{4}{2}:{4}{3}";

    private readonly TranslationString _developers = new("Developers");
    private readonly TranslationString _translators = new("Translators");
    private readonly TranslationString _designers = new("Designers");
    private readonly TranslationString _team = new("Team");
    private readonly TranslationString _contributors = new("Contributors");
    private readonly TranslationString _caption = new("The application would not be possible without...");

    private readonly ContributorList _list;

    /// <summary>Initializes a new instance of the <see cref="FormContributorsViewModel"/> class.</summary>
    public FormContributorsViewModel(ContributorList list)
    {
        _list = list;
    }

    /// <summary>Gets the window title.</summary>
    public string Caption => _caption.Text;

    /// <summary>Gets the caption of the developers tab.</summary>
    public string DevelopersHeader => _developers.Text;

    /// <summary>Gets the caption of the translators tab.</summary>
    public string TranslatorsHeader => _translators.Text;

    /// <summary>Gets the caption of the designers tab.</summary>
    public string DesignersHeader => _designers.Text;

    /// <summary>Gets the text of the developers tab: the team, then the contributors.</summary>
    public string DevelopersText => string.Format(
        DevelopersFormat,
        _team.Text,
        ContributorList.ToSingleLine(_list.Team),
        _contributors.Text,
        ContributorList.ToSingleLine(_list.Coders),
        Environment.NewLine);

    /// <summary>Gets the text of the translators tab.</summary>
    public string TranslatorsText => ContributorList.ToSingleLine(_list.Translators);

    /// <summary>Gets the text of the designers tab.</summary>
    public string DesignersText => ContributorList.ToSingleLine(_list.Designers);
}
