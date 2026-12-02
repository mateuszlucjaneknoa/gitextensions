using System.Security.Cryptography;
using GitExtensions.Extensibility.Plugins;
using GitExtensions.Extensibility.Settings;
using GitUIPluginInterfaces;

namespace GitExtensions.Extensibility.Git;

/// <summary>
///  The commands the host offers to plugins and the front end. Every member that shows UI is asynchronous
///  and takes the opaque <c>owner</c> window provided by the front end.
/// </summary>
public interface IGitUICommands : IServiceProvider
{
    event EventHandler<GitUIEventArgs>? PostBrowseInitialize;
    event EventHandler<GitUIPostActionEventArgs>? PostCheckoutBranch;
    event EventHandler<GitUIPostActionEventArgs>? PostCheckoutRevision;
    event EventHandler<GitUIPostActionEventArgs>? PostCommit;
    event EventHandler<GitUIPostActionEventArgs>? PostEditGitIgnore;
    event EventHandler<GitUIEventArgs>? PostRegisterPlugin;
    event EventHandler<GitUIEventArgs>? PostRepositoryChanged;
    event EventHandler<GitUIPostActionEventArgs>? PostSettings;
    event EventHandler<GitUIPostActionEventArgs>? PostUpdateSubmodules;
    event EventHandler<GitUIEventArgs>? PreCheckoutBranch;
    event EventHandler<GitUIEventArgs>? PreCheckoutRevision;
    event EventHandler<GitUIEventArgs>? PreCommit;

    IBrowseRepo? BrowseRepo { get; set; }

    IGitModule Module { get; }

    /// <summary>
    /// RepoChangedNotifier.Notify() should be called after each action that changes repo state
    /// </summary>
    ILockableNotifier RepoChangedNotifier { get; }

