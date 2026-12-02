using GitUI.Avalonia.Platform;
using GitUI.CommandsDialogs;
using static GitUI.Avalonia.Hotkey.HotkeyDefinition;

namespace GitUI.Avalonia.Hotkey;

/// <summary>
///  The hotkey commands of the main window (<see cref="FormBrowseCommand"/>, settings section "Browse") with their
///  WinForms defaults (<c>HotkeySettingsManager</c> at the reference commit) and the macOS gestures of D46 and §7.1,
///  plus the menu items' fixed shortcuts (<see cref="FormBrowseMenuShortcut"/>).
/// </summary>
public static class FormBrowseHotkeys
{
    /// <summary>The WinForms settings section name.</summary>
    public const string SettingsName = "Browse";

    /// <summary>Gets every command of the main window.</summary>
    public static IReadOnlyList<HotkeyDefinition> All { get; } =
    [
        new(FormBrowseCommand.AddNotes, Gesture("Ctrl+Shift+N")),
        new(FormBrowseCommand.CheckoutBranch, Gesture("Ctrl+OemPeriod"), MacOS: Gesture("Meta+Alt+OemPeriod")),
        new(FormBrowseCommand.CloseRepository, Gesture("Ctrl+W")),
        new(FormBrowseCommand.Commit, Gesture("Ctrl+Space"), MacOS: Gesture("Meta+Enter")),
        new(FormBrowseCommand.CreateBranch, Gesture("Ctrl+B")),
        new(FormBrowseCommand.CreateTag, Gesture("Ctrl+T")),
        new(FormBrowseCommand.EditFile, Gesture("F4")),
        new(FormBrowseCommand.FindFileInSelectedCommit, Gesture("Ctrl+Shift+F")),
        new(FormBrowseCommand.FocusLeftPanel, Gesture("Ctrl+D0")),
        new(FormBrowseCommand.FocusRevisionGrid, Gesture("Ctrl+D1")),
        new(FormBrowseCommand.FocusCommitInfo, Gesture("Ctrl+D2")),
        new(FormBrowseCommand.FocusDiff, Gesture("Ctrl+D3")),
        new(FormBrowseCommand.FocusFileTree, Gesture("Ctrl+D4")),
        new(FormBrowseCommand.FocusGpgInfo, Gesture("Ctrl+D5")),
        new(FormBrowseCommand.FocusGitConsole, Gesture("Ctrl+D6")),
        new(FormBrowseCommand.FocusBuildServerStatus, Gesture("Ctrl+D7")),
        new(FormBrowseCommand.FocusOutputHistoryAndToggleIfPanel, Gesture("Ctrl+D9")),
        new(FormBrowseCommand.FocusNextTab, Gesture("Ctrl+Tab"), MacOS: Gesture("Ctrl+Tab")),
        new(FormBrowseCommand.FocusPrevTab, Gesture("Ctrl+Shift+Tab"), MacOS: Gesture("Ctrl+Shift+Tab")),
        new(FormBrowseCommand.FocusFilter, Gesture("Ctrl+E")),
        new(FormBrowseCommand.GitBash, Gesture("Ctrl+G"), MacOS: Gesture("Meta+Alt+T")),
        new(FormBrowseCommand.GitGui, null),
        new(FormBrowseCommand.GitGitK, null),
        new(FormBrowseCommand.GoToChild, Gesture("Ctrl+N"), MacOS: Gesture("Meta+OemCloseBrackets")),
        new(FormBrowseCommand.GoToParent, Gesture("Ctrl+P"), MacOS: Gesture("Meta+OemOpenBrackets")),
        new(FormBrowseCommand.GoToSubmodule, null),
        new(FormBrowseCommand.GoToSuperproject, null),
        new(FormBrowseCommand.ManageWorkTrees, Gesture("Ctrl+Alt+W")),
        new(FormBrowseCommand.MergeBranches, Gesture("Ctrl+M"), MacOS: Gesture("Meta+Shift+M")),
        new(FormBrowseCommand.OpenAsTempFile, Gesture("Ctrl+F3")),
        new(FormBrowseCommand.OpenAsTempFileWith, Gesture("Ctrl+Shift+F3")),
        new(FormBrowseCommand.OpenCommitsWithDifftool, null),
        new(FormBrowseCommand.OpenRepo, Gesture("Ctrl+O")),
        new(FormBrowseCommand.OpenSettings, Gesture("Ctrl+OemComma")),
        new(FormBrowseCommand.OpenWithDifftool, Gesture("F3")),
        new(FormBrowseCommand.OpenWithDifftoolFirstToLocal, Gesture("Alt+F3")),
        new(FormBrowseCommand.OpenWithDifftoolSelectedToLocal, Gesture("Shift+Alt+F3")),
        new(FormBrowseCommand.PullOrFetch, Gesture("Ctrl+Down")),
        new(FormBrowseCommand.Push, Gesture("Ctrl+Up")),
        new(FormBrowseCommand.QuickFetch, Gesture("Ctrl+Shift+Down")),
        new(FormBrowseCommand.QuickPull, Gesture("Ctrl+Shift+P")),
        new(FormBrowseCommand.QuickPullOrFetch, Gesture("F8")),
        new(FormBrowseCommand.QuickPush, Gesture("Ctrl+Shift+Up")),
        new(FormBrowseCommand.Rebase, Gesture("Ctrl+Shift+E")),
        new(FormBrowseCommand.Stash, Gesture("Ctrl+Alt+Up")),
        new(FormBrowseCommand.StashPop, Gesture("Ctrl+Alt+Down")),
        new(FormBrowseCommand.StashStaged, Gesture("Ctrl+Shift+Alt+Up")),
        new(FormBrowseCommand.ToggleBetweenArtificialAndHeadCommits, Gesture("Ctrl+OemBackslash")),
        new(FormBrowseCommand.ToggleLeftPanel, Gesture("Ctrl+Alt+C")),
    ];

