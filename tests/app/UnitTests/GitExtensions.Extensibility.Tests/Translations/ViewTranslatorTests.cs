using GitExtensions.Extensibility.Translations;
using GitExtensions.Extensibility.Translations.Xliff;

namespace GitExtensions.ExtensibilityTests.Translations;

[TestFixture]
public sealed class ViewTranslatorTests
{
    [Test]
    public void TranslationCategoryAttribute_Of_should_use_the_attribute()
    {
        TranslationCategoryAttribute.Of(new CategorizedView()).Should().Be(CategorizedView.Category);
    }

    [Test]
    public void TranslationCategoryAttribute_Of_should_fall_back_to_the_type_name()
    {
        TranslationCategoryAttribute.Of(new SampleView()).Should().Be(nameof(SampleView));
    }

    [Test]
    public void GetCategory_should_throw_if_view_model_category_differs()
    {
        Action action = () => ViewTranslator.GetCategory(new CategorizedView(), new OtherViewModel());

        action.Should().Throw<InvalidOperationException>().WithMessage("*OtherForm*FormSample*");
    }

    [Test]
    public void Translate_should_translate_view_and_view_model_under_the_view_category()
    {
        TranslationFile file = new("en", "de");
        TranslationBody body = file.FindOrAddTranslationCategory(CategorizedView.Category).Body;
        body.AddTranslationItem(new TranslationItem("_title", "Text", "Title", "Titel"));
        body.AddTranslationItem(new TranslationItem("_closeAll", "Text", "Close all windows", "Alle Fenster schließen"));
        CategorizedView view = new();
        CategorizedViewModel viewModel = new();

        ViewTranslator.Translate(view, viewModel, file, ReflectionTranslatableItemAdapter.Instance);

        view.Title.Text.Should().Be("Titel");
        viewModel.CloseAll.Text.Should().Be("Alle Fenster schließen");
    }

    [Test]
    public void CollectKeys_should_return_the_keys_of_view_and_view_model()
    {
        IReadOnlySet<string> keys = ViewTranslator.CollectKeys(new CategorizedView(), new CategorizedViewModel(), ReflectionTranslatableItemAdapter.Instance);

        keys.Should().BeEquivalentTo("_title.Text", "_closeAll.Text");
    }
}
