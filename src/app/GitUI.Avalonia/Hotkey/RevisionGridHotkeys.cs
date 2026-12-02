using static GitUI.Avalonia.Hotkey.HotkeyDefinition;

namespace GitUI.Avalonia.Hotkey;

/// <summary>
///  The hotkey commands of the revision grid (WinForms <c>RevisionGridControl.Command</c>, settings section
///  "RevisionGrid") with their WinForms defaults and the macOS gestures of D46. They fire while the grid has focus;
///  the Navigate and View menus show them.
/// </summary>
public static class RevisionGridHotkeys
{
    /// <summary>The WinForms settings section name.</summary>
    public const string SettingsName = "RevisionGrid";

    /// <summary>Gets every command of the revision grid.</summary>
    public static IReadOnlyList<HotkeyDefinition> All { get; } =
    [
        new("CompareSelectedCommits", null),
        new("CompareToBase", Gesture("Ctrl+R")),
        new("CompareToBranch", null),
        new("CompareToCurrentBranch", null),
        new("CompareToWorkingDirectory", Gesture("Ctrl+D")),
        new("CreateAmendCommit", null),
        new("CreateFixupCommit", Gesture("Ctrl+X")),
        new("CreateSquashCommit", Gesture("Ctrl+Shift+X")),
        new("DeleteRef", Gesture("Delete")),
        new("GoToChild", Gesture("Ctrl+N"), MacOS: Gesture("Meta+OemCloseBrackets")),
        new("GoToCommit", Gesture("Ctrl+Shift+G")),
        new("GoToFirstParent", Gesture("Ctrl+Left")),
        new("GoToLastParent", Gesture("Ctrl+Right")),
        new("GoToMergeBase", Gesture("Ctrl+Shift+K")),
        new("GoToParent", Gesture("Ctrl+P"), MacOS: Gesture("Meta+OemOpenBrackets")),
        new("NavigateBackward", Gesture("Alt+Left")),
        new("NavigateBackward_AlternativeHotkey", Gesture("BrowserBack")),
        new("NavigateForward", Gesture("Alt+Right")),
        new("NavigateForward_AlternativeHotkey", Gesture("BrowserForward")),
        new("NextQuickSearch", Gesture("Alt+Down")),
        new("OpenCommitsWithDifftool", null),
        new("PrevQuickSearch", Gesture("Alt+Up")),
        new("RenameRef", Gesture("F2")),
        new("ResetRevisionPathFilter", Gesture("Ctrl+Shift+H")),
        new("ResetRevisionFilter", Gesture("Ctrl+Shift+I")),
        new("RevisionFilter", Gesture("Ctrl+I")),
        new("SelectAsBaseToCompare", Gesture("Ctrl+L")),
        new("SelectCurrentRevision", Gesture("Ctrl+Shift+C")),
        new("SelectNextForkPointAsDiffBase", Gesture("Ctrl+K")),
        new("ShowAllBranches", Gesture("Ctrl+Shift+A")),
        new("ShowCurrentBranchOnly", Gesture("Ctrl+Shift+U")),
        new("ShowFilteredBranches", Gesture("Ctrl+Shift+T")),
        new("ShowFirstParent", Gesture("Ctrl+Shift+S")),
        new("ShowReflogReferences", Gesture("Ctrl+Shift+L")),
        new("ShowRemoteBranches", Gesture("Ctrl+Shift+R")),
        new("ToggleAuthorDateCommitDate", null),
        new("ToggleBetweenArtificialAndHeadCommits", Gesture("Ctrl+OemBackslash")),
        new("ToggleDrawNonRelativesGray", null),
        new("ToggleHighlightSelectedBranch", Gesture("Ctrl+Shift+B")),
        new("ToggleOrderRevisionsByDate", null),
        new("ToggleRevisionGraph", null),
        new("ToggleShowGitNotes", null),
        new("ToggleShowGitNotesColumn", null),
        new("ToggleHideMergeCommits", Gesture("Ctrl+Shift+M")),
        new("ToggleShowRelativeDate", null),
        new("ToggleShowTags", Gesture("Ctrl+Alt+T")),
    ];

    /// <summary>
    ///  Gets the commands that fire only while the revision grid has focus on macOS, where their gesture is a text-editing
    ///  key (⌘X, D56). Every other grid command works in the whole window, as WinForms routed them after the form's own.
    /// </summary>
    public static IReadOnlySet<string> RevisionGridOnlyOnMacOS { get; } = new HashSet<string>(StringComparer.Ordinal) { "CreateFixupCommit" };

    /// <summary>Returns the definition of <paramref name="command"/>, or <see langword="null"/> when it has no default (WinForms <c>Keys.None</c>).</summary>
    public static HotkeyDefinition? Find(string command) => All.SingleOrDefault(definition => definition.Command == command);
}