    void AddCommitTemplate(string key, Func<string> addingText, ReadOnlyMemory<byte>? iconPng, bool isRegex = false);
    Task AddUpstreamRemoteAsync(object? owner, IRepositoryHostPlugin gitHoster);
    IGitRemoteCommand CreateRemoteCommand();
    Task<bool> DoActionOnRepoAsync(Func<Task<bool>> action);
    Task OpenWithDifftoolAsync(object? owner, IReadOnlyList<GitRevision?> revisions, string fileName, string? oldFileName, RevisionDiffKind diffKind, bool isTracked, string? customTool = null);
    void RaisePostBrowseInitialize(object? owner);
    void RaisePostRegisterPlugin(object? owner);
    void RemoveCommitTemplate(string key);
    bool RunCommand(IReadOnlyList<string> args);
    Task ShowModelessViewAsync(object? owner, bool requiresValidWorkingDir, EventHandler<GitUIEventArgs>? preEvent, EventHandler<GitUIPostActionEventArgs>? postEvent, Func<object> provideView);
    Task<bool> StartAddFilesDialogAsync(object? owner, string? addFiles = null);
    Task<bool> StartAddToGitIgnoreDialogAsync(object? owner, bool localExclude, params string[] filePattern);
    Task<bool> StartAmendCommitDialogAsync(object? owner, GitRevision revision);
    Task<bool> StartApplyPatchDialogAsync(object? owner, string? patchFile = null);
    Task<bool> StartArchiveDialogAsync(object? owner = null, GitRevision? revision = null, GitRevision? revision2 = null, string? path = null);
    Task StartBatchFileProcessDialogAsync(object? owner, string batchFile);
    Task<bool> StartBrowseDialogAsync(object? owner, BrowseArguments? args = null);
    Task<bool> StartCheckoutBranchAsync(object? owner, IReadOnlyList<ObjectId>? containObjectIds);
    Task<bool> StartCheckoutBranchAsync(object? owner, string branch = "", bool remote = false, IReadOnlyList<ObjectId>? containObjectIds = null);
    Task<bool> StartCheckoutRemoteBranchAsync(object? owner, string branch);
    Task<bool> StartCheckoutRevisionDialogAsync(object? owner, string? revision = null);
    Task<bool> StartCherryPickDialogAsync(object? owner = null, GitRevision? revision = null);
    Task<bool> StartCherryPickRevisionsDialogAsync(object? owner, IEnumerable<GitRevision> revisions);
    Task<bool> StartCleanupRepositoryDialogAsync(object? owner = null, string? path = null);
    Task<bool> StartCloneDialogAsync(object? owner, string url, EventHandler<GitModuleEventArgs> gitModuleChanged);
    Task<bool> StartCloneDialogAsync(object? owner, string? url = null, bool openedFromProtocolHandler = false, EventHandler<GitModuleEventArgs>? gitModuleChanged = null);
    Task StartCloneForkFromHosterAsync(object? owner, IRepositoryHostPlugin gitHoster, EventHandler<GitModuleEventArgs>? gitModuleChanged);
    Task<bool> StartCommandLineProcessDialogAsync(object? owner, IGitCommand command);
    Task<bool> StartCommandLineProcessDialogAsync(object? owner, string? command, ArgumentString arguments);
    Task<bool> StartCommitDialogAsync(object? owner, string? commitMessage = null, bool showOnlyWhenChanges = false);
    Task<bool> StartCompareRevisionsDialogAsync(object? owner = null);
    Task<bool> StartCreateBranchDialogAsync(object? owner = null, ObjectId objectId = default, string? newBranchNamePrefix = null);
    Task<bool> StartCreateBranchDialogAsync(object? owner, string? branch);
    Task StartCreatePullRequestAsync(object? owner);
    Task StartCreatePullRequestAsync(object? owner, IRepositoryHostPlugin gitHoster, string? chooseRemote = null, string? chooseBranch = null);
    Task<bool> StartCreateTagDialogAsync(object? owner = null, GitRevision? revision = null);
    Task<bool> StartDeleteBranchesDialogAsync(object? owner, IEnumerable<string> branches);
    Task<bool> StartDeleteBranchDialogAsync(object? owner, string branch);
    Task<bool> StartDeleteRemoteBranchDialogAsync(object? owner, string remoteBranch);
    Task<bool> StartDeleteTagDialogAsync(object? owner, string? tag);
    Task<bool> StartEditGitAttributesDialogAsync(object? owner = null);
    Task<bool> StartEditGitIgnoreDialogAsync(object? owner, bool localExcludes);
    Task<bool> StartFileEditorDialogAsync(object? owner, string? filename, bool showWarning = false, int? lineNumber = null);
    Task StartFileHistoryDialogAsync(object? owner, string fileName, GitRevision? revision = null, bool filterByRevision = false, bool showBlame = false);
    Task<bool> StartFixupCommitDialogAsync(object? owner, GitRevision revision);
    Task<bool> StartFormCommitDiffAsync(object? owner, ObjectId objectId);
    Task<bool> StartFormatPatchDialogAsync(object? owner = null);
    Task<bool> StartGeneralSettingsDialogAsync(object? owner);
    Task<bool> StartGitCommandProcessDialogAsync(object? owner, ArgumentString arguments);
    Task<bool> StartInitializeDialogAsync(object? owner = null, string? dir = null, EventHandler<GitModuleEventArgs>? gitModuleChanged = null);
    Task<bool> StartInteractiveRebaseAsync(object? owner, string onto);
    Task<bool> StartMailMapDialogAsync(object? owner = null);
    Task<bool> StartMergeBranchDialogAsync(object? owner, string? branch);
    Task<bool> StartPluginSettingsDialogAsync(object? owner);
    Task<bool> StartPullDialogAsync(object? owner = null, string? remoteBranch = null, string? remote = null, GitPullAction pullAction = GitPullAction.None);
    Task<bool> StartPullDialogAndPullImmediatelyAsync(object? owner = null, string? remoteBranch = null, string? remote = null, GitPullAction pullAction = GitPullAction.None);
    Task<DialogOutcome> StartPullDialogAndPullImmediatelyWithOutcomeAsync(object? owner = null, string? remoteBranch = null, string? remote = null, GitPullAction pullAction = GitPullAction.None);
    Task StartPullRequestsDialogAsync(object? owner, IRepositoryHostPlugin gitHoster);
    Task<bool> StartPushDialogAsync(object? owner, bool pushOnShow);
    Task<DialogOutcome> StartPushDialogWithOutcomeAsync(object? owner, bool pushOnShow, bool forceWithLease, string? branchName = null);
    Task<bool> StartRebaseAsync(object? owner, string onto);
    Task<bool> StartRebaseDialogAsync(object? owner, string? from, string? to, string? onto, bool interactive = false, bool startRebaseImmediately = true);
    Task<bool> StartRebaseDialogAsync(object? owner, string? onto);
    Task<bool> StartRebaseDialogWithAdvOptionsAsync(object? owner, string onto, string from = "");

