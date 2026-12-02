using GitExtensions.Extensibility.Translations;
using GitUI.UserControls.RevisionGrid;

namespace GitUITests.UserControls.RevisionGrid;

[TestFixture]
public sealed class RevisionGridMenuCommandsTests
{
    [Test]
    public void Items_should_be_translated_under_the_revision_grid_category()
    {
        TranslationCategoryAttribute.Of(new RevisionGridMenuCommands()).Should().Be("RevisionGrid");
    }

    [Test]
    public void Translatable_items_should_be_every_named_entry_without_separators()
    {
        RevisionGridMenuCommands menus = new();

        List<(string Name, object Item)> items = [.. menus.TranslatableItems()];

        items.Should().HaveCount(menus.Navigate.Concat(menus.View).Count(item => item.Kind != MenuCommandKind.Separator));
        items.Select(item => item.Name).Should().OnlyHaveUniqueItems().And.NotContain(string.Empty);
    }

    [TestCase("Grid labels", "Grid_labelsToolStripMenuItem")]
    [TestCase("Settings persistence", "Settings_persistenceToolStripMenuItem")]
    public void Group_headers_should_be_named_as_WinForms_names_them(string text, string name)
    {
        MenuCommandItem header = MenuCommandItem.Header(text);

        header.Kind.Should().Be(MenuCommandKind.Header);
        header.Name.Should().Be(name);
    }
}
