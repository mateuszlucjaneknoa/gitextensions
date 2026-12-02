using GitExtensions.Extensibility.Translations;
using GitExtensions.Extensibility.Translations.Xliff;
using NSubstitute;

namespace GitExtensions.ExtensibilityTests.Translations;

[TestFixture]
public sealed class TranslationUtilTests
{
    private const string Category = nameof(SampleView);
    private const string English = "en";

    [Test]
    public void AddTranslationItemsFromFields_should_collect_translatable_items()
    {
        TranslationFile file = new(English, null);

        TranslationUtil.AddTranslationItemsFromFields(Category, new SampleView(), file);

        GetIds(file, Category).Should().BeEquivalentTo(
            "$this.Text",
            "_button.Text",
            "_button.ToolTipText",
            "_choices.Other",
            "_choices.Item0",
            "_choices.Item1");
    }

    [Test]
    public void AddTranslationItemsFromFields_should_skip_NO_TRANSLATE_items()
    {
        TranslationFile file = new(English, null);

        TranslationUtil.AddTranslationItemsFromFields(Category, new SampleView(), file);

        GetIds(file, Category).Should().NotContain(id => id.StartsWith(TranslationUtil.NoTranslatePrefix, StringComparison.Ordinal));
    }

    [Test]
    public void AddTranslationItemsFromFields_should_skip_public_mutable_fields_and_text_without_letters()
    {
        TranslationFile file = new(English, null);

        TranslationUtil.AddTranslationItemsFromFields(Category, new SampleView(), file);

        GetIds(file, Category).Should().NotContain(id => id.StartsWith(nameof(SampleView.SampleField), StringComparison.Ordinal))
            .And.NotContain("_number.Text");
    }

    [Test]
    public void LocalizablePropertiesAttribute_should_replace_the_default_property_list()
    {
        TranslationFile file = new(English, null);

        TranslationUtil.AddTranslationItemsFromFields(Category, new SampleView(), file);

        GetIds(file, Category).Should().Contain("_choices.Other").And.NotContain("_choices.Text");
    }

    [Test]
    public void TranslateItemsFromFields_should_apply_translations()
    {
        TranslationFile file = new(English, "de");
        AddTranslation(file, Category, "$this", "Text", "Sample view", "Beispielansicht");
        AddTranslation(file, Category, "_button", "Text", "&Commit", "&Committen");
        AddTranslation(file, Category, "_button", "ToolTipText", "Commit the changes", "Änderungen committen");
        AddTranslation(file, Category, "_choices", "Item1", "Second", "Zweite");
        AddTranslation(file, Category, "_NO_TRANSLATE_label", "Text", "Branch name", "Zweigname");
        SampleView view = new();

        TranslationUtil.TranslateItemsFromFields(Category, view, file);

        view.Text.Should().Be("Beispielansicht");
        view.Button.Text.Should().Be("&Committen");
        view.Button.ToolTipText.Should().Be("Änderungen committen");
        view.Choices.Items.Should().Equal("First", "Zweite");
        view.Label.Text.Should().Be("Branch name");
    }

    [Test]
    public void TranslateItemsFromList_should_skip_this_of_another_category()
    {
        TranslationFile file = new(English, "de");
        AddTranslation(file, "HostForm", "$this", "Text", "Sample view", "Host");
        SampleView view = new();

        TranslationUtil.TranslateItemsFromList("HostForm", file, TranslationUtil.GetObjFields(view, "$this"));

        view.Text.Should().Be("Sample view");
    }

    [Test]
    public void TranslateItemsFromList_should_read_and_write_through_the_adapter()
    {
        object item = new();
        ITranslatableItemAdapter adapter = Substitute.For<ITranslatableItemAdapter>();
        adapter.GetTranslatableProperties(item).Returns(["Text", "ToolTipText"]);
        adapter.GetValue(item, "Text").Returns("Open");
        adapter.GetValue(item, "ToolTipText").Returns("Open a repository");
        TranslationFile file = new(English, "de");
        AddTranslation(file, Category, "openMenuItem", "Text", "Open", "Öffnen");

        TranslationUtil.TranslateItemsFromList(Category, file, [("openMenuItem", item)], adapter);

        adapter.Received(1).Apply(item, "Text", "Öffnen");
        adapter.Received(1).Apply(item, "ToolTipText", "Open a repository");
    }

    [Test]
    public void AddTranslationItemsFromList_should_read_through_the_adapter()
    {
        object item = new();
        ITranslatableItemAdapter adapter = Substitute.For<ITranslatableItemAdapter>();
        adapter.GetTranslatableProperties(item).Returns(["Text", "ToolTipText"]);
        adapter.GetValue(item, "Text").Returns("Open");
        adapter.GetValue(item, "ToolTipText").Returns(null as string);
        TranslationFile file = new(English, null);

        TranslationUtil.AddTranslationItemsFromList(Category, file, [("openMenuItem", item)], adapter);

        GetIds(file, Category).Should().Equal("openMenuItem.Text");
    }

    private static void AddTranslation(TranslationFile file, string category, string item, string property, string source, string value)
        => file.FindOrAddTranslationCategory(category).Body.AddTranslationItem(new TranslationItem(item, property, source, value));

    private static IEnumerable<string> GetIds(TranslationFile file, string category)
        => file.FindOrAddTranslationCategory(category).Body.TranslationItems.Select(item => item.Id);
}
