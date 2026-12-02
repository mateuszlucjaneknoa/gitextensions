using GitExtensions.Extensibility.Translations.Xliff;
using GitExtensions.ExtensibilityTests.Translations;

namespace GitExtensions.ExtensibilityTests.Acceptance.GE002;

/// <summary>
///  GE-002 AC3: new tests cover the neutral translation core. Edge cases of applying a translation.
/// </summary>
[TestFixture]
public sealed class TranslationCoreAcceptanceTests
{
    private const string Category = nameof(SampleView);
    private const string ButtonName = "_button";
    private const string TextProperty = "Text";
    private const string EnglishText = "&Commit";
    private const string GermanText = "&Committen";

    // AC3: an item whose translation is empty (untranslated in the .xlf file) keeps its English text.
    [Test]
    public void AC3_EmptyTranslation_KeepsTheOriginalText()
    {
        TranslationFile file = CreateFile(Category, translation: "");
        SampleView view = new();

        TranslationUtil.TranslateItemsFromFields(Category, view, file);

        view.Button.Text.Should().Be(EnglishText);
    }

    // AC3: translating a view twice (for example after the language is reloaded) gives the same result.
    [Test]
    public void AC3_TranslatingTwice_GivesTheSameResult()
    {
        TranslationFile file = CreateFile(Category, GermanText);
        SampleView view = new();

        TranslationUtil.TranslateItemsFromFields(Category, view, file);
        TranslationUtil.TranslateItemsFromFields(Category, view, file);

        view.Button.Text.Should().Be(GermanText);
    }

    // AC3: a translation filed under another category is not applied to this view.
    [Test]
    public void AC3_TranslationOfAnotherCategory_IsNotApplied()
    {
        TranslationFile file = CreateFile("OtherView", GermanText);
        SampleView view = new();

        TranslationUtil.TranslateItemsFromFields(Category, view, file);

        view.Button.Text.Should().Be(EnglishText);
    }

    private static TranslationFile CreateFile(string category, string translation)
    {
        TranslationFile file = new("en", "de");
        file.FindOrAddTranslationCategory(category).Body.AddTranslationItem(new TranslationItem(ButtonName, TextProperty, EnglishText, translation));
        return file;
    }
}
