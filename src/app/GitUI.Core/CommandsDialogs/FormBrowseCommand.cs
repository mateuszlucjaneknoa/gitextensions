namespace GitUI.CommandsDialogs;

/// <summary>
///  The hotkey commands of the main window: WinForms <c>FormBrowse.Command</c> at the reference commit, with the same
///  names and values (the names are the WinForms hotkey ids). UI-neutral, so view models and views share them.
/// </summary>
public enum FormBrowseCommand
{
    /// <summary>WinForms <c>FocusLeftPanel</c>.</summary>
    FocusLeftPanel = 25,

    /// <summary>WinForms <c>FocusRevisionGrid</c>.</summary>
    FocusRevisionGrid = 3,

    /// <summary>WinForms <c>FocusCommitInfo</c>.</summary>
    FocusCommitInfo = 4,

    /// <summary>WinForms <c>FocusDiff</c>.</summary>
    FocusDiff = 5,

    /// <summary>WinForms <c>FocusFileTree</c>.</summary>
    FocusFileTree = 6,

    /// <summary>WinForms <c>FocusGpgInfo</c>.</summary>
    FocusGpgInfo = 26,

    /// <summary>WinForms <c>FocusGitConsole</c>.</summary>
    FocusGitConsole = 29,

    /// <summary>WinForms <c>FocusBuildServerStatus</c>.</summary>
    FocusBuildServerStatus = 30,

    /// <summary>WinForms <c>FocusOutputHistoryAndToggleIfPanel</c>.</summary>
    FocusOutputHistoryAndToggleIfPanel = 47,

    /// <summary>WinForms <c>FocusNextTab</c>.</summary>
    FocusNextTab = 31,

    /// <summary>WinForms <c>FocusPrevTab</c>.</summary>
    FocusPrevTab = 32,

    /// <summary>WinForms <c>FocusFilter</c>.</summary>
    FocusFilter = 18,

    /// <summary>WinForms <c>ToggleLeftPanel</c>.</summary>
    ToggleLeftPanel = 21,

    /// <summary>WinForms <c>OpenRepo</c>.</summary>
    OpenRepo = 45,

    /// <summary>WinForms <c>CloseRepository</c>.</summary>
    CloseRepository = 15,

    /// <summary>WinForms <c>ManageWorkTrees</c>.</summary>
    ManageWorkTrees = 49,

    /// <summary>WinForms <c>Commit</c>.</summary>
    Commit = 7,

    /// <summary>WinForms <c>CheckoutBranch</c>.</summary>
    CheckoutBranch = 10,

    /// <summary>WinForms <c>PullOrFetch</c>.</summary>
    PullOrFetch = 39,

    /// <summary>WinForms <c>Push</c>.</summary>
    Push = 40,

    /// <summary>WinForms <c>CreateBranch</c>.</summary>
    CreateBranch = 41,

    /// <summary>WinForms <c>MergeBranches</c>.</summary>
    MergeBranches = 42,

    /// <summary>WinForms <c>CreateTag</c>.</summary>
    CreateTag = 43,

    /// <summary>WinForms <c>Rebase</c>.</summary>
    Rebase = 44,

    /// <summary>WinForms <c>GitBash</c>.</summary>
    GitBash = 0,

    /// <summary>WinForms <c>GitGui</c>.</summary>
    GitGui = 1,

    /// <summary>WinForms <c>GitGitK</c>.</summary>
    GitGitK = 2,

    /// <summary>WinForms <c>OpenSettings</c>.</summary>
    OpenSettings = 20,

    /// <summary>WinForms <c>AddNotes</c>.</summary>
    AddNotes = 8,

    /// <summary>WinForms <c>FindFileInSelectedCommit</c>.</summary>
    FindFileInSelectedCommit = 9,

    /// <summary>WinForms <c>QuickPullOrFetch</c>.</summary>
    QuickPullOrFetch = 48,

    /// <summary>WinForms <c>QuickFetch</c>.</summary>
    QuickFetch = 11,

    /// <summary>WinForms <c>QuickPull</c>.</summary>
    QuickPull = 12,

    /// <summary>WinForms <c>QuickPush</c>.</summary>
    QuickPush = 13,

    /// <summary>WinForms <c>Stash</c>.</summary>
    Stash = 16,

    /// <summary>WinForms <c>StashStaged</c>.</summary>
    StashStaged = 46,

    /// <summary>WinForms <c>StashPop</c>.</summary>
    StashPop = 17,

    /// <summary>WinForms <c>GoToSuperproject</c>.</summary>
    GoToSuperproject = 27,

    /// <summary>WinForms <c>GoToSubmodule</c>.</summary>
    GoToSubmodule = 28,

    /// <summary>WinForms <c>OpenWithDifftool</c>.</summary>
    OpenWithDifftool = 19,

    /// <summary>WinForms <c>EditFile</c>.</summary>
    EditFile = 22,

    /// <summary>WinForms <c>OpenAsTempFile</c>.</summary>
    OpenAsTempFile = 23,

    /// <summary>WinForms <c>OpenAsTempFileWith</c>.</summary>
    OpenAsTempFileWith = 24,

    /// <summary>WinForms <c>OpenWithDifftoolFirstToLocal</c>.</summary>
    OpenWithDifftoolFirstToLocal = 33,

    /// <summary>WinForms <c>OpenWithDifftoolSelectedToLocal</c>.</summary>
    OpenWithDifftoolSelectedToLocal = 34,

    /// <summary>WinForms <c>OpenCommitsWithDifftool</c>.</summary>
    OpenCommitsWithDifftool = 35,

    /// <summary>WinForms <c>ToggleBetweenArtificialAndHeadCommits</c>.</summary>
    ToggleBetweenArtificialAndHeadCommits = 36,

    /// <summary>WinForms <c>GoToChild</c>.</summary>
    GoToChild = 37,

    /// <summary>WinForms <c>GoToParent</c>.</summary>
    GoToParent = 38,
}
