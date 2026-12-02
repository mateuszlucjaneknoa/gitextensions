using static GitUI.Avalonia.Hotkey.HotkeyDefinition;

namespace GitUI.Avalonia.Hotkey;

/// <summary>
///  The hotkey commands of the main window (WinForms <c>FormBrowse.Command</c>, settings section "Browse") with their
///  WinForms defaults (<c>HotkeySettingsManager</c> at the reference commit) and the macOS gestures of D46 and §7.1.
/// </summary>
public static class FormBrowseHotkeys
{
    /// <summary>The WinForms settings section name.</summary>
    public const string SettingsName = "Browse";

    /// <summary>Gets every command of the main window.</summary>
    public static IReadOnlyList<HotkeyDefinition> All { get; } =
    [
        new("AddNotes", Gesture("Ctrl+Shift+N")),
        new("CheckoutBranch", Gesture("Ctrl+OemPeriod"), MacOS: Gesture("Meta+Alt+OemPeriod")),
        new("CloseRepository", Gesture("Ctrl+W")),
        new("Commit", Gesture("Ctrl+Space"), MacOS: Gesture("Meta+Enter")),
        new("CreateBranch", Gesture("Ctrl+B")),
        new("CreateTag", Gesture("Ctrl+T")),
        new("EditFile", Gesture("F4")),
        new("FindFileInSelectedCommit", Gesture("Ctrl+Shift+F")),
        new("FocusLeftPanel", Gesture("Ctrl+D0")),
        new("FocusRevisionGrid", Gesture("Ctrl+D1")),
        new("FocusCommitInfo", Gesture("Ctrl+D2")),
        new("FocusDiff", Gesture("Ctrl+D3")),
        new("FocusFileTree", Gesture("Ctrl+D4")),
        new("FocusGpgInfo", Gesture("Ctrl+D5")),
        new("FocusGitConsole", Gesture("Ctrl+D6")),
        new("FocusBuildServerStatus", Gesture("Ctrl+D7")),
        new("FocusOutputHistoryAndToggleIfPanel", Gesture("Ctrl+D9")),
        new("FocusNextTab", Gesture("Ctrl+Tab"), MacOS: Gesture("Ctrl+Tab")),
        new("FocusPrevTab", Gesture("Ctrl+Shift+Tab"), MacOS: Gesture("Ctrl+Shift+Tab")),
        new("FocusFilter", Gesture("Ctrl+E")),
        new("GitBash", Gesture("Ctrl+G"), MacOS: Gesture("Meta+Alt+T")),
        new("GitGui", null),
        new("GitGitK", null),
        new("GoToChild", Gesture("Ctrl+N"), MacOS: Gesture("Meta+OemCloseBrackets")),
        new("GoToParent", Gesture("Ctrl+P"), MacOS: Gesture("Meta+OemOpenBrackets")),
        new("GoToSubmodule", null),
        new("GoToSuperproject", null),
        new("ManageWorkTrees", Gesture("Ctrl+Alt+W")),
        new("MergeBranches", Gesture("Ctrl+M"), MacOS: Gesture("Meta+Shift+M")),
        new("OpenAsTempFile", Gesture("Ctrl+F3")),
        new("OpenAsTempFileWith", Gesture("Ctrl+Shift+F3")),
        new("OpenCommitsWithDifftool", null),
        new("OpenRepo", Gesture("Ctrl+O")),
        new("OpenSettings", Gesture("Ctrl+OemComma")),
        new("OpenWithDifftool", Gesture("F3")),
        new("OpenWithDifftoolFirstToLocal", Gesture("Alt+F3")),
        new("OpenWithDifftoolSelectedToLocal", Gesture("Shift+Alt+F3")),
        new("PullOrFetch", Gesture("Ctrl+Down")),
        new("Push", Gesture("Ctrl+Up")),
        new("QuickFetch", Gesture("Ctrl+Shift+Down")),
        new("QuickPull", Gesture("Ctrl+Shift+P")),
        new("QuickPullOrFetch", Gesture("F8")),
        new("QuickPush", Gesture("Ctrl+Shift+Up")),
        new("Rebase", Gesture("Ctrl+Shift+E")),
        new("Stash", Gesture("Ctrl+Alt+Up")),
        new("StashPop", Gesture("Ctrl+Alt+Down")),
        new("StashStaged", Gesture("Ctrl+Shift+Alt+Up")),
        new("ToggleBetweenArtificialAndHeadCommits", Gesture("Ctrl+OemBackslash")),
        new("ToggleLeftPanel", Gesture("Ctrl+Alt+C")),
    ];

