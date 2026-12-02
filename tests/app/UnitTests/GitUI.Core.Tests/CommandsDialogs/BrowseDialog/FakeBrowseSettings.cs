using GitCommands;
using GitExtensions.Extensibility.Git;
using GitUI;
using GitUI.CommandsDialogs.BrowseDialog;

namespace GitUITests.CommandsDialogs.BrowseDialog;

/// <summary>Browse settings in memory, for tests.</summary>
public sealed class FakeBrowseSettings : IBrowseSettings
{
    public Dictionary<string, bool> ToolbarItems { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, SplitterState> Splitters { get; } = new(StringComparer.Ordinal);

    public CommitInfoPosition CommitInfoPosition { get; set; } = CommitInfoPosition.BelowList;

    public bool ShowSplitViewLayout { get; set; } = true;

    public bool OutputHistoryPanelVisible { get; set; }

    public GitPullAction DefaultPullAction { get; set; } = GitPullAction.Merge;

    public bool GetToolbarItemVisible(string key, bool defaultValue) => ToolbarItems.TryGetValue(key, out bool visible) ? visible : defaultValue;

    public void SetToolbarItemVisible(string key, bool visible, bool defaultValue)
    {
        if (visible == defaultValue)
        {
            ToolbarItems.Remove(key);
        }
        else
        {
            ToolbarItems[key] = visible;
        }
    }

    public SplitterState GetSplitter(string name) => Splitters.TryGetValue(name, out SplitterState? state) ? state : SplitterState.None;

    public void SetSplitter(string name, SplitterState state) => Splitters[name] = state;
}
