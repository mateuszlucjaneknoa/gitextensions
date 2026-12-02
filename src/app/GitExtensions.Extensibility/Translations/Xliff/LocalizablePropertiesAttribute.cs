namespace GitExtensions.Extensibility.Translations.Xliff;

/// <summary>
///  When placed on a control, overrides the list of properties of <see cref="ReflectionTranslatableItemAdapter"/> included in localization.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public class LocalizablePropertiesAttribute(params string[] translatableProperties) : Attribute
{
    public string[] TranslatableProperties { get; } = translatableProperties;
}
