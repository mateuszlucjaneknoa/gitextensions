using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace GitExtensions.Extensibility.Translations.Xliff;

public static class TranslationUtil
{
    private const BindingFlags _propertyFlags
        = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static |
          BindingFlags.NonPublic | BindingFlags.SetProperty;
    private const BindingFlags _fieldFlags
        = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static |
          BindingFlags.NonPublic | BindingFlags.SetField;

    /// <summary>The prefix of item names that are never translated.</summary>
    public const string NoTranslatePrefix = "_NO_TRANSLATE_";

    private const string TextProperty = "Text";
    private const string ToolTipTextProperty = "ToolTipText";

    private static readonly HashSet<string> _processedAssemblies = [];

    private static readonly string[] UnTranslatableDLLs =
    [
        "mscorlib",
        "Microsoft",
        "Presentation",
        "WindowsBase",
        "ICSharpCode",
        "access",
        "SMDiag",
        "System",
        "vshost",
        "RestSharp",
        "EnvDTE",
        "Newtonsoft",
        "ConEmuWinForms",
        "TranslationApp",
        "netstandard",
    ];

    private static bool AllowTranslateProperty([NotNullWhen(returnValue: true)] string? text)
    {
        if (text is null)
        {
            return false;
        }

        return text.Any(char.IsLetter);
    }

    public static IEnumerable<(string Name, object Item)> GetObjFields(object obj, string? objName)
    {
        if (objName is not null)
        {
            yield return (objName, obj);
        }

        foreach (FieldInfo field in obj.GetType().GetFields(_fieldFlags)!)
        {
            if (field.IsPublic && !field.IsInitOnly)
            {
                // if public AND modifiable (NOT readonly)
                Debug.WriteLine(string.Format("Skip field {0}.{1} [{2}]", obj.GetType().Name, field.Name, field.GetValue(obj)), "Translation");
                continue;
            }

            yield return (field.Name, field.GetValue(obj)!);
        }
    }

    public static void AddTranslationItem(string category, object obj, string propName, ITranslation translation)
    {
        PropertyInfo? property = obj?.GetType().GetProperty(propName, _propertyFlags);

        if (property?.GetValue(obj, null) is string value && AllowTranslateProperty(value))
        {
            translation.AddTranslationItem(category, propName, TextProperty, value);
        }
    }

    public static void AddTranslationItemsFromFields(string category, object obj, ITranslation translation)
    {
        if (obj is null)
        {
            return;
        }

        AddTranslationItemsFromList(category, translation, GetObjFields(obj, ReflectionTranslatableItemAdapter.ThisName));
    }

    public static void AddTranslationItemsFromList(string category, ITranslation translation, IEnumerable<(string Name, object Item)> items)
        => AddTranslationItemsFromList(category, translation, items, ReflectionTranslatableItemAdapter.Instance);

    /// <summary>
    ///  Adds the neutral (untranslated) values of the translatable properties of <paramref name="items"/> to <paramref name="translation"/>.
    /// </summary>
    public static void AddTranslationItemsFromList(string category, ITranslation translation, IEnumerable<(string Name, object Item)> items, ITranslatableItemAdapter adapter)
    {
        ArgumentNullException.ThrowIfNull(adapter);
        foreach ((string itemName, object itemObj) in items)
        {
            if (!IsTranslatableItem(itemName, itemObj))
            {
                continue;
            }

            foreach (string property in adapter.GetTranslatableProperties(itemObj))
            {
                string? value = adapter.GetValue(itemObj, property);
                if (AllowTranslateProperty(value))
                {
                    translation.AddTranslationItem(category, itemName, property, value);
                }
            }
        }
    }

    public static void TranslateItemsFromList(string category, ITranslation translation, IEnumerable<(string Name, object Item)> items)
        => TranslateItemsFromList(category, translation, items, ReflectionTranslatableItemAdapter.Instance);

    /// <summary>
    ///  Applies the translations in <paramref name="translation"/> to the translatable properties of <paramref name="items"/>.
    /// </summary>
    public static void TranslateItemsFromList(string category, ITranslation translation, IEnumerable<(string Name, object Item)> items, ITranslatableItemAdapter adapter)
    {
        ArgumentNullException.ThrowIfNull(adapter);
        foreach ((string itemName, object itemObj) in items)
        {
            // If a user control is being translated through its host (e.g. FilterToolBar hosted on FormBrowse,
            // whose translations are recorded under 'FormBrowse'), the host's "$this.Text" must not be applied
            // to the hosted control. So skip any "$this" whose category is not the one being translated.
            if (itemName == ReflectionTranslatableItemAdapter.ThisName && TranslationCategoryAttribute.Of(itemObj) != category)
            {
                Debug.WriteLine($"TRANSLATION: [{category}]: Skip '$this' for {itemObj.GetType().Name}");
                continue;
            }

            if (!IsTranslatableItem(itemName, itemObj))
            {
                continue;
            }

            foreach (string property in adapter.GetTranslatableProperties(itemObj).ToList())
            {
                string? ProvideDefaultValue() => adapter.GetValue(itemObj, property);
                string? value = translation.TranslateItem(category, itemName, property, ProvideDefaultValue);

                if (string.IsNullOrEmpty(value)
                    && property == ToolTipTextProperty
                    && !string.IsNullOrEmpty(ProvideDefaultValue()))
                {
                    // A tooltip without its own entry falls back to the item's "Text" entry.
                    value = translation.TranslateItem(category, itemName, TextProperty, ProvideDefaultValue);
                }

                if (!string.IsNullOrEmpty(value))
                {
                    adapter.Apply(itemObj, property, value);
                }
            }
        }
    }

