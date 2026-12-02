using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using GitExtensions.Extensibility.Translations;
using GitExtensions.Extensibility.Translations.Xliff;
using GitUI.Avalonia.Translation;
using GitUI.AvaloniaTests.Translation;

namespace GitUI.AvaloniaTests.Acceptance.GE005;

/// <summary>
///  GE-005 AC3: an Avalonia control picks up a translated string from an existing .xlf file. Edge cases.
/// </summary>
[TestFixture]
public sealed class ViewTranslationAcceptanceTests
{
    private const string RepositoryMarker = "global.json";
    private const string GermanFile = "German.xlf";
    private const string UntranslatedName = "ge005KeyNotInAnyXlfButton";
    private const string UntranslatedText = "Keep this text";
    private const string HelpMenuItem = "helpToolStripMenuItem";
    private const string GermanHelp = "_Hilfe";

    // AC3: a named control whose key is not in the .xlf file keeps its English text.
    [AvaloniaTest]
    public void AC3_ControlWithoutAKeyInTheXlf_KeepsItsEnglishText()
    {
        FormBrowseTranslationView view = new();
        Button untranslated = new() { Name = UntranslatedName, Content = UntranslatedText };
        ((DockPanel)view.Content!).Children.Add(untranslated);

        ViewTranslator.Translate(view, viewModel: null, LoadTranslation(GermanFile), AvaloniaTranslatableItemAdapter.Instance);

        untranslated.Content.Should().Be(UntranslatedText);
        view.FindControl<MenuItem>(HelpMenuItem)!.Header.Should().Be(GermanHelp);
    }

    // AC3: translating a view twice gives the same result (access keys are not converted twice).
    [AvaloniaTest]
    public void AC3_TranslatingTwice_KeepsTheTranslatedHeaderAndAccessKey()
    {
        FormBrowseTranslationView view = new();
        TranslationFile german = LoadTranslation(GermanFile);

        ViewTranslator.Translate(view, viewModel: null, german, AvaloniaTranslatableItemAdapter.Instance);
        ViewTranslator.Translate(view, viewModel: null, german, AvaloniaTranslatableItemAdapter.Instance);

        view.FindControl<MenuItem>(HelpMenuItem)!.Header.Should().Be(GermanHelp);
    }

    private static TranslationFile LoadTranslation(string fileName)
    {
        DirectoryInfo? directory = new(TestContext.CurrentContext.TestDirectory);
        while (directory is not null && !File.Exists(Path.Join(directory.FullName, RepositoryMarker)))
        {
            directory = directory.Parent;
        }

        directory.Should().NotBeNull("the tests run inside the repository");
        return TranslationSerializer.Deserialize(Path.Join(directory!.FullName, "src", "app", "GitUI", "Translation", fileName))!;
    }
}
