using GitExtensions.Extensibility.Translations;

namespace GitUI.UserControls.RevisionGrid;

/// <summary>
///  The Navigate and View menus of the main window, which WinForms builds from the revision grid's commands
///  (<c>RevisionGridMenuCommands</c>): the same names, texts, order, group headers and hotkeys. Their texts are
///  translated under the <c>RevisionGrid</c> category, not the main window's (sanity S13).
/// </summary>
[TranslationCategory(Category)]
public sealed class RevisionGridMenuCommands
{
    /// <summary>The translation category: the WinForms revision grid's.</summary>
    public const string Category = "RevisionGrid";

    private const string MergeBaseToolTip = "Selects the common ancestor commit (merge base), which is the most recent shared ancestor of the selected commits (or if only one commit is selected, between it and the checked out commit (HEAD))";
    private const string QuickSearchToolTip = "Start typing in revision grid to start quick search.";

    /// <summary>Gets the Navigate menu.</summary>
    public IReadOnlyList<MenuCommandItem> Navigate { get; } =
    [
        MenuCommandItem.Item("ToggleBetweenArtificialAndHeadCommits", "&Toggle between artificial and HEAD commits", hotkey: RevisionGridCommand.ToggleBetweenArtificialAndHeadCommits, icon: "WorkingDirChanges.png"),
        MenuCommandItem.Item("GotoCurrentRevision", "Go to c&urrent revision", hotkey: RevisionGridCommand.SelectCurrentRevision, icon: "GotoCurrentRevision.png"),
        MenuCommandItem.Item("GotoCommit", "Go to &commit...", hotkey: RevisionGridCommand.GoToCommit, icon: "GotoCommit.png"),
        MenuCommandItem.Separator(),
        MenuCommandItem.Item("GotoChildCommit", "Go to c&hild commit", hotkey: RevisionGridCommand.GoToChild, icon: "GoToChildCommit.png"),
        MenuCommandItem.Item("GotoParentCommit", "Go to &parent commit", hotkey: RevisionGridCommand.GoToParent, icon: "GoToParentCommit.png"),
        MenuCommandItem.Item("GotoFirstParentCommit", "Go to f&irst parent commit", hotkey: RevisionGridCommand.GoToFirstParent, icon: "GoToFirstParentCommit.png"),
        MenuCommandItem.Item("GotoLastParentCommit", "Go to &last parent commit", hotkey: RevisionGridCommand.GoToLastParent, icon: "GoToLastParentCommit.png"),
        MenuCommandItem.Item("GotoMergeBaseCommit", "Go to common &ancestor (merge base)", hotkey: RevisionGridCommand.GoToMergeBase, toolTipText: MergeBaseToolTip, icon: "GoToMergeBaseCommit.png"),
        MenuCommandItem.Separator(),
        MenuCommandItem.Item("NavigateBackward", "Navigate &backward", hotkey: RevisionGridCommand.NavigateBackward, icon: "NavigateBackward.png"),
        MenuCommandItem.Item("NavigateForward", "Navigate &forward", hotkey: RevisionGridCommand.NavigateForward, icon: "NavigateForward.png"),
        MenuCommandItem.Separator(),
        MenuCommandItem.Item("QuickSearch", "&Quick search", toolTipText: QuickSearchToolTip),
        MenuCommandItem.Item("PrevQuickSearch", "Quick search p&revious", hotkey: RevisionGridCommand.PrevQuickSearch),
        MenuCommandItem.Item("NextQuickSearch", "Quick search &next", hotkey: RevisionGridCommand.NextQuickSearch),
    ];

