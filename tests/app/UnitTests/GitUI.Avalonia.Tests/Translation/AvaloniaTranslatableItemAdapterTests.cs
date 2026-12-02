using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.NUnit;
using GitUI.Avalonia.Translation;

namespace GitUI.AvaloniaTests.Translation;

[TestFixture]
public sealed class AvaloniaTranslatableItemAdapterTests
{
    private readonly AvaloniaTranslatableItemAdapter _adapter = AvaloniaTranslatableItemAdapter.Instance;

    [AvaloniaTest]
    public void GetNamedItems_should_start_with_this_and_include_context_menu_items()
    {
        FormBrowseTranslationView view = new();

        List<(string Name, object Item)> items = [.. _adapter.GetNamedItems(view)];

        items[0].Should().Be(("$this", (object)view));
        items.Select(item => item.Name).Should().Contain(["helpToolStripMenuItem", "RefreshButton", "exitToolStripMenuItem"])
            .And.OnlyHaveUniqueItems();
    }

    [AvaloniaTest]
    public void GetNamedItems_should_include_named_controls_created_in_code()
    {
        StackPanel panel = new();
        Button button = new() { Name = "codeButton", Content = "Code" };
        UserControl view = new() { Content = panel };
        panel.Children.Add(button);

        _adapter.GetNamedItems(view).Should().Contain(("codeButton", (object)button));
    }

    [AvaloniaTest]
    public void Button_with_text_should_translate_Text_and_ToolTip()
    {
        Button button = new() { Content = "_OK" };

        _adapter.GetTranslatableProperties(button).Should().Equal("Text", "ToolTipText");
        _adapter.GetValue(button, "Text").Should().Be("&OK");

        _adapter.Apply(button, "Text", "&Übernehmen");

        button.Content.Should().Be("_Übernehmen");
    }

    [AvaloniaTest]
    public void Image_button_should_translate_only_its_tooltip()
    {
        Button button = new() { Content = new TextBlock() };

        _adapter.GetTranslatableProperties(button).Should().Equal("ToolTipText");
    }

    [AvaloniaTest]
    public void ToolTip_should_be_applied_without_access_keys()
    {
        Button button = new();

        _adapter.Apply(button, "ToolTipText", "&Aktualisieren");

        ToolTip.GetTip(button).Should().Be("Aktualisieren");
    }

    [AvaloniaTest]
    public void TextBlock_should_translate_Text_without_access_keys()
    {
        TextBlock textBlock = new() { Text = "Branch" };

        _adapter.GetValue(textBlock, "Text").Should().Be("Branch");
        _adapter.Apply(textBlock, "Text", "&Zweig");

        textBlock.Text.Should().Be("Zweig");
    }

    [AvaloniaTest]
    public void Unknown_property_ids_should_be_ignored()
    {
        TextBlock textBlock = new() { Text = "Branch" };

        _adapter.GetValue(textBlock, "Item0").Should().BeNull();
        _adapter.Apply(textBlock, "Item0", "Zweig");

        textBlock.Text.Should().Be("Branch");
    }

    [AvaloniaTest]
    public void Adapter_without_access_keys_should_strip_them_from_menus_and_buttons()
    {
        MenuItem item = new();
        Button button = new() { Content = "x" };
        AvaloniaTranslatableItemAdapter adapter = AvaloniaTranslatableItemAdapter.For(showAccessKeys: false);

        adapter.Apply(item, AvaloniaTranslatableItemAdapter.TextProperty, "E&xit");
        adapter.Apply(button, AvaloniaTranslatableItemAdapter.TextProperty, "&Save my_file");

        item.Header.Should().Be("Exit");
        button.Content.Should().Be("Save my__file");
        adapter.GetValue(button, AvaloniaTranslatableItemAdapter.TextProperty).Should().Be("Save my_file");
    }

    [AvaloniaTest]
    public void Image_and_text_button_should_translate_the_text_of_its_panel()
    {
        TextBlock label = new() { Text = "Commit" };
        Button button = new() { Content = new StackPanel { Children = { new Image(), label } } };

        _adapter.GetTranslatableProperties(button).Should().Equal("Text", "ToolTipText");
        _adapter.GetValue(button, AvaloniaTranslatableItemAdapter.TextProperty).Should().Be("Commit");
        _adapter.Apply(button, AvaloniaTranslatableItemAdapter.TextProperty, "Ein&checken");
        label.Text.Should().Be("Einchecken", "a text block shows no access key");
    }

    [AvaloniaTest]
    public void Image_and_access_text_button_should_keep_its_access_key()
    {
        AccessText label = new() { Text = "_All branches" };
        Button button = new() { Content = new StackPanel { Children = { new Image(), label } } };

        _adapter.GetValue(button, AvaloniaTranslatableItemAdapter.TextProperty).Should().Be("&All branches");
        _adapter.Apply(button, AvaloniaTranslatableItemAdapter.TextProperty, "&Alle Zweige");
        label.Text.Should().Be("_Alle Zweige");
    }

    [AvaloniaTest]
    public void Image_only_button_should_translate_only_its_tooltip()
    {
        Button button = new() { Content = new StackPanel { Children = { new Image() } } };

        _adapter.GetTranslatableProperties(button).Should().Equal("ToolTipText");
    }

    [AvaloniaTest]
    public void Toolbar_should_translate_its_name()
    {
        GitUI.Avalonia.Controls.ToolStrip toolStrip = new() { Text = "Standard" };

        _adapter.GetTranslatableProperties(toolStrip).Should().Equal("Text");
        _adapter.Apply(toolStrip, AvaloniaTranslatableItemAdapter.TextProperty, "Standard&leiste");
        toolStrip.Text.Should().Be("Standardleiste");
    }
}
