using GitExtensions.Extensibility.Translations;

namespace ResourceManager;

/// <summary>Provides translation capabilities. The category is <see cref="TranslationCategoryAttribute.Of(object)"/>: the attribute, otherwise the type name.</summary>
public class Translate : ITranslate
{
    void IDisposable.Dispose()
    {
        GC.SuppressFinalize(this);
    }

    public virtual void AddTranslationItems(ITranslation translation)
    {
        TranslationUtils.AddTranslationItemsFromFields(TranslationCategoryAttribute.Of(this), this, translation);
    }

    public virtual void TranslateItems(ITranslation translation)
    {
        TranslationUtils.TranslateItemsFromFields(TranslationCategoryAttribute.Of(this), this, translation);
    }
}
