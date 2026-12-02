using Avalonia.Controls;
using GitExtensions.Extensibility.Translations;

namespace GitUI.AvaloniaTests.Translation;

/// <summary>
///  A test-only view under the FormBrowse category, to prove that Avalonia controls pick up the existing translations.
/// </summary>
[TranslationCategory(Category)]
public sealed partial class FormBrowseTranslationView : UserControl
{
    public const string Category = "FormBrowse";

    public FormBrowseTranslationView()
    {
        InitializeComponent();
    }
}
