using Avalonia.Controls;
using GitExtensions.Extensibility.Translations;

namespace GitUI.Avalonia.CommandsDialogs;

/// <summary>The main window (WinForms <c>FormBrowse</c>); empty until GE-012 ports its frame.</summary>
[TranslationCategory("FormBrowse")]
public partial class FormBrowse : Window
{
    /// <summary>Initializes a new instance of the <see cref="FormBrowse"/> class.</summary>
    public FormBrowse()
    {
        InitializeComponent();
    }
}
