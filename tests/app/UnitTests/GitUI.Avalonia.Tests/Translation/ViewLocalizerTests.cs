using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using GitCommands.Settings;
using GitExtensions.Extensibility.Translations;
using GitUI.Avalonia.CommandsDialogs;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Translation;

namespace GitUI.AvaloniaTests.Translation;

[TestFixture]
public sealed class ViewLocalizerTests
{
    [TearDown]
    public void TearDown() => Translator.GetTranslation(null);

    [AvaloniaTest]
    public void Translate_should_apply_the_main_file_of_the_language()
    {
        FormBrowse window = new();

        new ViewLocalizer(new DesktopEnvironment(DesktopPlatform.Linux), () => "Spanish").Translate(window, viewModel: null);

        window.Title.Should().Be("Git Extensiones");
    }

    [AvaloniaTest]
    public void Translate_should_apply_the_Plugins_file_of_the_language()
    {
        // A plugin view's category lives in Spanish.Plugins.xlf, not in Spanish.xlf.
        PluginWindow window = new();

        new ViewLocalizer(new DesktopEnvironment(DesktopPlatform.Linux), () => "Spanish").Translate(window, viewModel: null);

        window.Title.Should().Be("Estadísticas");
    }

    [AvaloniaTest]
    public void Translate_on_macOS_should_show_no_access_keys()
    {
        Window window = new();
        MenuItem item = new() { Name = "helpToolStripMenuItem", Header = "_Help" };
        window.Content = new Menu { Items = { item } };
        CategorizedWindow view = new() { Content = window.Content };
        window.Content = null;

        new ViewLocalizer(new DesktopEnvironment(DesktopPlatform.MacOS), () => "German").Translate(view, viewModel: null);

        item.Header.Should().Be("Hilfe");
    }

    [AvaloniaTest]
    public void CollectKeys_should_use_the_category_and_ids_of_WinForms()
    {
        new ViewLocalizer(new DesktopEnvironment(DesktopPlatform.Linux), () => null).CollectKeys(new FormBrowse(), viewModel: null)
            .Should().Contain("$this.Text");
    }

    [TranslationCategory("FormGitStatistics")]
    private sealed class PluginWindow : Window
    {
        public PluginWindow()
        {
            Title = "Statistics";
        }
    }

    [TranslationCategory("FormBrowse")]
    private sealed class CategorizedWindow : Window
    {
    }
}
