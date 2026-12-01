using GitExtensions.Extensibility.Translations;

namespace GitExtensions.ExtensibilityTests.Translations;

[TestFixture]
public sealed class TranslatorTests
{
    private string _directory = null!;

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Join(Path.GetTempPath(), "GE-TranslatorTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        foreach (string name in new[] { "Spanish (Argentina).Plugins", "th_TH", "Spanish.Plugins", "Spanish (Argentina)", "Spanish", "th", "th.Plugins", "Spanishx" })
        {
            File.WriteAllText(Path.Join(_directory, name + ".xlf"), string.Empty);
        }
    }

    [TearDown]
    public void TearDown() => Directory.Delete(_directory, recursive: true);

    [TestCase("Spanish", "Spanish", "Spanish.Plugins")]
    [TestCase("th", "th", "th.Plugins")]
    public void GetTranslationFiles_should_return_only_the_language_and_its_parts_main_file_first(string language, string main, string part)
    {
        Translator.GetTranslationFiles(_directory, language).Select(Path.GetFileNameWithoutExtension).Should().Equal(main, part);
    }

    [Test]
    public void GetTranslationFiles_should_return_a_regional_variant_by_its_own_name()
    {
        Translator.GetTranslationFiles(_directory, "Spanish (Argentina)").Select(Path.GetFileNameWithoutExtension)
            .Should().Equal("Spanish (Argentina)", "Spanish (Argentina).Plugins");
    }
}
