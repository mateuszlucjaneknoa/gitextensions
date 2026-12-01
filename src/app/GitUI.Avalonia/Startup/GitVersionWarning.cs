using GitExtensions.Extensibility.Translations;
using ResourceManager;

namespace GitUI.Avalonia.Startup;

/// <summary>The warning for an unsupported git, with the key of the WinForms <c>ChecklistSettingsPage</c>.</summary>
[TranslationCategory("ChecklistSettingsPage")]
internal sealed class GitVersionWarning : Translate
{
    // The field name is the translation id: keep it as in GitUI/CommandsDialogs/SettingsDialog/Pages/ChecklistSettingsPage.cs.
    private readonly TranslationString _wrongGitVersion =
        new("Git found but version {0} is not supported. Upgrade to version {1} or later");

    public GitVersionWarning(string? translationName)
    {
        Translator.Translate(this, translationName);
    }

    public string Format(string version, string recommendedVersion) => string.Format(_wrongGitVersion.Text, version, recommendedVersion);
}
