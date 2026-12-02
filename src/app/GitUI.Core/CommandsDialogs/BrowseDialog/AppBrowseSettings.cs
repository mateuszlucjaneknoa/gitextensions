using GitCommands;
using GitExtensions.Extensibility.Git;
using GitExtensions.Extensibility.Settings;

namespace GitUI.CommandsDialogs.BrowseDialog;

/// <summary>
///  The browse settings in the app's settings, under the keys the WinForms app used: <c>AppSettings</c> for the
///  layout and the pull action, <c>formbrowse_toolbar_visibility_*</c> for the toolbars, and the <c>FormBrowse</c>
///  path for the splitters (<c>MainSplitContainer_Distance</c>, …, as WinForms <c>SplitterManager</c>).
/// </summary>
public sealed class AppBrowseSettings : IBrowseSettings
{
    private const string ToolbarVisibilityPrefix = "formbrowse_toolbar_visibility_";
    private const string SplitterPath = "FormBrowse";
    private const string SizeSuffix = "_Size";
    private const string DistanceSuffix = "_Distance";
    private const string DpiSuffix = "_Dpi";
    private const string Panel1CollapsedSuffix = "_Panel1Collapsed";
    private const string Panel2CollapsedSuffix = "_Panel2Collapsed";

    private readonly SettingsSource _splitters = new AppSettingsPath(SplitterPath);

    /// <inheritdoc/>
    public CommitInfoPosition CommitInfoPosition
    {
        get => AppSettings.CommitInfoPosition.Value;
        set => AppSettings.CommitInfoPosition.Value = value;
    }

    /// <inheritdoc/>
    public bool ShowSplitViewLayout
    {
        get => AppSettings.ShowSplitViewLayout.Value;
        set => AppSettings.ShowSplitViewLayout.Value = value;
    }

    /// <inheritdoc/>
    public bool OutputHistoryPanelVisible => AppSettings.OutputHistoryPanelVisible.Value;

    /// <inheritdoc/>
    public GitPullAction DefaultPullAction
    {
        get => AppSettings.DefaultPullAction;
        set => AppSettings.DefaultPullAction = value;
    }

    /// <inheritdoc/>
    public bool GetToolbarItemVisible(string key, bool defaultValue) => AppSettings.GetBool(ToolbarVisibilityPrefix + key, defaultValue);

    /// <inheritdoc/>
    public void SetToolbarItemVisible(string key, bool visible, bool defaultValue)
        => AppSettings.SetBool(ToolbarVisibilityPrefix + key, visible == defaultValue ? null : visible);

    /// <inheritdoc/>
    public SplitterState GetSplitter(string name)
        => new(_splitters.GetInt(name + SizeSuffix), _splitters.GetInt(name + DistanceSuffix), _splitters.GetBool(name + Panel1CollapsedSuffix), _splitters.GetBool(name + Panel2CollapsedSuffix));

    /// <inheritdoc/>
    public void SetSplitter(string name, SplitterState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        _splitters.SetInt(name + DpiSuffix, SplitterLayout.StoredDpi);
        _splitters.SetInt(name + SizeSuffix, state.Size);
        _splitters.SetInt(name + DistanceSuffix, state.Distance);
        _splitters.SetBool(name + Panel1CollapsedSuffix, state.Panel1Collapsed);
        _splitters.SetBool(name + Panel2CollapsedSuffix, state.Panel2Collapsed);
    }
}
