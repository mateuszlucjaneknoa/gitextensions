using Avalonia.Controls;
using GitExtensions.Extensibility.Translations;
using GitUI.Avalonia.Platform;
using GitUI.CommandsDialogs;

namespace GitUI.Avalonia.CommandsDialogs;

/// <summary>The main window (WinForms <c>FormBrowse</c>), bound to <see cref="FormBrowseViewModel"/>.</summary>
[TranslationCategory(FormBrowseViewModel.Category)]
public partial class FormBrowse : Window
{
    /// <summary>Initializes a new instance of the <see cref="FormBrowse"/> class.</summary>
    public FormBrowse()
        : this(DesktopEnvironment.Current)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FormBrowse"/> class for <paramref name="environment"/>.</summary>
    public FormBrowse(DesktopEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        InitializeComponent();

        // macOS: the menu is in the global menu bar; About is in the app menu (D21, D47).
        mainMenuStrip.IsVisible = !environment.IsMacOS;
    }
}