    /// <summary>
    ///  Gets the shortcuts WinForms fixed in the Designer (<c>ShortcutKeys</c>), not hotkey commands. Exit has none on
    ///  macOS: the app menu's Quit ⌘Q replaces it (§7.2).
    /// </summary>
    public static IReadOnlyList<HotkeyDefinition> MenuShortcuts { get; } =
    [
        new(FormBrowseMenuShortcut.Exit, Gesture("Ctrl+Q")),
        new(FormBrowseMenuShortcut.FileExplorer, Gesture("Ctrl+Shift+O")),
        new(FormBrowseMenuShortcut.GitCommandLog, Gesture("F12")),
        new(FormBrowseMenuShortcut.Refresh, Gesture("F5")),
    ];

    /// <summary>
    ///  Gets the commands whose macOS gesture is a text-editing key (⌘↑/⌘↓, ⇧⌘↑/⇧⌘↓): on macOS they belong to the revision
    ///  grid and fire only while it has focus (D56), and the menu bar shows no shortcut for them (D77).
    /// </summary>
    public static IReadOnlySet<FormBrowseCommand> RevisionGridOnlyOnMacOS { get; } = new HashSet<FormBrowseCommand>
    {
        FormBrowseCommand.PullOrFetch, FormBrowseCommand.Push, FormBrowseCommand.QuickFetch, FormBrowseCommand.QuickPush,
    };

    /// <summary>
    ///  Gets the menu items whose shortcut text comes from a command (WinForms <c>ShortcutKeyDisplayString</c> and
    ///  <c>ShortcutKeys</c>), by item name. Several items may show one command (Pull/Fetch, Open pull dialog).
    /// </summary>
    public static IReadOnlyDictionary<string, Enum> MenuItemCommands { get; } = new Dictionary<string, Enum>(StringComparer.Ordinal)
    {
        ["openToolStripMenuItem"] = FormBrowseCommand.OpenRepo,
        ["exitToolStripMenuItem"] = FormBrowseMenuShortcut.Exit,
        ["fileExplorerToolStripMenuItem"] = FormBrowseMenuShortcut.FileExplorer,
        ["manageWorktreeToolStripMenuItem"] = FormBrowseCommand.ManageWorkTrees,
        ["closeToolStripMenuItem"] = FormBrowseCommand.CloseRepository,
        ["commitToolStripMenuItem"] = FormBrowseCommand.Commit,
        ["pullToolStripMenuItem"] = FormBrowseCommand.PullOrFetch,
        ["pushToolStripMenuItem"] = FormBrowseCommand.Push,
        ["branchToolStripMenuItem"] = FormBrowseCommand.CreateBranch,
        ["checkoutBranchToolStripMenuItem"] = FormBrowseCommand.CheckoutBranch,
        ["mergeBranchToolStripMenuItem"] = FormBrowseCommand.MergeBranches,
        ["rebaseToolStripMenuItem"] = FormBrowseCommand.Rebase,
        ["tagToolStripMenuItem"] = FormBrowseCommand.CreateTag,
        ["gitBashToolStripMenuItem"] = FormBrowseCommand.GitBash,
        ["gitGUIToolStripMenuItem"] = FormBrowseCommand.GitGui,
        ["kGitToolStripMenuItem"] = FormBrowseCommand.GitGitK,
        ["gitcommandLogToolStripMenuItem"] = FormBrowseMenuShortcut.GitCommandLog,
        ["settingsToolStripMenuItem"] = FormBrowseCommand.OpenSettings,
        ["pullToolStripMenuItem1"] = FormBrowseCommand.PullOrFetch,
        ["stashChangesToolStripMenuItem"] = FormBrowseCommand.Stash,
        ["stashStagedToolStripMenuItem"] = FormBrowseCommand.StashStaged,
        ["stashPopToolStripMenuItem"] = FormBrowseCommand.StashPop,
    };

    /// <summary>Returns the definition of a hotkey command.</summary>
    public static HotkeyDefinition Get(FormBrowseCommand command) => All.Single(definition => definition.Command.Equals(command));

    /// <summary>Returns the definition of a menu shortcut.</summary>
    public static HotkeyDefinition Get(FormBrowseMenuShortcut shortcut) => MenuShortcuts.Single(definition => definition.Command.Equals(shortcut));

    /// <summary>Returns the definition of a <see cref="FormBrowseCommand"/> or a <see cref="FormBrowseMenuShortcut"/>.</summary>
    public static HotkeyDefinition Get(Enum command) => All.Concat(MenuShortcuts).Single(definition => definition.Command.Equals(command));

    /// <summary>Returns whether <paramref name="command"/> belongs to the revision grid on <paramref name="environment"/> (D56).</summary>
    public static bool IsRevisionGridOnly(Enum command, DesktopEnvironment environment)
        => environment.IsMacOS && command is FormBrowseCommand browseCommand && RevisionGridOnlyOnMacOS.Contains(browseCommand);
}
