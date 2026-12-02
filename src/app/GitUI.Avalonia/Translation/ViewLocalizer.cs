using GitCommands;
using GitExtensions.Extensibility.Translations;
using GitExtensions.Extensibility.Translations.Xliff;
using GitUI.Avalonia.Platform;

namespace GitUI.Avalonia.Translation;

/// <summary>
///  Translates a view and its view model into the configured language: every file of the language (the main file and
///  its <c>.Plugins</c> file), with the access-key rule of the platform (none on macOS). The one place a view gets
///  translated; ports call <see cref="Translate"/> after <c>InitializeComponent()</c>.
/// </summary>
public sealed class ViewLocalizer
{
    private readonly Func<string?> _currentTranslation;
    private readonly AvaloniaTranslatableItemAdapter _adapter;

    /// <summary>Initializes a new instance of the <see cref="ViewLocalizer"/> class.</summary>
    /// <param name="environment">The platform, for the access-key rule.</param>
    /// <param name="currentTranslation">Returns the language to use; <see langword="null"/> or empty for English.</param>
    public ViewLocalizer(DesktopEnvironment environment, Func<string?> currentTranslation)
    {
        ArgumentNullException.ThrowIfNull(environment);
        _currentTranslation = currentTranslation;
        _adapter = AvaloniaTranslatableItemAdapter.For(environment.ShowsAccessKeys);
    }

    /// <summary>Returns the localizer of the app: the configured language (<see cref="AppSettings.CurrentTranslation"/>).</summary>
    public static ViewLocalizer ForApp(DesktopEnvironment environment) => new(environment, () => AppSettings.CurrentTranslation);

    /// <summary>Translates <paramref name="view"/> and the fields of <paramref name="viewModel"/> under the view's category.</summary>
    public void Translate(object view, object? viewModel)
    {
        ArgumentNullException.ThrowIfNull(view);
        foreach (TranslationFile file in Translator.GetTranslation(_currentTranslation()).Values)
        {
            ViewTranslator.Translate(view, viewModel, file, _adapter);
        }
    }

    /// <summary>
    ///  Translates <paramref name="items"/> under <paramref name="category"/>: texts of another category than their view
    ///  (the main window's Navigate and View items are the revision grid's), as WinForms <c>MenuCommandsBase</c> did.
    /// </summary>
    public void TranslateItems(string category, IEnumerable<(string Name, object Item)> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        List<(string Name, object Item)> list = [.. items];
        foreach (TranslationFile file in Translator.GetTranslation(_currentTranslation()).Values)
        {
            TranslationUtils.TranslateItemsFromList(category, file, list);
        }
    }

    /// <summary>Returns the keys (<c>item.property</c>) that <paramref name="view"/> and <paramref name="viewModel"/> translate.</summary>
    public IReadOnlySet<string> CollectKeys(object view, object? viewModel) => ViewTranslator.CollectKeys(view, viewModel, _adapter);
}
