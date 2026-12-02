using GitExtensions.Extensibility.Translations;
using GitUI.Avalonia.Dialogs;
using GitUI.Avalonia.Platform;
using GitUI.CommandsDialogs.AboutBoxDialog;

namespace GitUI.Avalonia.CommandsDialogs.AboutBoxDialog;

/// <summary>The contributors dialog (WinForms <c>FormContributors</c>), opened from the About box.</summary>
[TranslationCategory(FormContributorsViewModel.Category)]
public partial class FormContributors : DialogWindow
{
    /// <summary>Initializes a new instance of the <see cref="FormContributors"/> class.</summary>
    public FormContributors()
        : this(DesktopEnvironment.Current)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FormContributors"/> class for <paramref name="environment"/>.</summary>
    public FormContributors(DesktopEnvironment environment)
        : base(environment)
    {
        InitializeComponent();
    }

    /// <inheritdoc/>
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        // The title is the view model's text, not a "$this" key of the view: the existing translations have none.
        Title = (DataContext as FormContributorsViewModel)?.Caption;
    }
}
