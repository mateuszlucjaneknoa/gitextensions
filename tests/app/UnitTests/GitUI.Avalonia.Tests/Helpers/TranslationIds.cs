using GitExtensions.Extensibility.Translations;
using GitExtensions.Extensibility.Translations.Xliff;

namespace GitUI.AvaloniaTests.Helpers;

/// <summary>Reads the ids (<c>item.property</c>) of a category from the app's own copy of an xlf file.</summary>
public static class TranslationIds
{
    /// <summary>The source of every key: the English translation.</summary>
    public const string EnglishFile = "English.xlf";

    /// <summary>Returns the ids of <paramref name="category"/> in <paramref name="fileName"/>; empty when the category is absent.</summary>
    public static IReadOnlySet<string> Of(string category, string fileName = EnglishFile)
    {
        TranslationFile file = TranslationSerializer.Deserialize(Path.Join(Translator.GetTranslationDir(), fileName))
            ?? throw new InvalidOperationException($"{fileName} could not be read.");
        return (file.GetTranslationCategory(category)?.Body.TranslationItems ?? [])
            .Select(item => $"{item.Name}.{item.Property}")
            .ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>Returns the translated value of one id, or <see langword="null"/>.</summary>
    public static string? Value(string category, string item, string property, string fileName)
    {
        TranslationFile file = TranslationSerializer.Deserialize(Path.Join(Translator.GetTranslationDir(), fileName))
            ?? throw new InvalidOperationException($"{fileName} could not be read.");
        return file.GetTranslationCategory(category)?.Body.GetTranslationItem(item, property)?.Value;
    }
}
