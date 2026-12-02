using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GitCommands;
using GitExtensions.Extensibility.Translations;
using GitUI.CommandsDialogs.AboutBoxDialog;
using GitUI.CommandsDialogs.BrowseDialog;
using GitUI.Services;
using ResourceManager;

namespace GitUI.CommandsDialogs;

/// <summary>
///  The About box (WinForms <c>FormAbout</c>): product name and links, a contributor thanked by name every second,
///  the environment information with its Copy button, and the contributors dialog.
/// </summary>
[TranslationCategory(Category)]
public sealed partial class FormAboutViewModel : ObservableObject
{
    /// <summary>The translation category: the WinForms form name.</summary>
    public const string Category = "FormAbout";

    /// <summary>The project page, opened by the product name.</summary>
    public const string ProjectUrl = "https://github.com/gitextensions/gitextensions";

    /// <summary>The icon author's page, opened by the icons credit.</summary>
    public const string IconsUrl = "http://p.yusukekamiyamane.com/";

    /// <summary>The interval between two thanked contributors (WinForms <c>thanksTimer.Interval</c>).</summary>
    public static readonly TimeSpan ThanksInterval = TimeSpan.FromSeconds(1);

    private const string LinePrefix = "- ";

    private readonly TranslationString _thanksToContributors = new("Thanks to over {0:#,##0} contributors: ");
    private readonly TranslationString _copyTooltip = new("Copy environment info");

    private readonly UserEnvironmentInformation _environmentInformation;
    private readonly ContributorList _contributors;
    private readonly IUrlLauncher _urlLauncher;
    private readonly IClipboardService _clipboard;
    private readonly IDialogService _dialogs;
    private readonly Func<int, int> _nextIndex;
    private double _renderScaling = 1;

    /// <summary>Initializes a new instance of the <see cref="FormAboutViewModel"/> class.</summary>
    /// <param name="environmentInformation">The environment information of the app.</param>
    /// <param name="contributors">The credited people.</param>
    /// <param name="urlLauncher">Opens the links.</param>
    /// <param name="clipboard">Receives the copied environment information.</param>
    /// <param name="dialogs">Opens the contributors dialog.</param>
    /// <param name="nextIndex">Returns a random index below its argument; <see langword="null"/> for <see cref="Random.Shared"/>.</param>
    public FormAboutViewModel(
        UserEnvironmentInformation environmentInformation,
        ContributorList contributors,
        IUrlLauncher urlLauncher,
        IClipboardService clipboard,
        IDialogService dialogs,
        Func<int, int>? nextIndex = null)
    {
        _environmentInformation = environmentInformation;
        _contributors = contributors;
        _urlLauncher = urlLauncher;
        _clipboard = clipboard;
        _dialogs = dialogs;
        _nextIndex = nextIndex ?? Random.Shared.Next;
    }

    /// <summary>Gets the product name.</summary>
    public string ProductName => AppSettings.ApplicationName;

    /// <summary>Gets the tooltip of the Copy button.</summary>
    public string CopyTooltip => _copyTooltip.Text;

    /// <summary>Gets the "Thanks to over N contributors: name" text.</summary>
    [ObservableProperty]
    public partial string ThanksTo { get; private set; } = string.Empty;

    /// <summary>Gets the environment information as shown: without the list markers.</summary>
    [ObservableProperty]
    public partial string EnvironmentText { get; private set; } = string.Empty;

    /// <summary>Thanks the next contributor, chosen at random (called every <see cref="ThanksInterval"/>).</summary>
    public void ThankNextContributor()
    {
        IReadOnlyList<string> names = _contributors.Names;
        string name = names[_nextIndex(names.Count)];
        ThanksTo = string.Format(_thanksToContributors.Text, names.Count) + name;
    }

    /// <summary>Refreshes the environment information for the display scaling of the window that shows it.</summary>
    public void UpdateEnvironmentInformation(double renderScaling)
    {
        _renderScaling = renderScaling;
        EnvironmentText = _environmentInformation.GetInformation(renderScaling).Replace(LinePrefix, string.Empty).TrimEnd();
    }

    [RelayCommand]
    private Task OpenProjectPageAsync() => _urlLauncher.OpenUrlAsync(ProjectUrl);

    [RelayCommand]
    private Task OpenIconsPageAsync() => _urlLauncher.OpenUrlAsync(IconsUrl);

    [RelayCommand]
    private Task OpenDonationPageAsync() => _urlLauncher.OpenUrlAsync(FormDonateLinks.DonationUrl);

    [RelayCommand]
    private Task ShowContributorsAsync() => _dialogs.ShowDialogAsync(new FormContributorsViewModel(_contributors), owner: this);

    [RelayCommand]
    private Task CopyEnvironmentInformationAsync() => _clipboard.SetTextAsync(_environmentInformation.GetInformation(_renderScaling));
}
