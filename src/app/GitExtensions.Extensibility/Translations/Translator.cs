using GitExtensions.Extensibility.Translations.Xliff;

namespace GitExtensions.Extensibility.Translations;

public static class Translator
{
    private const string EnglishTranslationName = "English";
    private const string TranslationFileExtension = ".xlf";

    // Try to cache the translation as long as possible
    private static IDictionary<string, TranslationFile> _translation = new Dictionary<string, TranslationFile>();
    private static string? _name;

    public static IDictionary<string, TranslationFile> GetTranslation(string? translationName)
    {
        if (string.IsNullOrEmpty(translationName))
        {
            _translation = new Dictionary<string, TranslationFile>();
        }
        else if (translationName != _name)
        {
            _translation = new Dictionary<string, TranslationFile>();
            string translationsDir = GetTranslationDir();
            if (Directory.Exists(translationsDir))
            {
                foreach (string file in GetTranslationFiles(translationsDir, translationName))
                {
                    string name = Path.GetFileNameWithoutExtension(file)[translationName.Length..];
                    TranslationFile t = TranslationSerializer.Deserialize(file) ??
                            new TranslationFile();
                    t.SourceLanguage = t.TranslationCategories.FirstOrDefault()?.SourceLanguage;
                    t.TargetLanguage = t.TranslationCategories.FirstOrDefault()?.TargetLanguage;
                    _translation[name] = t;
                }
            }
        }

        _name = translationName;
        return _translation;
    }

    /// <summary>
    ///  Returns the files of <paramref name="translationName"/>: <c>&lt;name&gt;.xlf</c> and <c>&lt;name&gt;.&lt;part&gt;.xlf</c>
    ///  (for example <c>.Plugins</c>), main file first, in a fixed order. A regional variant whose name starts with the
    ///  same text (<c>Spanish (Argentina).xlf</c>, <c>th_TH.xlf</c>) is not part of it: every returned file is applied in
    ///  turn, so a variant would override the language by the file system's enumeration order.
    /// </summary>
    internal static IEnumerable<string> GetTranslationFiles(string translationsDir, string translationName)
    {
        const string partSeparator = ".";
        return Directory.EnumerateFiles(translationsDir, translationName + "*" + TranslationFileExtension)
            .Where(file =>
            {
                string name = Path.GetFileNameWithoutExtension(file);
                return name.Equals(translationName, StringComparison.OrdinalIgnoreCase)
                    || (name.StartsWith(translationName + partSeparator, StringComparison.OrdinalIgnoreCase) && name.Length > translationName.Length + 1);
            })
            .OrderBy(file => Path.GetFileNameWithoutExtension(file).Length)
            .ThenBy(file => file, StringComparer.Ordinal);
    }

    public static string GetTranslationDir()
    {
        return Path.Join(Path.GetDirectoryName(typeof(Translator).Assembly.Location)!, "Translation");
    }

    public static string[] GetAllTranslations()
    {
        List<string> translations = [];
        try
        {
            string translationDir = GetTranslationDir();
            if (!Directory.Exists(translationDir))
            {
                return [];
            }

            foreach (string fileName in Directory.GetFiles(translationDir, "*.xlf"))
            {
                string name = Path.GetFileNameWithoutExtension(fileName);
                if (name.IndexOf('.') > 0)
                {
                    continue;
                }

                if (string.Compare(EnglishTranslationName, name, StringComparison.CurrentCultureIgnoreCase) == 0)
                {
                    continue;
                }

                translations.Add(name);
            }
        }
        catch
        {
        }

        return [.. translations];
    }

    public static void Translate(ITranslate obj, string? translationName)
    {
        IDictionary<string, TranslationFile> translation = GetTranslation(translationName);
        if (translation.Count == 0)
        {
            return;
        }

        foreach (KeyValuePair<string, TranslationFile> pair in translation)
        {
            obj.TranslateItems(pair.Value);
        }
    }
}
