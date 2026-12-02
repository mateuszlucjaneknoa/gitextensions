using GitCommands;
using GitExtensions.Extensibility.Git;

namespace GitUI.CommandsDialogs.BrowseDialog;

/// <summary>The settings of the main window's frame: layout, toolbars and the default pull action.</summary>
public interface IBrowseSettings
{
    /// <summary>Gets or sets where the commit information is shown (<c>AppSettings.CommitInfoPosition</c>).</summary>
    CommitInfoPosition CommitInfoPosition { get; set; }

    /// <summary>Gets or sets whether the tabs are shown below the graph (<c>AppSettings.ShowSplitViewLayout</c>).</summary>
    bool ShowSplitViewLayout { get; set; }

    /// <summary>Gets whether the output history panel is shown (<c>AppSettings.OutputHistoryPanelVisible</c>).</summary>
    bool OutputHistoryPanelVisible { get; }

    /// <summary>Gets or sets the action of the Pull button (<c>AppSettings.DefaultPullAction</c>).</summary>
    GitPullAction DefaultPullAction { get; set; }

    /// <summary>Returns whether the toolbar item <paramref name="key"/> is shown (<c>formbrowse_toolbar_visibility_*</c>).</summary>
    bool GetToolbarItemVisible(string key, bool defaultValue);

    /// <summary>Stores whether the toolbar item <paramref name="key"/> is shown; the default is not stored.</summary>
    void SetToolbarItemVisible(string key, bool visible, bool defaultValue);

    /// <summary>Returns the stored state of the splitter <paramref name="name"/>.</summary>
    SplitterState GetSplitter(string name);

    /// <summary>Stores the state of the splitter <paramref name="name"/>.</summary>
    void SetSplitter(string name, SplitterState state);
}
