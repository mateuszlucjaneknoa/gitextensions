using GitExtensions.Extensibility.Translations;

namespace GitUI.AvaloniaTests.Acceptance.GE006;

/// <summary>
///  GE-006 AC2: the app uses the configured language. Several languages are a prefix of a regional variant
///  ("Spanish" / "Spanish (Argentina)", "Portuguese" / "Portuguese (Brazil)", "th" / "th_TH", "vi" / "vi_VN").
///  Every file of the returned set is applied in turn, so a variant's file must not be part of it: otherwise the
///  last file in the file system's enumeration order wins (alphabetical on NTFS, not on tmpfs or ext4).
/// </summary>
[TestFixture]
public sealed class ConfiguredLanguageAcceptanceTests
{
    private const string MainFile = "";
    private const string FileSuffixSeparator = ".";

    [TearDown]
    public void TearDown()
    {
        // Clear the translator's cache, so later tests load their own language.
        Translator.GetTranslation(null);
    }

    // AC2: choosing a language loads only its own files (the language file and its ".Plugins" file),
    // never the files of a regional variant whose name starts with the same text.
    [TestCase("Spanish")]
    [TestCase("Portuguese")]
    [TestCase("th")]
    [TestCase("vi")]
    public void AC2_LanguageThatPrefixesARegionalVariant_LoadsOnlyItsOwnFiles(string language)
    {
        IEnumerable<string> loaded = Translator.GetTranslation(language).Keys;

        loaded.Should().Contain(MainFile);
        loaded.Should().OnlyContain(suffix => suffix.Length == 0 || suffix.StartsWith(FileSuffixSeparator, StringComparison.Ordinal));
    }

    // AC2: a regional variant loads its own files, with its main file applied first (then ".Plugins").
    [TestCase("Spanish (Argentina)")]
    [TestCase("Portuguese (Brazil)")]
    [TestCase("th_TH")]
    [TestCase("vi_VN")]
    public void AC2_RegionalVariant_LoadsItsOwnFilesMainFileFirst(string language)
    {
        IEnumerable<string> loaded = Translator.GetTranslation(language).Keys;

        loaded.Should().NotBeEmpty();
        loaded.First().Should().Be(MainFile);
        loaded.Should().OnlyContain(suffix => suffix.Length == 0 || suffix.StartsWith(FileSuffixSeparator, StringComparison.Ordinal));
    }
}
