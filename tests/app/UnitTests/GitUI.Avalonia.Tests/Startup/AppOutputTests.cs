using GitExtensions.Extensibility.Translations;

namespace GitUI.AvaloniaTests.Startup;

/// <summary>
///  The theme and translation files reach the output of every project that references GitUI.Avalonia (the app and
///  this test project), where the app looks for them (sanity S1). The app's own output gets the same items.
/// </summary>
[TestFixture]
public sealed class AppOutputTests
{
    [TestCase("invariant.css")]
    [TestCase("dark.css")]
    [TestCase("light+.css")]
    [TestCase("dark+.css")]
    public void Theme_files_should_be_next_to_the_app(string fileName)
    {
        File.Exists(Path.Join(AppContext.BaseDirectory, "Themes", fileName)).Should().BeTrue();
    }

    [Test]
    public void Translator_should_find_the_translations_next_to_the_app()
    {
        Translator.GetTranslationDir().Should().Be(Path.Join(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory), "Translation"));
        Translator.GetAllTranslations().Should().Contain(["German", "Spanish"]);
        File.Exists(Path.Join(Translator.GetTranslationDir(), "English.xlf")).Should().BeTrue();
    }
}
