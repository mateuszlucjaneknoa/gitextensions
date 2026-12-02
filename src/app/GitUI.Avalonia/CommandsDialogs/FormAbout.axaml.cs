using Avalonia.Automation;
using Avalonia.Threading;
using GitExtensions.Extensibility.Translations;
using GitUI.Avalonia.Dialogs;
using GitUI.Avalonia.Platform;
using GitUI.CommandsDialogs;

namespace GitUI.Avalonia.CommandsDialogs;

/// <summary>
///  The About box (WinForms <c>FormAbout</c>). The view only adds the one-second timer that thanks the next
///  contributor and the display scaling of the environment information; everything else is <see cref="FormAboutViewModel"/>.
/// </summary>
[TranslationCategory(FormAboutViewModel.Category)]
public partial class FormAbout : DialogWindow
{
    /// <summary>
    ///  The accessible name of the window, whose visible title is blank (D37). English: there is no translation key
    ///  for it yet (D76).
    /// </summary>
    public const string AccessibleName = "About Git Extensions";

    /// <summary>The accessible name of the Donate badge (D37); English, as <see cref="AccessibleName"/>.</summary>
    public const string DonateAccessibleName = "Donate";

    private readonly DispatcherTimer _thanksTimer = new() { Interval = FormAboutViewModel.ThanksInterval };

    /// <summary>Initializes a new instance of the <see cref="FormAbout"/> class.</summary>
    public FormAbout()
        : this(DesktopEnvironment.Current)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FormAbout"/> class for <paramref name="environment"/>.</summary>
    public FormAbout(DesktopEnvironment environment)
        : base(environment)
    {
        InitializeComponent();
        AutomationProperties.SetName(this, AccessibleName);
        AutomationProperties.SetName(pictureDonate, DonateAccessibleName);
        _thanksTimer.Tick += (_, _) => ViewModel?.ThankNextContributor();
    }

    private FormAboutViewModel? ViewModel => DataContext as FormAboutViewModel;

    /// <inheritdoc/>
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        if (ViewModel is { } viewModel)
        {
            viewModel.UpdateEnvironmentInformation(RenderScaling);
            viewModel.ThankNextContributor();
            _thanksTimer.Start();
        }

        _NO_TRANSLATE_labelProductName.Focus();
    }

    /// <inheritdoc/>
    protected override void OnClosed(EventArgs e)
    {
        _thanksTimer.Stop();
        base.OnClosed(e);
    }
}