    /// <summary>Gets the View menu's revision-grid part (the main window adds Toolbars after it).</summary>
    public IReadOnlyList<MenuCommandItem> View { get; } =
    [
        MenuCommandItem.Header("Branches"),
        MenuCommandItem.Item("ShowAllBranches", "Show &all branches", hotkey: RevisionGridCommand.ShowAllBranches, isCheckable: true, icon: "BranchLocal.png"),
        MenuCommandItem.Item("ShowCurrentBranchOnly", "Show &current branch only", hotkey: RevisionGridCommand.ShowCurrentBranchOnly, isCheckable: true, icon: "BranchFilter.png"),
        MenuCommandItem.Item("ShowFilteredBranches", "Show &filtered branches", hotkey: RevisionGridCommand.ShowFilteredBranches, isCheckable: true, icon: "BranchFilter.png"),
        MenuCommandItem.Item("ShowReflogReferences", "Show &reflog references", hotkey: RevisionGridCommand.ShowReflogReferences, isCheckable: true, icon: "Book.png"),
        MenuCommandItem.Separator(),
        MenuCommandItem.Item("filterToolStripMenuItem", "Advanced filter...", hotkey: RevisionGridCommand.RevisionFilter, icon: "EditFilter.png"),
        MenuCommandItem.Separator(),
        MenuCommandItem.Item("drawNonrelativesGrayToolStripMenuItem", "Draw non relatives gra&y", isCheckable: true),
        MenuCommandItem.Item("HighlightSelectedBranch", "Highlight selected branch (until refresh)", hotkey: RevisionGridCommand.ToggleHighlightSelectedBranch),
        MenuCommandItem.Separator(),
        MenuCommandItem.Header("Commits"),
        MenuCommandItem.Item("ShowArtificialCommits", "Show artificial commits", isCheckable: true),
        MenuCommandItem.Item("ShowStashes", "Show stashes", hotkey: RevisionGridCommand.ShowStashes, isCheckable: true),
        MenuCommandItem.Item("showGitNotesToolStripMenuItem", "Show git &notes", isCheckable: true),
        MenuCommandItem.Item("ShowSessionRefs", "Show agentic sessions (&Q)", isCheckable: true),
        MenuCommandItem.Separator(),
        MenuCommandItem.Header("Grid labels"),
        MenuCommandItem.Item("ShowRemoteBranches", "Show remote &branches", hotkey: RevisionGridCommand.ShowRemoteBranches, isCheckable: true),
        MenuCommandItem.Item("showTagsToolStripMenuItem", "Show &tags", hotkey: RevisionGridCommand.ToggleShowTags, isCheckable: true),
        MenuCommandItem.Item("ShowSuperprojectTags", "Show su&perproject tags", isCheckable: true),
        MenuCommandItem.Item("ShowSuperprojectRemoteBranches", "Show superpro&ject remote branches", isCheckable: true),
        MenuCommandItem.Item("ShowSuperprojectBranches", "Show sup&erproject branches", isCheckable: true),
        MenuCommandItem.Separator(),
        MenuCommandItem.Header("Grid info"),
        MenuCommandItem.Item("showBuildStatusIconToolStripMenuItem", "Show build status &icon", isCheckable: true),
        MenuCommandItem.Item("showBuildStatusTextToolStripMenuItem", "Show build status te&xt", isCheckable: true),
        MenuCommandItem.Item("showCommitMessageBodyToolStripMenuItem", "Show commit message body", isCheckable: true),
        MenuCommandItem.Item("showAuthorDateToolStripMenuItem", "Sho&w author date", isCheckable: true),
        MenuCommandItem.Item("showRelativeDateToolStripMenuItem", "Show relati&ve date", isCheckable: true),
        MenuCommandItem.Separator(),
        MenuCommandItem.Header("Columns"),
        MenuCommandItem.Item("showRevisionGraphColumnToolStripMenuItem", "Show revision &graph column", isCheckable: true),
        MenuCommandItem.Item("showGitNotesColumnToolStripMenuItem", "Show Git &notes column", isCheckable: true),
        MenuCommandItem.Item("showAuthorAvatarColumnToolStripMenuItem", "Show aut&hor avatar column", isCheckable: true),
        MenuCommandItem.Item("showAuthorNameColumnToolStripMenuItem", "Show a&uthor name column", isCheckable: true),
        MenuCommandItem.Item("showDateColumnToolStripMenuItem", "Show &date column", isCheckable: true),
        MenuCommandItem.Item("showIdColumnToolStripMenuItem", "Show SHA&-1 column", isCheckable: true),
        MenuCommandItem.Separator(),
        MenuCommandItem.Header("Sorting"),
        MenuCommandItem.Item("AuthorDateSort", "&Sort commits by author date", isCheckable: true),
        MenuCommandItem.Item("TopoOrder", "Arrange c&ommits by topo order (ancestor order)", isCheckable: true),
        MenuCommandItem.Separator(),
        MenuCommandItem.Header("Settings persistence"),
        MenuCommandItem.Item("SaveAsDefault", "Save current view settings as default"),
    ];

    /// <summary>Returns the translatable entries (name, item) of both menus, without separators, as WinForms <c>MenuCommandsBase</c> lists them.</summary>
    public IEnumerable<(string Name, object Item)> TranslatableItems()
        => Navigate.Concat(View).Where(item => item.Kind != MenuCommandKind.Separator).Select(item => (item.Name, (object)item));
}
