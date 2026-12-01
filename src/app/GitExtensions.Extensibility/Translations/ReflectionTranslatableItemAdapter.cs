using System.Collections;
using System.Globalization;
using System.Reflection;
using GitExtensions.Extensibility.Translations.Xliff;

namespace GitExtensions.Extensibility.Translations;

/// <summary>
///  The front-end-neutral adapter: named items are the object's fields, and the translatable properties are
///  its string properties named <c>Text</c>, <c>Caption</c>, <c>ToolTipText</c>, … (or those listed by
///  <see cref="LocalizablePropertiesAttribute"/>). A string list property listed by
///  <see cref="LocalizablePropertiesAttribute"/> is translated per entry as <c>Item0</c>, <c>Item1</c>, ….
/// </summary>
public sealed class ReflectionTranslatableItemAdapter : ITranslatableItemAdapter
{
    /// <summary>The name under which a view itself is listed.</summary>
    public const string ThisName = "$this";

    private const string ListItemPrefix = "Item";

    private const BindingFlags PropertyFlags
        = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;

    private static readonly string[] _defaultTranslatableProperties =
    [
        "AccessibleDescription",
        "AccessibleName",
        "Caption",
        "Text",
        "ToolTipText",
        "Title"
    ];

    /// <summary>Gets the shared instance.</summary>
    public static ReflectionTranslatableItemAdapter Instance { get; } = new();

    /// <inheritdoc/>
    public IEnumerable<(string Name, object Item)> GetNamedItems(object view)
        => TranslationUtil.GetObjFields(view, ThisName);

    /// <inheritdoc/>
    public IEnumerable<string> GetTranslatableProperties(object item)
    {
        ArgumentNullException.ThrowIfNull(item);
        string[]? attributeProperties = item.GetType().GetCustomAttribute<LocalizablePropertiesAttribute>()?.TranslatableProperties;
        string[] names = attributeProperties ?? _defaultTranslatableProperties;

        foreach (PropertyInfo property in item.GetType().GetProperties(PropertyFlags))
        {
            if (!names.Contains(property.Name, StringComparer.Ordinal) || property.GetIndexParameters().Length != 0)
            {
                continue;
            }

            if (property.PropertyType == typeof(string))
            {
                yield return property.Name;
            }
            else if (attributeProperties is not null && property.GetValue(item, null) is IList list)
            {
                for (int index = 0; index < list.Count; index++)
                {
                    if (list[index] is string)
                    {
                        yield return ListItemPrefix + index.ToString(CultureInfo.InvariantCulture);
                    }
                }
            }
        }
    }

    /// <inheritdoc/>
    public string? GetValue(object item, string property)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (TryGetListEntry(item, property, out IList? list, out int index))
        {
            return list[index] as string;
        }

        return item.GetType().GetProperty(property, PropertyFlags)?.GetValue(item, null) as string;
    }

    /// <inheritdoc/>
    public void Apply(object item, string property, string value)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (TryGetListEntry(item, property, out IList? list, out int index))
        {
            list[index] = value;
            return;
        }

        PropertyInfo? propertyInfo = item.GetType().GetProperty(property, PropertyFlags);
        if (propertyInfo is not null && propertyInfo.PropertyType == typeof(string) && propertyInfo.CanWrite)
        {
            propertyInfo.SetValue(item, value, null);
        }
    }

    private static bool TryGetListEntry(object item, string property, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out IList? list, out int index)
    {
        list = null;
        index = -1;
        if (!property.StartsWith(ListItemPrefix, StringComparison.Ordinal)
            || !int.TryParse(property.AsSpan(ListItemPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out index))
        {
            return false;
        }

        string[]? attributeProperties = item.GetType().GetCustomAttribute<LocalizablePropertiesAttribute>()?.TranslatableProperties;
        if (attributeProperties is null)
        {
            return false;
        }

        foreach (string name in attributeProperties)
        {
            if (item.GetType().GetProperty(name, PropertyFlags)?.GetValue(item, null) is IList candidate && index < candidate.Count)
            {
                list = candidate;
                return true;
            }
        }

        return false;
    }
}
