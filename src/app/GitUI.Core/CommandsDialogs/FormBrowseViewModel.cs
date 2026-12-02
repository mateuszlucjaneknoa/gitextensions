using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GitCommands;
using GitExtensions.Extensibility.Git;
using GitExtensions.Extensibility.Translations;
using GitExtensions.Extensibility.UI;
using GitUI.CommandsDialogs.BrowseDialog;
using GitUI.Services;
using GitUI.UserControls.RevisionGrid;
using ResourceManager;

namespace GitUI.CommandsDialogs;

/// <summary>
///  The main window's frame (WinForms <c>FormBrowse</c>): which menus show (Dashboard without a repository; Navigate
///  and View with one), the layout toggles, the default pull action, the window title, and the commands. Commands
///  of dialogs that are not ported yet say so (<see cref="NotPorted"/>).
/// </summary>
[TranslationCategory(Category)]
public sealed partial class FormBrowseViewModel : ObservableObject
{
    /// <summary>The translation category: the WinForms form name.</summary>
    public const string Category = "FormBrowse";

    /// <summary>The name of <c>MainSplitContainer</c>, whose first side is the left panel.</summary>
    public const string MainSplitterName = "MainSplitContainer";

    private readonly TranslationString _commitButtonText = new("Commit");
    private readonly TranslationString _pullFetch = new("Fetch");
    private readonly TranslationString _pullFetchAll = new("Fetch all");
    private readonly TranslationString _pullFetchPruneAll = new("Fetch and prune all");
    private readonly TranslationString _pullMerge = new("Pull - merge");
    private readonly TranslationString _pullRebase = new("Pull - rebase");
    private readonly TranslationString _pullOpenDialog = new("Open pull dialog");

    private readonly IDialogService _dialogs;
    private readonly Func<FormAboutViewModel> _createAbout;
    private readonly IMessageBoxService _messageBoxes;
    private readonly IBrowseSettings _settings;

    /// <summary>Initializes a new instance of the <see cref="FormBrowseViewModel"/> class.</summary>
    /// <param name="dialogs">Opens the dialogs.</param>
    /// <param name="createAbout">Creates the view model of the About box.</param>
    /// <param name="messageBoxes">Shows the "not ported yet" messages.</param>
    /// <param name="settings">The layout, toolbar and pull settings.</param>
    /// <param name="repository">The repository to show; <see langword="null"/> for the Dashboard.</param>
    public FormBrowseViewModel(IDialogService dialogs, Func<FormAboutViewModel> createAbout, IMessageBoxService messageBoxes, IBrowseSettings settings, BrowseRepository? repository = null)
    {
        _dialogs = dialogs;
        _createAbout = createAbout;
        _messageBoxes = messageBoxes;
        _settings = settings;
        Repository = repository;
        CommitInfoPosition = settings.CommitInfoPosition;
        ShowSplitViewLayout = settings.ShowSplitViewLayout;
        DefaultPullAction = settings.DefaultPullAction;
        IsLeftPanelVisible = !(settings.GetSplitter(MainSplitterName).Panel1Collapsed ?? false);
    }

    /// <summary>Raised when the user asks to quit (Start → Exit).</summary>
    public event EventHandler? ExitRequested;

    /// <summary>Gets the settings of the frame.</summary>
    public IBrowseSettings Settings => _settings;

    /// <summary>Gets the Navigate and View menu entries, translated under the revision grid's category.</summary>
    public RevisionGridMenuCommands RevisionGridMenus { get; } = new();

    /// <summary>Gets the open repository; <see langword="null"/> shows the Dashboard.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRepository), nameof(IsDashboard), nameof(Title))]
    public partial BrowseRepository? Repository { get; private set; }

    /// <summary>Gets a value indicating whether a repository is open (Navigate and View show).</summary>
    public bool HasRepository => Repository is not null;

    /// <summary>Gets a value indicating whether the Dashboard shows (the Dashboard menu shows).</summary>
    public bool IsDashboard => Repository is null;

    /// <summary>Gets the window title for the repository; <see langword="null"/> keeps the translated default title.</summary>
    public string? Title => Repository?.WindowTitle;

    /// <summary>Gets a value indicating whether a repository-host plugin is loaded (none can be yet: plugins are not ported).</summary>
    public bool HasRepositoryHost => false;

