namespace GitUI.AvaloniaTests.CommandsDialogs;

/// <summary>
///  The English.xlf ids of FormBrowse that the ported frame does not emit (yet), grouped by reason. They are copied
///  into the GE-012 dev notes and the pull request; a port that adds the part removes its ids here.
/// </summary>
public static class FormBrowseNotYetUsedIds
{
    /// <summary>Gets every id of the allow-list.</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        // Absent on Linux and macOS (§7.7, D8): PuTTY and the telemetry item.
        "PuTTYToolStripMenuItem.Text",
        "startAuthenticationAgentToolStripMenuItem.Text",
        "generateOrImportKeyToolStripMenuItem.Text",
        "tsmiTelemetryEnabled.Text",

        // Tabs WinForms adds at run time for features not ported (console: GE-011; build report: a plugin; output history).
        "_consoleTabCaption.Text",
        "_buildReportTabCaption.Text",
        "_outputHistoryTabCaption.Text",

        // Contents of the drop-downs and panels that are placeholders: working folder, submodules, Dashboard, left panel.
        "_configureWorkingDirMenu.Text",
        "_goToSuperProject.Text",
        "_noSubmodulesPresent.Text",
        "_superprojectModuleFormat.Text",
        "_topProjectModuleFormat.Text",
        "_updateCurrentSubmodule.Text",
        "_noWorkingFolderText.Text",
        "_repositorySearchPlaceholder.Text",
        "_loading.Text",
        "_toolTip.Text",
        "FilterToolTip.ToolTipTitle",

        // Messages and windows of commands that are not ported (undo last commit, delete index.lock, repository hosts, close all).
        "_undoLastCommitCaption.Text",
        "_undoLastCommitText.Text",
        "_indexLockCantDelete.Text",
        "_noReposHostFound.Text",
        "_noReposHostPluginLoaded.Text",
        "_closeAll.Text",

        // The file tree's and diff's "Copy paths" context menu, hosted by FormBrowse in WinForms (with the file tree port).
        "copyFullPathsCygwinToolStripMenuItem.Text",
        "copyFullPathsNativeToolStripMenuItem.Text",
        "copyFullPathsWslToolStripMenuItem.Text",
        "copyRelativePathsNativeToolStripMenuItem.Text",
        "copyRelativePathsPosixToolStripMenuItem.Text",
    ];
}