    public static void TranslateProperty(string category, object obj, string propName, ITranslation translation)
    {
        PropertyInfo? property = obj?.GetType().GetProperty(propName, _propertyFlags);

        if (property is null)
        {
            return;
        }

        string? value = translation.TranslateItem(category, propName, TextProperty, ProvideDefaultValue);

        if (!string.IsNullOrEmpty(value) && property.CanWrite)
        {
            property.SetValue(obj, value, null);
        }

        static string ProvideDefaultValue() => "";
    }

    public static void TranslateItemsFromFields(string category, object obj, ITranslation translation)
    {
        if (obj is null)
        {
            return;
        }

        TranslateItemsFromList(category, translation, GetObjFields(obj, ReflectionTranslatableItemAdapter.ThisName));
    }

    /// <summary>
    ///  Items whose name starts with <see cref="NoTranslatePrefix"/> are never translated (a naming convention).
    /// </summary>
    private static bool IsTranslatableItem(string name, object? item)
        => item is not null && !name.StartsWith(NoTranslatePrefix, StringComparison.Ordinal);

    /// <summary>true if the specified <see cref="Assembly"/> may be translatable.</summary>
    private static bool IsTranslatable(this Assembly assembly)
    {
        bool isInvalid = UnTranslatableDLLs.Any(
            asm => assembly.FullName!.StartsWith(asm, StringComparison.OrdinalIgnoreCase));

        return !isInvalid;
    }

    public static Dictionary<string, List<Type>> GetTranslatableTypes()
    {
        Dictionary<string, List<Type>> dictionary = [];
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies().Where(p => !p.IsDynamic))
        {
            if (_processedAssemblies.Contains(assembly.FullName!))
            {
                continue;
            }

            _processedAssemblies.Add(assembly.FullName!);

            if (!assembly.IsTranslatable())
            {
                continue;
            }

            bool isPlugin = assembly.Location.ToPosixPath().Contains("/Plugins/", StringComparison.OrdinalIgnoreCase);
            string key = isPlugin ? ".Plugins" : "";

            if (!dictionary.TryGetValue(key, out List<Type>? list))
            {
                list = [];
                dictionary.Add(key, list);
            }

            foreach (Type type in GetLoadableTypes(assembly))
            {
                if (type.IsClass && typeof(ITranslate).IsAssignableFrom(type) && !type.IsAbstract)
                {
                    list.Add(type);
                }
            }
        }

        return dictionary;
    }

    public static object? CreateInstanceOfClass(Type type)
    {
        const BindingFlags constructorFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        object? obj = null;

        ConstructorInfo[] constructors = type.GetConstructors(constructorFlags);

        // try to find parameterless constructor first
        foreach (ConstructorInfo constructor in constructors)
        {
            if (constructor.GetParameters().Length == 0)
            {
                obj = Activator.CreateInstance(type, true);
            }
        }

        if (obj is null && constructors.Length != 0)
        {
            ConstructorInfo parameterConstructor = constructors[0];
            ParameterInfo[] parameters = parameterConstructor.GetParameters();
            obj = parameterConstructor.Invoke(new object[parameters.Length]);
        }

        return obj;
    }

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException e)
        {
            Console.WriteLine($"ERROR getting types of {assembly.Location}:");
            Console.WriteLine(e);
            Console.WriteLine("Processing the following types anyway:");
            foreach (Type? type in e.Types.Where(t => t != null)!)
            {
                Console.WriteLine(type?.FullName);
            }

            return e.Types.Where(t => t != null)!;
        }
    }

    private static readonly char PosixDirectorySeparatorChar = '/';
    private static readonly char NativeDirectorySeparatorChar = Path.DirectorySeparatorChar;

    /// <summary>
    ///  Replaces native path separator with POSIX path separator (/).
    /// </summary>
    [return: NotNullIfNotNull(nameof(path))]
    private static string? ToPosixPath(this string? path)
    {
        return path?.Replace(NativeDirectorySeparatorChar, PosixDirectorySeparatorChar);
    }
}
