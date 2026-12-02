using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GitExtensions.Extensibility.Translations;
using GitUI.Services;

namespace GitUI.CommandsDialogs;

/// <summary>The main window (WinForms <c>FormBrowse</c>). GE-007: only Help → About; GE-012 ports the frame.</summary>
[TranslationCategory(Category)]
public sealed partial class FormBrowseViewModel : ObservableObject
{
    /// <summary>The translation category: the WinForms form name.</summary>
    public const string Category = "FormBrowse";

    private readonly IDialogService _dialogs;
    private readonly Func<FormAboutViewModel> _createAbout;

    /// <summary>Initializes a new instance of the <see cref="FormBrowseViewModel"/> class.</summary>
    /// <param name="dialogs">Opens the dialogs.</param>
    /// <param name="createAbout">Creates the view model of the About box.</param>
    public FormBrowseViewModel(IDialogService dialogs, Func<FormAboutViewModel> createAbout)
    {
        _dialogs = dialogs;
        _createAbout = createAbout;
    }

    /// <summary>Help → About: opens the About box.</summary>
    [RelayCommand]
    private Task ShowAboutAsync() => _dialogs.ShowDialogAsync(_createAbout(), owner: this);
}
