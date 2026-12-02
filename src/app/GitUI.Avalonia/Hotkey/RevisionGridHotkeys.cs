using GitUI.Avalonia.Platform;
using GitUI.UserControls.RevisionGrid;
using static GitUI.Avalonia.Hotkey.HotkeyDefinition;

namespace GitUI.Avalonia.Hotkey;

/// <summary>
///  The hotkey commands of the revision grid (<see cref="RevisionGridCommand"/>, settings section "RevisionGrid") with
///  their WinForms defaults and the macOS gestures of D46 and D85. The grid owns all of them; the window also runs those
///  whose gesture is not a text-editing key (<see cref="IsWindowWide"/>), as WinForms routed them from the form.
/// </summary>
public static class RevisionGridHotkeys
{
    /// <summary>The WinForms settings section name.</summary>
    public const string SettingsName = "RevisionGrid";

    /// <summary>Gets every command of the revision grid that has a default.</summary>
    public static IReadOnlyList<HotkeyDefinition> All { get; } =
    [
        new(RevisionGridCommand.CompareSelectedCommits, null),
        new(RevisionGridCommand.CompareToBase, Gesture("Ctrl+R")),
        new(RevisionGridCommand.CompareToBranch, null),
        new(RevisionGridCommand.CompareToCurrentBranch, null),
        new(RevisionGridCommand.CompareToWorkingDirectory, Gesture("Ctrl+D")),
        new(RevisionGridCommand.CreateAmendCommit, null),
        new(RevisionGridCommand.CreateFixupCommit, Gesture("Ctrl+X")),
        new(RevisionGridCommand.CreateSquashCommit, Gesture("Ctrl+Shift+X")),
        new(RevisionGridCommand.DeleteRef, Gesture("Delete")),
        new(RevisionGridCommand.GoToChild, Gesture("Ctrl+N"), MacOS: Gesture("Meta+OemCloseBrackets")),
        new(RevisionGridCommand.GoToCommit, Gesture("Ctrl+Shift+G")),
        new(RevisionGridCommand.GoToFirstParent, Gesture("Ctrl+Left")),
        new(RevisionGridCommand.GoToLastParent, Gesture("Ctrl+Right")),
        new(RevisionGridCommand.GoToMergeBase, Gesture("Ctrl+Shift+K")),
        new(RevisionGridCommand.GoToParent, Gesture("Ctrl+P"), MacOS: Gesture("Meta+OemOpenBrackets")),
        new(RevisionGridCommand.NavigateBackward, Gesture("Alt+Left")),
        new(RevisionGridCommand.NavigateBackward_AlternativeHotkey, Gesture("BrowserBack")),
        new(RevisionGridCommand.NavigateForward, Gesture("Alt+Right")),
        new(RevisionGridCommand.NavigateForward_AlternativeHotkey, Gesture("BrowserForward")),
        new(RevisionGridCommand.NextQuickSearch, Gesture("Alt+Down")),
        new(RevisionGridCommand.OpenCommitsWithDifftool, null),
        new(RevisionGridCommand.PrevQuickSearch, Gesture("Alt+Up")),
        new(RevisionGridCommand.RenameRef, Gesture("F2")),
        new(RevisionGridCommand.ResetRevisionPathFilter, Gesture("Ctrl+Shift+H")),
        new(RevisionGridCommand.ResetRevisionFilter, Gesture("Ctrl+Shift+I")),
        new(RevisionGridCommand.RevisionFilter, Gesture("Ctrl+I")),
        new(RevisionGridCommand.SelectAsBaseToCompare, Gesture("Ctrl+L")),
        new(RevisionGridCommand.SelectCurrentRevision, Gesture("Ctrl+Shift+C")),
        new(RevisionGridCommand.SelectNextForkPointAsDiffBase, Gesture("Ctrl+K")),
        new(RevisionGridCommand.ShowAllBranches, Gesture("Ctrl+Shift+A")),
        new(RevisionGridCommand.ShowCurrentBranchOnly, Gesture("Ctrl+Shift+U")),
        new(RevisionGridCommand.ShowFilteredBranches, Gesture("Ctrl+Shift+T")),
        new(RevisionGridCommand.ShowFirstParent, Gesture("Ctrl+Shift+S")),
        new(RevisionGridCommand.ShowReflogReferences, Gesture("Ctrl+Shift+L")),
        new(RevisionGridCommand.ShowRemoteBranches, Gesture("Ctrl+Shift+R")),
        new(RevisionGridCommand.ToggleAuthorDateCommitDate, null),
        new(RevisionGridCommand.ToggleBetweenArtificialAndHeadCommits, Gesture("Ctrl+OemBackslash")),
        new(RevisionGridCommand.ToggleDrawNonRelativesGray, null),
        new(RevisionGridCommand.ToggleHighlightSelectedBranch, Gesture("Ctrl+Shift+B")),
        new(RevisionGridCommand.ToggleOrderRevisionsByDate, null),
        new(RevisionGridCommand.ToggleRevisionGraph, null),
        new(RevisionGridCommand.ToggleShowGitNotes, null),
        new(RevisionGridCommand.ToggleShowGitNotesColumn, null),
        new(RevisionGridCommand.ToggleHideMergeCommits, Gesture("Ctrl+Shift+M"), MacOS: Gesture("Ctrl+Meta+M")),
        new(RevisionGridCommand.ToggleShowRelativeDate, null),
        new(RevisionGridCommand.ToggleShowTags, Gesture("Ctrl+Alt+T"), MacOS: Gesture("Ctrl+Meta+T")),
    ];

    /// <summary>
    ///  Gets the commands whose macOS gesture is a text-editing key (⌘X, D56): they fire only while the grid has focus.
    ///  Covered by <see cref="IsWindowWide"/>; listed for the D56 tests.
    /// </summary>
    public static IReadOnlySet<RevisionGridCommand> RevisionGridOnlyOnMacOS { get; } = new HashSet<RevisionGridCommand> { RevisionGridCommand.CreateFixupCommit };

    /// <summary>Returns the definition of <paramref name="command"/>, or <see langword="null"/> when it has no default (WinForms <c>Keys.None</c>).</summary>
    public static HotkeyDefinition? Find(RevisionGridCommand command) => All.SingleOrDefault(definition => definition.Command.Equals(command));

    /// <summary>
    ///  Returns whether the window runs <paramref name="definition"/> wherever the focus is: only when its gesture is not a
    ///  text-editing key (WinForms applied <c>IsTextEditKey</c> before routing a key from the form to the grid, sanity I2).
    ///  Delete, Ctrl+X, Ctrl+←/→ run only with the grid focused.
    /// </summary>
    public static bool IsWindowWide(HotkeyDefinition definition, DesktopEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return definition.Resolve(environment) is { } gesture && !TextEditKeys.IsTextEditKey(gesture.Key, gesture.KeyModifiers, environment);
    }
}
