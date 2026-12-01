namespace GitExtensions.Extensibility.Translations;

/// <summary>
///  Gives the neutral translation engine access to the items of one front end: which named items a view has,
///  which of their properties are translatable, and how to read and write them.
/// </summary>
/// <remarks>
///  Property ids keep the xlf form (<c>Text</c>, <c>ToolTipText</c>, <c>Item0</c>, …), so the existing
///  translations apply unchanged. Each front end maps the ids to its own properties.
/// </remarks>
public interface ITranslatableItemAdapter
{
    /// <summary>
    ///  Returns the named items of <paramref name="view"/>, starting with <c>("$this", view)</c>.
    /// </summary>
    IEnumerable<(string Name, object Item)> GetNamedItems(object view);

    /// <summary>
    ///  Returns the ids of the translatable properties of <paramref name="item"/>.
    /// </summary>
    IEnumerable<string> GetTranslatableProperties(object item);

    /// <summary>
    ///  Returns the current value of the property <paramref name="property"/> of <paramref name="item"/>.
    /// </summary>
    string? GetValue(object item, string property);

    /// <summary>
    ///  Sets the property <paramref name="property"/> of <paramref name="item"/> to the translated <paramref name="value"/>.
    /// </summary>
    void Apply(object item, string property, string value);
}
