namespace GitExtensions.Extensibility.Translations;

/// <summary>
///  Sets the translation category (the xlf <c>&lt;file original="…"&gt;</c>) of a type, decoupled from its CLR name.
///  A view and its view model carry the same category, which is the name of the original form.
/// </summary>
/// <param name="name">The category name.</param>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class TranslationCategoryAttribute(string name) : Attribute
{
    /// <summary>
    ///  Gets the category name.
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    ///  Returns the translation category of <paramref name="obj"/>: the <see cref="TranslationCategoryAttribute"/>
    ///  on its type, otherwise the type name.
    /// </summary>
    public static string Of(object obj)
    {
        ArgumentNullException.ThrowIfNull(obj);
        return Of(obj.GetType());
    }

    /// <summary>
    ///  Returns the translation category of <paramref name="type"/>: its <see cref="TranslationCategoryAttribute"/>,
    ///  otherwise its name.
    /// </summary>
    public static string Of(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        TranslationCategoryAttribute? attribute = (TranslationCategoryAttribute?)GetCustomAttribute(type, typeof(TranslationCategoryAttribute), inherit: false);
        return attribute?.Name ?? type.Name;
    }
}
