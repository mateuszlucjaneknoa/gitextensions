using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using GitExtensions.Extensibility.Translations;
using GitExtensions.Extensibility.Translations.Xliff;
using GitUI.Avalonia.Translation;

namespace GitUI.AvaloniaTests.Translation;

/// <summary>
///  GE-005 AC3: Avalonia controls pick up translated strings from the existing .xlf files.
/// </summary>
[TestFixture]
public sealed class ViewTranslationTests
{
    private const string RepositoryMarker = "global.json";

    private static TranslationFile LoadTranslation(string fileName)
    {
        DirectoryInfo? directory = new(TestContext.CurrentContext.TestDirectory);
        while (directory is not null && !File.Exists(Path.Join(directory.FullName, RepositoryMarker)))
        {
            directory = directory.Parent;
        }

        directory.Should().NotBeNull("the tests run inside the repository");
        return TranslationSerializer.Deserialize(Path.Join(directory!.FullName, "src", "app", "GitUI", "Translation", fileName))!;
    }

    [AvaloniaTest]
    public void View_and_view_model_should_be_translated_from_German_xlf()
    {
        FormBrowseTranslationView view = new();
        FormBrowseTranslationViewModel viewModel = new();
        Window window = new() { Content = view };
        window.Show();

        ViewTranslator.Translate(view, viewModel, LoadTranslation("German.xlf"), AvaloniaTranslatableItemAdapter.Instance);

        view.FindControl<MenuItem>("helpToolStripMenuItem")!.Header.Should().Be("_Hilfe");
        view.FindControl<MenuItem>("aboutToolStripMenuItem")!.Header.Should().Be("_Info");
        ToolTip.GetTip(view.FindControl<Button>("RefreshButton")!).Should().Be("Aktualisieren");
        view.FindControl<TabItem>("CommitInfoTabPage")!.Header.Should().Be("Committen");
        viewModel.CloseAll.Should().Be("Alle Fenster schließen");
        window.Close();
    }

    [AvaloniaTest]
    public void Named_context_menu_items_should_be_translated_before_the_menu_opens()
    {
        FormBrowseTranslationView view = new();

        ViewTranslator.Translate(view, viewModel: null, LoadTranslation("German.xlf"), AvaloniaTranslatableItemAdapter.Instance);

        // WinForms translated context menus through the form's fields; here they come from the name scope.
        view.FindControl<MenuItem>("exitToolStripMenuItem")!.Header.Should().Be("B_eenden");
    }

    [AvaloniaTest]
    public void A_view_without_its_own_text_should_keep_its_content()
    {
        FormBrowseTranslationView view = new();
        object? content = view.Content;

        // FormBrowse's "$this.Text" is the window title; a hosted view has no text to replace.
        ViewTranslator.Translate(view, viewModel: null, LoadTranslation("German.xlf"), AvaloniaTranslatableItemAdapter.Instance);

        view.Content.Should().BeSameAs(content);
    }

    [AvaloniaTest]
    public void Window_title_should_be_translated_without_access_keys()
    {
        TranslatedWindow window = new() { Title = "Git Extensions" };
        TranslationFile translation = new("en", "de");
        translation.FindOrAddTranslationCategory(nameof(TranslatedWindow)).Body
            .AddTranslationItem(new TranslationItem("$this", "Text", "Git Extensions", "&Git Erweiterungen"));

        ViewTranslator.Translate(window, viewModel: null, translation, AvaloniaTranslatableItemAdapter.Instance);

        window.Title.Should().Be("Git Erweiterungen");
    }

    [AvaloniaTest]
    public void CollectKeys_should_emit_the_WinForms_keys_of_the_view()
    {
        IReadOnlySet<string> keys = ViewTranslator.CollectKeys(new FormBrowseTranslationView(), new FormBrowseTranslationViewModel(), AvaloniaTranslatableItemAdapter.Instance);

        keys.Should().Contain(
        [
            "helpToolStripMenuItem.Text",
            "aboutToolStripMenuItem.Text",
            "RefreshButton.ToolTipText",
            "CommitInfoTabPage.Text",
            "exitToolStripMenuItem.Text",
            "_closeAll.Text",
        ]);
    }

    [AvaloniaTest]
    public void Collected_keys_should_exist_in_English_xlf()
    {
        TranslationFile english = LoadTranslation("English.xlf");
        IEnumerable<string> englishIds = english.FindOrAddTranslationCategory(FormBrowseTranslationView.Category).Body.TranslationItems.Select(item => item.Id);

        IReadOnlySet<string> keys = ViewTranslator.CollectKeys(new FormBrowseTranslationView(), new FormBrowseTranslationViewModel(), AvaloniaTranslatableItemAdapter.Instance);

        englishIds.Should().Contain(keys);
    }

    private sealed class TranslatedWindow : Window
    {
    }
}