    /// <summary>
    ///  Gets the commands whose macOS gesture is a text-editing key (⌘↑/⌘↓, ⇧⌘↑/⇧⌘↓): on macOS they belong to the revision
    ///  grid and fire only while it has focus (D56), and the menu bar shows no shortcut for them (D77).
    /// </summary>
    public static IReadOnlySet<string> RevisionGridOnlyOnMacOS { get; } = new HashSet<string>(StringComparer.Ordinal) { "PullOrFetch", "Push", "QuickFetch", "QuickPush" };

    /// <summary>Returns whether <paramref name="command"/> belongs to the revision grid on <paramref name="environment"/> (D56).</summary>
    public static bool IsRevisionGridOnly(string command, Platform.DesktopEnvironment environment)
        => environment.IsMacOS && RevisionGridOnlyOnMacOS.Contains(command);

    /// <summary>The menu shortcut of Start → Exit (WinForms <c>ShortcutKeys</c>; on macOS, Quit ⌘Q in the app menu instead).</summary>
    public const string Exit = "Exit";

    /// <summary>The menu shortcut of Repository → File Explorer.</summary>
    public const string FileExplorer = "FileExplorer";

    /// <summary>The menu shortcut of Tools → Git command log.</summary>
    public const string GitCommandLog = "GitCommandLog";

    /// <summary>The Refresh key (the Refresh button's tooltip names it).</summary>
    public const string Refresh = "Refresh";

    /// <summary>
    ///  Gets the shortcuts WinForms fixed in the Designer (<c>ShortcutKeys</c>), not hotkey commands. Exit has none on
    ///  macOS: the app menu's Quit ⌘Q replaces it (§7.2).
    /// </summary>
    public static IReadOnlyList<HotkeyDefinition> MenuShortcuts { get; } =
    [
        new(Exit, Gesture("Ctrl+Q")),
        new(FileExplorer, Gesture("Ctrl+Shift+O")),
        new(GitCommandLog, Gesture("F12")),
        new(Refresh, Gesture("F5")),
    ];

    /// <summary>
    ///  Gets the menu items whose shortcut text comes from a command (WinForms <c>ShortcutKeyDisplayString</c> and
    ///  <c>ShortcutKeys</c>), by item name. Several items may show one command (Pull/Fetch, Open pull dialog).
    /// </summary>
    public static IReadOnlyDictionary<string, string> MenuItemCommands { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["openToolStripMenuItem"] = "OpenRepo",
        ["exitToolStripMenuItem"] = Exit,
        ["fileExplorerToolStripMenuItem"] = FileExplorer,
        ["manageWorktreeToolStripMenuItem"] = "ManageWorkTrees",
        ["closeToolStripMenuItem"] = "CloseRepository",
        ["commitToolStripMenuItem"] = "Commit",
        ["pullToolStripMenuItem"] = "PullOrFetch",
        ["pushToolStripMenuItem"] = "Push",
        ["branchToolStripMenuItem"] = "CreateBranch",
        ["checkoutBranchToolStripMenuItem"] = "CheckoutBranch",
        ["mergeBranchToolStripMenuItem"] = "MergeBranches",
        ["rebaseToolStripMenuItem"] = "Rebase",
        ["tagToolStripMenuItem"] = "CreateTag",
        ["gitBashToolStripMenuItem"] = "GitBash",
        ["gitGUIToolStripMenuItem"] = "GitGui",
        ["kGitToolStripMenuItem"] = "GitGitK",
        ["gitcommandLogToolStripMenuItem"] = GitCommandLog,
        ["settingsToolStripMenuItem"] = "OpenSettings",
        ["pullToolStripMenuItem1"] = "PullOrFetch",
        ["stashChangesToolStripMenuItem"] = "Stash",
        ["stashStagedToolStripMenuItem"] = "StashStaged",
        ["stashPopToolStripMenuItem"] = "StashPop",
    };

    /// <summary>Returns the definition of <paramref name="command"/>, a hotkey command or a menu shortcut.</summary>
    public static HotkeyDefinition Get(string command)
        => All.Concat(MenuShortcuts).Single(definition => definition.Command == command);
}