    /// <summary>Gets the text of the Commit button.</summary>
    public string CommitButtonText => _commitButtonText.Text;

    /// <summary>Gets or sets a value indicating whether the left panel shows (WinForms <c>MainSplitContainer.Panel1Collapsed</c>).</summary>
    [ObservableProperty]
    public partial bool IsLeftPanelVisible { get; set; }

    /// <summary>Gets where the commit information shows.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCommitInfoBelow), nameof(IsCommitInfoLeft), nameof(IsCommitInfoRight))]
    public partial CommitInfoPosition CommitInfoPosition { get; private set; }

    /// <summary>Gets a value indicating whether the commit information shows below the graph.</summary>
    public bool IsCommitInfoBelow => CommitInfoPosition == CommitInfoPosition.BelowList;

    /// <summary>Gets a value indicating whether the commit information shows left of the graph.</summary>
    public bool IsCommitInfoLeft => CommitInfoPosition == CommitInfoPosition.LeftwardFromList;

    /// <summary>Gets a value indicating whether the commit information shows right of the graph.</summary>
    public bool IsCommitInfoRight => CommitInfoPosition == CommitInfoPosition.RightwardFromList;

    /// <summary>Gets or sets a value indicating whether the tabs show below the graph (WinForms <c>ShowSplitViewLayout</c>); stored at once.</summary>
    [ObservableProperty]
    public partial bool ShowSplitViewLayout { get; set; }

    /// <summary>Gets the action of the Pull button.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PullToolTip))]
    public partial GitPullAction DefaultPullAction { get; private set; }

    /// <summary>Gets the tooltip of the Pull button for <see cref="DefaultPullAction"/> (WinForms <c>RefreshDefaultPullAction</c>).</summary>
    public string PullToolTip => DefaultPullAction switch
    {
        GitPullAction.Fetch => _pullFetch.Text,
        GitPullAction.FetchAll => _pullFetchAll.Text,
        GitPullAction.FetchPruneAll => _pullFetchPruneAll.Text,
        GitPullAction.Merge => _pullMerge.Text,
        GitPullAction.Rebase => _pullRebase.Text,
        _ => _pullOpenDialog.Text,
    };

    /// <summary>Help → About.</summary>
    [RelayCommand]
    private Task ShowAboutAsync() => _dialogs.ShowDialogAsync(_createAbout(), owner: this);

    /// <summary>Start → Exit.</summary>
    [RelayCommand]
    private void Exit() => ExitRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Repository → Close (go to Dashboard).</summary>
    [RelayCommand]
    private void CloseRepository() => Repository = null;

    /// <summary>Toolbar → Toggle left panel.</summary>
    [RelayCommand]
    private void ToggleLeftPanel() => IsLeftPanelVisible = !IsLeftPanelVisible;

    /// <summary>Toolbar → Toggle split view layout.</summary>
    [RelayCommand]
    private void ToggleSplitViewLayout() => ShowSplitViewLayout = !ShowSplitViewLayout;

    /// <summary>Toolbar → Commit info position (the button itself): the next position (WinForms <c>CommitInfoPositionClick</c>).</summary>
    [RelayCommand]
    private void CycleCommitInfoPosition()
        => SetCommitInfoPosition((CommitInfoPosition)(((int)CommitInfoPosition + 1) % Enum.GetValues<CommitInfoPosition>().Length));

    /// <summary>Toolbar → Commit info position → one of the three positions.</summary>
    [RelayCommand]
    private void SetCommitInfoPosition(CommitInfoPosition position)
    {
        CommitInfoPosition = position;
        _settings.CommitInfoPosition = position;
    }

    /// <summary>Pull → Set default Pull button action → one of the actions.</summary>
    [RelayCommand]
    private void SetDefaultPullAction(GitPullAction action)
    {
        DefaultPullAction = action;
        _settings.DefaultPullAction = action;
    }

    partial void OnShowSplitViewLayoutChanged(bool value) => _settings.ShowSplitViewLayout = value;

    /// <summary>A command whose dialog or action is not ported yet: says so.</summary>
    /// <param name="command">The command's text, as shown.</param>
    [RelayCommand]
    private Task NotPortedAsync(string? command) => NotPorted.ShowAsync(_messageBoxes, this, command);
}
