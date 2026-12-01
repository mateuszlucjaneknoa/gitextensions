using GitExtensions.Extensibility.Translations;
using ResourceManager;

namespace GitUI.AvaloniaTests.Translation;

/// <summary>
///  A test-only view model whose <see cref="TranslationString"/> field moved out of the form, under the form's category.
/// </summary>
[TranslationCategory(FormBrowseTranslationView.Category)]
public sealed class FormBrowseTranslationViewModel
{
    private readonly TranslationString _closeAll = new("Close all windows");

    public string CloseAll => _closeAll.Text;
}
