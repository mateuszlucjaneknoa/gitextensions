using GitExtensions.Extensibility.Translations;
using GitExtensions.Extensibility.Translations.Xliff;
using ResourceManager;

namespace ResourceManagerTests.Translation;

/// <summary>
///  GE-005 AC2: the existing .xlf files load unchanged through the neutral translation engine, on Linux and macOS.
/// </summary>
[TestFixture]
public sealed class XlfLoadingTests
{
    private const string RepositoryMarker = "global.json";
    private const string GermanFile = "German.xlf";

    private static string TranslationDirectory
    {
        get
        {
            DirectoryInfo? directory = new(TestContext.CurrentContext.TestDirectory);
            while (directory is not null && !File.Exists(Path.Join(directory.FullName, RepositoryMarker)))
            {
                directory = directory.Parent;
            }

            directory.Should().NotBeNull("the tests run inside the repository");
            return Path.Join(directory!.FullName, "src", "app", "GitUI", "Translation");
        }
    }

    private static IEnumerable<string> XlfFiles()
        => Directory.EnumerateFiles(TranslationDirectory, "*.xlf").Select(Path.GetFileName)!;

    [TestCaseSource(nameof(XlfFiles))]
    public void Every_xlf_file_should_deserialize_with_categories(string fileName)
    {
        TranslationFile? file = TranslationSerializer.Deserialize(Path.Join(TranslationDirectory, fileName));

        file.Should().NotBeNull();
        file!.TranslationCategories.Should().NotBeEmpty();
        file.TranslationCategories.Should().OnlyContain(category => !string.IsNullOrEmpty(category.Name));
    }

    [Test]
    public void German_xlf_should_translate_TranslatedStrings_through_the_neutral_engine()
    {
        TranslationFile german = TranslationSerializer.Deserialize(Path.Join(TranslationDirectory, GermanFile))!;
        TranslatedStrings strings = new();

        strings.TranslateItems(german);

        GetText(strings, "_autostash").Should().Be("Automatischer Stash");
        GetText(strings, "_dateText").Should().Be("Datum");
        GetText(strings, "_installGitInstructions").Should().Be("Git installieren...");
        GetText(strings, "_secondsAgo").Should().Be("vor {0} {1:Sekunde|Sekunden}");
    }

    [Test]
    public void English_xlf_should_hold_every_key_TranslatedStrings_emits()
    {
        TranslationFile english = TranslationSerializer.Deserialize(Path.Join(TranslationDirectory, "English.xlf"))!;
        TranslationFile collected = new("en", null);

        new TranslatedStrings().AddTranslationItems(collected);

        IEnumerable<string> emitted = Ids(collected, nameof(TranslatedStrings));
        Ids(english, nameof(TranslatedStrings)).Should().Contain(emitted);
    }

    private static IEnumerable<string> Ids(TranslationFile file, string category)
        => file.FindOrAddTranslationCategory(category).Body.TranslationItems.Select(item => item.Id);

    private static string GetText(object translated, string fieldName)
    {
        object item = TranslationUtil.GetObjFields(translated, objName: null).Single(field => field.Name == fieldName).Item;
        return ReflectionTranslatableItemAdapter.Instance.GetValue(item, "Text")!;
    }
}
