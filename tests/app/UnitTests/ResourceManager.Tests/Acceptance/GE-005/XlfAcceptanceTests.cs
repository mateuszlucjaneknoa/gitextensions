using GitExtensions.Extensibility.Translations.Xliff;
using ResourceManager;

namespace ResourceManagerTests.Acceptance.GE005;

/// <summary>
///  GE-005 AC2: the existing .xlf files load unchanged through the neutral engine, so translated wording stays familiar.
/// </summary>
[TestFixture]
public sealed class XlfAcceptanceTests
{
    private const string RepositoryMarker = "global.json";
    private const string EnglishFile = "English.xlf";
    private const string GermanFile = "German.xlf";

    // AC2: the per-file test cases are generated from this folder; if it moved or were empty, they would silently vanish.
    [Test]
    public void AC2_TranslationFolder_HoldsEnglishAndOtherLanguages()
    {
        IEnumerable<string> files = XlfFiles();

        files.Should().Contain([EnglishFile, GermanFile]);
    }

    // AC2: every .xlf file not only deserialises but is applied through the neutral engine without errors.
    [TestCaseSource(nameof(XlfFiles))]
    public void AC2_EveryXlfFile_AppliesToTranslatedStringsWithoutErrors(string fileName)
    {
        TranslationFile file = TranslationSerializer.Deserialize(Path.Join(TranslationDirectory, fileName))!;
        TranslatedStrings strings = new();

        Action translate = () => strings.TranslateItems(file);

        translate.Should().NotThrow();
    }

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
        => Directory.EnumerateFiles(TranslationDirectory, "*.xlf").Select(path => Path.GetFileName(path));
}
