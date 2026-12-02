namespace GitUI.UserControls.RevisionGrid;

/// <summary>
///  The hotkey commands of the revision grid: WinForms <c>RevisionGridControl.Command</c> at the reference commit, with
///  the same names and values.
/// </summary>
public enum RevisionGridCommand
{
    /// <summary>WinForms <c>ToggleRevisionGraph</c>.</summary>
    ToggleRevisionGraph = 0,

    /// <summary>WinForms <c>RevisionFilter</c>.</summary>
    RevisionFilter = 1,

    /// <summary>WinForms <c>ToggleAuthorDateCommitDate</c>.</summary>
    ToggleAuthorDateCommitDate = 2,

    /// <summary>WinForms <c>ToggleOrderRevisionsByDate</c>.</summary>
    ToggleOrderRevisionsByDate = 3,

    /// <summary>WinForms <c>ToggleShowRelativeDate</c>.</summary>
    ToggleShowRelativeDate = 4,

    /// <summary>WinForms <c>ToggleDrawNonRelativesGray</c>.</summary>
    ToggleDrawNonRelativesGray = 5,

    /// <summary>WinForms <c>ToggleShowGitNotes</c>.</summary>
    ToggleShowGitNotes = 6,

    /// <summary>WinForms <c>ToggleShowGitNotesColumn</c>.</summary>
    ToggleShowGitNotesColumn = 47,

    /// <summary>WinForms <c>ToggleHideMergeCommits</c>.</summary>
    ToggleHideMergeCommits = 8,

    /// <summary>WinForms <c>ShowAllBranches</c>.</summary>
    ShowAllBranches = 9,

    /// <summary>WinForms <c>ShowCurrentBranchOnly</c>.</summary>
    ShowCurrentBranchOnly = 10,

    /// <summary>WinForms <c>ShowFilteredBranches</c>.</summary>
    ShowFilteredBranches = 11,

    /// <summary>WinForms <c>ShowRemoteBranches</c>.</summary>
    ShowRemoteBranches = 12,

    /// <summary>WinForms <c>ShowFirstParent</c>.</summary>
    ShowFirstParent = 13,

    /// <summary>WinForms <c>GoToParent</c>.</summary>
    GoToParent = 14,

    /// <summary>WinForms <c>GoToFirstParent</c>.</summary>
    GoToFirstParent = 45,

    /// <summary>WinForms <c>GoToLastParent</c>.</summary>
    GoToLastParent = 46,

    /// <summary>WinForms <c>GoToChild</c>.</summary>
    GoToChild = 15,

    /// <summary>WinForms <c>ToggleHighlightSelectedBranch</c>.</summary>
    ToggleHighlightSelectedBranch = 16,

    /// <summary>WinForms <c>NextQuickSearch</c>.</summary>
    NextQuickSearch = 17,

    /// <summary>WinForms <c>PrevQuickSearch</c>.</summary>
    PrevQuickSearch = 18,

    /// <summary>WinForms <c>SelectCurrentRevision</c>.</summary>
    SelectCurrentRevision = 19,

    /// <summary>WinForms <c>GoToCommit</c>.</summary>
    GoToCommit = 20,

    /// <summary>WinForms <c>NavigateBackward</c>.</summary>
    NavigateBackward = 21,

    /// <summary>WinForms <c>NavigateForward</c>.</summary>
    NavigateForward = 22,

    /// <summary>WinForms <c>SelectAsBaseToCompare</c>.</summary>
    SelectAsBaseToCompare = 23,

    /// <summary>WinForms <c>CompareToBase</c>.</summary>
    CompareToBase = 24,

    /// <summary>WinForms <c>CreateFixupCommit</c>.</summary>
    CreateFixupCommit = 25,

    /// <summary>WinForms <c>ToggleShowTags</c>.</summary>
    ToggleShowTags = 26,

    /// <summary>WinForms <c>CompareToWorkingDirectory</c>.</summary>
    CompareToWorkingDirectory = 27,

    /// <summary>WinForms <c>CompareToCurrentBranch</c>.</summary>
    CompareToCurrentBranch = 28,

    /// <summary>WinForms <c>CompareToBranch</c>.</summary>
    CompareToBranch = 29,

    /// <summary>WinForms <c>CompareSelectedCommits</c>.</summary>
    CompareSelectedCommits = 30,

    /// <summary>WinForms <c>GoToMergeBase</c>.</summary>
    GoToMergeBase = 31,

    /// <summary>WinForms <c>OpenCommitsWithDifftool</c>.</summary>
    OpenCommitsWithDifftool = 32,

    /// <summary>WinForms <c>ToggleBetweenArtificialAndHeadCommits</c>.</summary>
    ToggleBetweenArtificialAndHeadCommits = 33,

    /// <summary>WinForms <c>ShowReflogReferences</c>.</summary>
    ShowReflogReferences = 34,

    /// <summary>WinForms <c>ShowStashes</c>.</summary>
    ShowStashes = 35,

    /// <summary>WinForms <c>ResetRevisionFilter</c>.</summary>
    ResetRevisionFilter = 36,

    /// <summary>WinForms <c>ResetRevisionPathFilter</c>.</summary>
    ResetRevisionPathFilter = 37,

    /// <summary>WinForms <c>SelectNextForkPointAsDiffBase</c>.</summary>
    SelectNextForkPointAsDiffBase = 38,

    /// <summary>WinForms <c>NavigateBackward_AlternativeHotkey</c>.</summary>
    NavigateBackward_AlternativeHotkey = 39,

    /// <summary>WinForms <c>NavigateForward_AlternativeHotkey</c>.</summary>
    NavigateForward_AlternativeHotkey = 40,

    /// <summary>WinForms <c>DeleteRef</c>.</summary>
    DeleteRef = 41,

    /// <summary>WinForms <c>RenameRef</c>.</summary>
    RenameRef = 42,

    /// <summary>WinForms <c>CreateSquashCommit</c>.</summary>
    CreateSquashCommit = 43,

    /// <summary>WinForms <c>CreateAmendCommit</c>.</summary>
    CreateAmendCommit = 44,
}
