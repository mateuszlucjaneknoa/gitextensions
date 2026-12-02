using GitExtensions.Extensibility.Translations.Xliff;

namespace GitExtensions.Extensibility.Translations;

/// <summary>
///  Translates a view and its view model together, under the view's category, the same way a WinForms form
///  translated its hosted controls under the form's category.
/// </summary>
/// <remarks>
///  The view's named items come from the front end's <see cref="ITranslatableItemAdapter"/>. The view model's
///  items are its fields (for example <c>TranslationString</c> fields), read through
///  <see cref="ReflectionTranslatableItemAdapter"/>. The view model must carry the same category as the view
///  (<see cref="TranslationCategoryAttribute"/>); otherwise its keys would silently go to another category.
/// </remarks>
public static class ViewTranslator
{
    /// <summary>
    ///  Returns the category shared by <paramref name="view"/> and <paramref name="viewModel"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">The view model's category differs from the view's.</exception>
    public static string GetCategory(object view, object? viewModel)
    {
        string category = TranslationCategoryAttribute.Of(view);
        if (viewModel is not null)
        {
            string viewModelCategory = TranslationCategoryAttribute.Of(viewModel);
            if (viewModelCategory != category)
            {
                throw new InvalidOperationException(
                    $"The view model {viewModel.GetType().Name} has the translation category '{viewModelCategory}', but its view {view.GetType().Name} has '{category}'.");
            }
        }

        return category;
    }

    /// <summary>
    ///  Applies <paramref name="translation"/> to the view and its view model.
    /// </summary>
    public static void Translate(object view, object? viewModel, ITranslation translation, ITranslatableItemAdapter adapter)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(translation);
        ArgumentNullException.ThrowIfNull(adapter);

        string category = GetCategory(view, viewModel);
        TranslationUtil.TranslateItemsFromList(category, translation, adapter.GetNamedItems(view), adapter);
        if (viewModel is not null)
        {
            TranslationUtil.TranslateItemsFromList(category, translation, TranslationUtil.GetObjFields(viewModel, objName: null));
        }
    }

    /// <summary>
    ///  Adds the neutral values of the view and its view model to <paramref name="translation"/>.
    /// </summary>
    public static void AddTranslationItems(object view, object? viewModel, ITranslation translation, ITranslatableItemAdapter adapter)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(translation);
        ArgumentNullException.ThrowIfNull(adapter);

        string category = GetCategory(view, viewModel);
        TranslationUtil.AddTranslationItemsFromList(category, translation, adapter.GetNamedItems(view), adapter);
        if (viewModel is not null)
        {
            TranslationUtil.AddTranslationItemsFromList(category, translation, TranslationUtil.GetObjFields(viewModel, objName: null));
        }
    }

    /// <summary>
    ///  Returns the translation keys (<c>item.property</c>) the view and its view model emit. Like WinForms,
    ///  only properties that have a value count.
    /// </summary>
    public static IReadOnlySet<string> CollectKeys(object view, object? viewModel, ITranslatableItemAdapter adapter)
    {
        KeyCollector collector = new();
        AddTranslationItems(view, viewModel, collector, adapter);
        return collector.Keys;
    }

    private sealed class KeyCollector : ITranslation
    {
        public HashSet<string> Keys { get; } = new(StringComparer.Ordinal);

        public void AddTranslationItem(string category, string item, string property, string neutralValue)
            => Keys.Add($"{item}.{property}");

        public string? TranslateItem(string category, string item, string property, Func<string?> provideDefaultValue)
            => provideDefaultValue();
    }
}