    /// <summary>
    /// Opens the FormRemotes.
    /// </summary>
    /// <param name="preselectRemote">Makes the FormRemotes initially select the given remote.</param>
    /// <param name="preselectLocal">Makes the FormRemotes initially show the tab "Default push behavior" and select the given local.</param>
    Task<bool> StartRemotesDialogAsync(object? owner, string? preselectRemote = null, string? preselectLocal = null);
    Task<bool> StartRenameDialogAsync(object? owner, string branch);
    Task<bool> StartRepoSettingsDialogAsync(object? owner);
    Task<bool> StartResetChangesDialogAsync(object? owner, IReadOnlyCollection<GitItemStatus> workTreeFiles, bool onlyWorkTree);
    Task<bool> StartResetCurrentBranchDialogAsync(object? owner, string branch);
    Task<bool> StartResolveConflictsDialogAsync(object? owner = null, bool offerCommit = true);
    Task<bool> StartRevertCommitDialogAsync(object? owner, GitRevision revision);

    /// <summary>
    ///  Opens the settings dialog on the page of <paramref name="gitPlugin"/>.
    /// </summary>
    Task<bool> StartPluginSettingsDialogAsync(object? owner, IGitPlugin gitPlugin);

    Task<bool> StartSettingsDialogAsync(object? owner, SettingsPageReference? initialPage = null);

    /// <summary>
    ///  Opens the settings dialog on the page of type <paramref name="pageType"/>.
    /// </summary>
    Task<bool> StartSettingsPageDialogAsync(object? owner, Type pageType);

    Task<bool> StartSparseWorkingCopyDialogAsync(object? owner);
    Task<bool> StartSquashCommitDialogAsync(object? owner, GitRevision revision);
    Task<bool> StartStashDialogAsync(object? owner = null, bool manageStashes = true, string? initialStash = null);
    Task<bool> StartSubmodulesDialogAsync(object? owner);
    Task<bool> StartSyncSubmodulesDialogAsync(object? owner);
    Task<bool> StartTheContinueRebaseDialogAsync(object? owner);
    Task<bool> StartUpdateSubmoduleDialogAsync(object? owner, string submoduleLocalPath, string submoduleParentPath);
    Task<bool> StartUpdateSubmodulesDialogAsync(object? owner, string submoduleLocalPath = "");
    Task<bool> StartVerifyDatabaseDialogAsync(object? owner = null);
    Task<bool> StartViewPatchDialogAsync(object? owner, string? patchFile = null);
    Task<bool> StashApplyAsync(object? owner, string stashName);
    Task<bool> StashDropAsync(object? owner, string stashName);
    Task<bool> StashPopAsync(object? owner, string stashName = "");
    Task<bool> StashSaveAsync(object? owner, bool includeUntrackedFiles, bool keepIndex = false, string message = "", IReadOnlyList<string>? selectedFiles = null);
    Task<bool> StashStagedAsync(object? owner);
    Task UpdateSubmodulesAsync(object? owner);
    IGitUICommands WithGitModule(IGitModule module);
    IGitUICommands WithWorkingDirectory(string? workingDirectory);

    /// <summary>
    ///  Shows the create worktree dialog and optionally switches to the new worktree.
    /// </summary>
    /// <param name="owner">Owner window for dialogs.</param>
    /// <param name="mainWorktreePath">Path of the main worktree (used as the base directory).</param>
    /// <returns><see langword="true"/> if a worktree was created.</returns>
    Task<bool> WorktreeCreateAsync(object? owner, string mainWorktreePath);

    /// <summary>
    ///  Confirms with the user and removes a worktree by <c>git worktree remove</c>, or by deleting its directory
    ///  and running <c>git worktree prune</c> if git refuses.
    /// </summary>
    /// <param name="owner">Owner window for dialogs.</param>
    /// <param name="worktreePath">Absolute path of the worktree to delete.</param>
    /// <returns><see langword="true"/> if the user confirmed and the directory was successfully removed.</returns>
    Task<bool> WorktreeDeleteAsync(object? owner, string worktreePath);

    /// <summary>
    ///  Optionally confirms with the user, then switches the current browse window to the specified worktree.
    /// </summary>
    /// <param name="owner">Owner window for the confirmation dialog. Must be or have <see cref="IBrowseRepo"/> as the owning <c>FormBrowse</c>.</param>
    /// <param name="worktreePath">Absolute path of the worktree to switch to.</param>
    /// <returns><see langword="true"/> if the switch was performed.</returns>
    Task<bool> WorktreeSwitchAsync(object? owner, string worktreePath);
}
