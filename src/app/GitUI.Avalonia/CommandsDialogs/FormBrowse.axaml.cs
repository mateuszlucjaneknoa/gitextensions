using System.ComponentModel;
using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using GitCommands;
using GitExtensions.Extensibility.Git;
using GitExtensions.Extensibility.Translations;
using GitExtensions.Extensibility.Translations.Xliff;
using GitUI.Avalonia.Controls;
using GitUI.Avalonia.Hotkey;
using GitUI.Avalonia.Menus;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Translation;
using GitUI.CommandsDialogs;
using GitUI.CommandsDialogs.BrowseDialog;
using GitUI.UserControls;
using GitUI.UserControls.RevisionGrid;

namespace GitUI.Avalonia.CommandsDialogs;

/// <summary>
///  The main window (WinForms <c>FormBrowse</c>), bound to <see cref="FormBrowseViewModel"/>. The view adds what has
///  no binding: the menus filled in code (Navigate, View, Toolbars), the toolbar show/hide menus, hotkeys, tooltips
///  with shortcuts, the splitter layout, the window position, and the macOS global menu.
/// </summary>
[TranslationCategory(FormBrowseViewModel.Category)]
public partial class FormBrowse : Window
{
    /// <summary>The window's name in the stored window positions (WinForms: the form's type name).</summary>
    public const string PositionName = "FormBrowse";

    /// <summary>The text of a panel that is not ported yet. English: temporary, no translation key (D76).</summary>
    public const string PlaceholderFormat = "{0}: not ported yet";

    /// <summary>The accessible name of the left-panel placeholder (English, D76).</summary>
    public const string LeftPanelName = "Left panel";

    /// <summary>The accessible name of the revision-grid placeholder (English, D76).</summary>
    public const string RevisionGridName = "Revision grid";

    /// <summary>The name prefix of the hidden fetch/pull buttons (WinForms <c>FetchPullToolbarShortcutsPrefix</c>).</summary>
    public const string PullShortcutPrefix = FormBrowseViewModel.PullShortcutPrefix;

    /// <summary>The menu items that move to the macOS app menu (§7.2, D47).</summary>
    public static readonly IReadOnlySet<string> MovedToAppMenu = new HashSet<string>(StringComparer.Ordinal)
    {
        "aboutToolStripMenuItem", "settingsToolStripMenuItem", "exitToolStripMenuItem",
    };

    // The text box of an editable combo box (Simple theme).
    private const string EditableTextPart = "PART_EditableTextBox";

    private const string IconUriFormat = "avares://GitUI.Avalonia/Resources/Icons/{0}";
    private const double IconSize = 16;

    // The width WinForms gives the commit information beside the graph: 490 px plus a scroll bar.
    private const int CommitInfoSideWidth = 507;
    private const int SplitterWidth = 6;

    // How close to the working area a window's size must be to count as maximised (sanity I7).
    private const int MaximisedTolerance = 16;
    private const double MaximisedHeightShare = 0.85;

    private static readonly SplitterDefinition _mainSplitter = new(FormBrowseViewModel.MainSplitterName, FixedPanel.Panel1, Size: 923, Distance: 260, SplitterWidth, Panel1MinSize: 192);
    private static readonly SplitterDefinition _leftSplitter = new("LeftSplitContainer", FixedPanel.Panel2, Size: 480, Distance: 388, SplitterWidth: 7, Panel2Collapsed: true, Panel2MinSize: 0);
    private static readonly SplitterDefinition _rightSplitter = new("RightSplitContainer", FixedPanel.None, Size: 502, Distance: 209, SplitterWidth, Panel2MinSize: 0);
    private static readonly SplitterDefinition _revisionsRightSplitter = new("RevisionsSplitContainer", FixedPanel.Panel2, Size: 650, Distance: 650 - SplitterWidth - CommitInfoSideWidth, SplitterWidth);
    private static readonly SplitterDefinition _revisionsLeftSplitter = new("RevisionsSplitContainer", FixedPanel.Panel1, Size: 650, Distance: CommitInfoSideWidth, SplitterWidth);

    // The six hidden fetch/pull buttons WinForms inserts before Pull (InsertFetchPullShortcuts), with their hotkeys.
    private static readonly (string MenuItem, FormBrowseCommand? Hotkey)[] _pullShortcuts =
    [
        ("fetchToolStripMenuItem", FormBrowseCommand.QuickFetch),
        ("fetchAllToolStripMenuItem", null),
        ("fetchPruneAllToolStripMenuItem", null),
        ("mergeToolStripMenuItem", FormBrowseCommand.QuickPull),
        ("rebaseToolStripMenuItem1", null),
        ("pullToolStripMenuItem1", FormBrowseCommand.PullOrFetch),
    ];

    // The hotkeys that work on the Dashboard: those of the menus it shows (Start, Dashboard, Tools, Help), as WinForms
    // hid the repository menus and the toolbars there (GE-012-D1).
    private static readonly HashSet<Enum> _dashboardCommands =
    [
        FormBrowseCommand.OpenRepo, FormBrowseCommand.GitBash, FormBrowseCommand.GitGui, FormBrowseCommand.GitGitK, FormBrowseCommand.OpenSettings,
        FormBrowseMenuShortcut.Exit, FormBrowseMenuShortcut.GitCommandLog, FormBrowseMenuShortcut.Refresh,
    ];

    // Icons of the menu items, from the WinForms Designer (Images.resx names resolved to files).
    private static readonly Dictionary<string, string> _menuIcons = new(StringComparer.Ordinal)
    {
        ["closeToolStripMenuItem"] = "DashboardFolderGit.png",
        ["refreshToolStripMenuItem"] = "ReloadRevisions.png",
        ["refreshDashboardToolStripMenuItem"] = "ReloadRevisions.png",
        ["fileExplorerToolStripMenuItem"] = "BrowseFileExplorer.png",
        ["manageRemoteRepositoriesToolStripMenuItem1"] = "Remotes.png",
        ["manageSubmodulesToolStripMenuItem"] = "SubmodulesManage.png",
        ["updateAllSubmodulesToolStripMenuItem"] = "SubmodulesUpdate.png",
        ["synchronizeAllSubmodulesToolStripMenuItem"] = "SubmodulesSync.png",
        ["manageWorktreeToolStripMenuItem"] = "WorkTree.png",
        ["editgitignoreToolStripMenuItem1"] = "EditGitIgnore.png",
        ["gitMaintenanceToolStripMenuItem"] = "Maintenance.png",
        ["compressGitDatabaseToolStripMenuItem"] = "CompressGitDatabase.png",
        ["recoverLostObjectsToolStripMenuItem"] = "RecoverLostObjects.png",
        ["deleteIndexLockToolStripMenuItem"] = "DeleteIndexLock.png",
        ["editLocalGitConfigToolStripMenuItem"] = "EditGitConfig.png",
        ["repoSettingsToolStripMenuItem"] = "Settings.png",
        ["commitToolStripMenuItem"] = "RepoStateClean.png",
        ["undoLastCommitToolStripMenuItem"] = "ResetFileTo.png",
        ["pullToolStripMenuItem"] = "Pull.png",
        ["pushToolStripMenuItem"] = "Push.png",
        ["stashToolStripMenuItem"] = "stash.png",
        ["resetToolStripMenuItem"] = "ResetWorkingDirChanges.png",
        ["cleanupToolStripMenuItem"] = "CleanupRepo.png",
        ["branchToolStripMenuItem"] = "BranchCreate.png",
        ["deleteBranchToolStripMenuItem"] = "BranchDelete.png",
        ["checkoutBranchToolStripMenuItem"] = "BranchCheckout.png",
        ["mergeBranchToolStripMenuItem"] = "Merge.png",
        ["rebaseToolStripMenuItem"] = "Rebase.png",
        ["runMergetoolToolStripMenuItem"] = "Unmerged.png",
        ["tagToolStripMenuItem"] = "TagCreate.png",
        ["deleteTagToolStripMenuItem"] = "TagDelete.png",
        ["cherryPickToolStripMenuItem"] = "CherryPick.png",
        ["archiveToolStripMenuItem"] = "ArchiveRevision.png",
        ["checkoutToolStripMenuItem"] = "checkout.png",
        ["bisectToolStripMenuItem"] = "Bisect.png",
        ["toolStripMenuItemReflog"] = "Book.png",
        ["formatPatchToolStripMenuItem"] = "PatchFormat.png",
        ["applyPatchToolStripMenuItem"] = "PatchApply.png",
        ["patchToolStripMenuItem"] = "PatchView.png",
        ["pluginSettingsToolStripMenuItem"] = "Settings.png",
        ["initNewRepositoryToolStripMenuItem"] = "RepoCreate.png",
        ["openToolStripMenuItem"] = "RepoOpen.png",
        ["tsmiFavouriteRepositories"] = "star.png",
        ["tsmiRecentRepositories"] = "RecentRepositories.png",
        ["cloneToolStripMenuItem"] = "CloneRepoGit.png",
        ["gitBashToolStripMenuItem"] = "GitForWindows.png",
        ["gitGUIToolStripMenuItem"] = "GitGui.png",
        ["kGitToolStripMenuItem"] = "Gitk.png",
        ["gitcommandLogToolStripMenuItem"] = "GitCommandLog.png",
        ["settingsToolStripMenuItem"] = "Settings.png",
        ["userManualToolStripMenuItem"] = "GotoManual.png",
        ["changelogToolStripMenuItem"] = "Changelog.png",
        ["translateToolStripMenuItem"] = "Translate.png",
        ["donateToolStripMenuItem"] = "DollarSign.png",
        ["reportAnIssueToolStripMenuItem"] = "BugReport.png",
        ["checkForUpdatesToolStripMenuItem"] = "CheckForUpdates.png",
        ["aboutToolStripMenuItem"] = "information.png",
        ["commitInfoBelowMenuItem"] = "LayoutFooterTab.png",
        ["commitInfoLeftwardMenuItem"] = "LayoutSidebarTopLeft.png",
        ["commitInfoRightwardMenuItem"] = "LayoutSidebarTopRight.png",
        ["mergeToolStripMenuItem"] = "PullMerge.png",
        ["rebaseToolStripMenuItem1"] = "PullRebase.png",
        ["fetchToolStripMenuItem"] = "PullFetch.png",
        ["pullToolStripMenuItem1"] = "Pull.png",
        ["fetchAllToolStripMenuItem"] = "PullFetchAll.png",
        ["fetchPruneAllToolStripMenuItem"] = "PullFetchPruneAll.png",
        ["tsmiShowBranchesAll"] = "BranchLocal.png",
        ["tsmiShowBranchesCurrent"] = "BranchFilter.png",
        ["tsmiShowBranchesFiltered"] = "BranchFilter.png",
    };

    // The pull action of each item of Pull's drop-down (WinForms: the items' Tag).
    private static readonly (string MenuItem, GitPullAction Action)[] _pullActions =
    [
        ("pullToolStripMenuItem1", GitPullAction.None),
        ("mergeToolStripMenuItem", GitPullAction.Merge),
        ("rebaseToolStripMenuItem1", GitPullAction.Rebase),
        ("fetchToolStripMenuItem", GitPullAction.Fetch),
        ("fetchAllToolStripMenuItem", GitPullAction.FetchAll),
        ("fetchPruneAllToolStripMenuItem", GitPullAction.FetchPruneAll),
    ];

    private readonly DesktopEnvironment _environment;
    private readonly HotkeyDispatcher _hotkeys;
    private readonly Dictionary<Control, string> _baseToolTips = [];
    private readonly List<Control> _pullShortcutButtons = [];

    // The last lengths each splitter had while both its sides showed: a side shown again gets them back.
    private readonly Dictionary<string, SplitterState> _session = new(StringComparer.Ordinal);
    private FormBrowseViewModel? _viewModel;
    private string? _defaultTitle;
    private WindowPositionStore? _positionStore;
    private System.Drawing.Rectangle? _normalBounds;
    private System.Drawing.Rectangle? _previousNormalBounds;

    /// <summary>Initializes a new instance of the <see cref="FormBrowse"/> class.</summary>
    public FormBrowse()
        : this(DesktopEnvironment.Current)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FormBrowse"/> class for <paramref name="environment"/>.</summary>
    public FormBrowse(DesktopEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        _environment = environment;
        GestureText.InstallForMenus(environment);
        InitializeComponent();

        // macOS: the menu is the global menu bar (D21); see ExportMacOSMenu.
        mainMenuStrip.IsVisible = !environment.IsMacOS;

        // In menu mode or in a toolbar, the cycle's Ctrl+Tab wins over the FocusNextTab hotkey.
        MenuToolbarCycle cycle = new(this, environment.IsMacOS ? null : mainMenuStrip);
        _hotkeys = new HotkeyDispatcher(this, environment) { LeavesTabKey = cycle.Takes };

        foreach ((string name, string file) in _menuIcons)
        {
            if (FindMenuItem(name) is { } item)
            {
                item.Icon = Icon16(file);
            }
        }

        dashboardPlaceholder.Child = new TextBlock { Text = string.Format(PlaceholderFormat, "Dashboard"), Classes = { "placeholder" }, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(12) };
        SetPlaceholder(repoObjectsTree, LeftPanelName);
        SetPlaceholder(RevisionGrid, RevisionGridName);

        // The focusable placeholders are named and typed until their ports (GE-012-D13; English, D76).
        AutomationProperties.SetName(repoObjectsTree, LeftPanelName);
        AutomationProperties.SetControlTypeOverride(repoObjectsTree, AutomationControlType.Tree);
        AutomationProperties.SetName(RevisionGrid, RevisionGridName);
        AutomationProperties.SetControlTypeOverride(RevisionGrid, AutomationControlType.DataGrid);
        SetPlaceholder(revisionDiff, "Diff");
        SetPlaceholder(fileTree, "File tree");
        SetPlaceholder(revisionGpgInfo1, "GPG");
        RevisionInfo = new Border { Child = PlaceholderText("Commit info") };

        // A fixed side keeps the other side's minimum whenever the space changes: resize, maximise, restore, a moved
        // outer splitter (WinForms SplitContainer, GE-012-D5).
        MainSplitContainer.SizeChanged += (_, _) => ClampSplitters();
        LeftSplitContainer.SizeChanged += (_, _) => ClampSplitters();
        RevisionsSplitContainer.SizeChanged += (_, _) => ClampSplitters();

        PositionChanged += (_, _) => RememberNormalBounds();
        SizeChanged += (_, _) => RememberNormalBounds();
    }

    /// <summary>Gets the hotkey dispatcher of the window.</summary>
    public HotkeyDispatcher Hotkeys => _hotkeys;

    /// <summary>Gets the macOS global menu, once exported.</summary>
    public NativeMenu? MacOSMenu { get; private set; }

    /// <summary>Gets the commit information panel (WinForms <c>RevisionInfo</c>), placed per the commit-info position.</summary>
    public Control RevisionInfo { get; }

    /// <summary>
    ///  Translates the window and its view model, including the Navigate and View items of the revision grid's category
    ///  (sanity S13), before the view model is bound.
    /// </summary>
    public static void Localize(FormBrowse view, FormBrowseViewModel viewModel, ViewLocalizer localizer)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(localizer);
        localizer.Translate(view, viewModel);
        localizer.TranslateItems(RevisionGridMenuCommands.Category, viewModel.RevisionGridMenus.TranslatableItems());
        localizer.TranslateItems(FilterToolBarTexts.Category, TranslationUtil.GetObjFields(viewModel.FilterTexts, objName: null));
    }

    /// <summary>Restores the stored position, size and state (J1, J2); <paramref name="store"/> also receives them on close.</summary>
    public void RestorePosition(WindowPositionStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        _positionStore = store;
        if (store.Get(PositionName) is not { } position || position.Rect.Width <= 0 || position.Rect.Height <= 0)
        {
            return;
        }

        double scaling = (double)position.DeviceDpi / WindowPosition.DefaultDpi;
        Width = position.Rect.Width / scaling;
        Height = position.Rect.Height / scaling;
        IEnumerable<System.Drawing.Rectangle> workingAreas = Screens.All.Select(screen => new System.Drawing.Rectangle(screen.WorkingArea.X, screen.WorkingArea.Y, screen.WorkingArea.Width, screen.WorkingArea.Height));
        if (WindowPlacement.FitWindowOnScreen(position.Rect, workingAreas) is { } location)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Position = new PixelPoint(location.X, location.Y);
        }
        else
        {
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        _normalBounds = position.Rect;
        if (position.State == WindowPositionState.Maximized)
        {
            WindowState = WindowState.Maximized;
        }
    }

    /// <summary>Returns the menu item (of the menu bar or a toolbar drop-down) named <paramref name="name"/>.</summary>
    public MenuItem? FindMenuItem(string name) => this.FindControl<MenuItem>(name) ?? FindFlyoutItem(name);

    /// <summary>Returns the stored state of every splitter as the window would save it now.</summary>
    public IReadOnlyDictionary<string, SplitterState> CaptureSplitters()
    {
        Dictionary<string, SplitterState> states = new(StringComparer.Ordinal);
        if (_viewModel is null || !MainSplitContainer.IsVisible)
        {
            return states;
        }

        FormBrowseViewModel viewModel = _viewModel;
        states[_mainSplitter.Name] = Capture(_mainSplitter, MainSplitContainer.ColumnDefinitions, !_viewModel.IsLeftPanelVisible, panel2Collapsed: false);
        states[_leftSplitter.Name] = Capture(_leftSplitter, LeftSplitContainer.RowDefinitions, panel1Collapsed: false, !viewModel.IsOutputHistoryVisible);
        states[_rightSplitter.Name] = Capture(_rightSplitter, RightSplitContainer.RowDefinitions, panel1Collapsed: false, !_viewModel.ShowSplitViewLayout);
        if (!_viewModel.IsCommitInfoBelow)
        {
            states[_revisionsRightSplitter.Name] = Capture(RevisionsSplitter(), RevisionsSplitContainer.ColumnDefinitions, panel1Collapsed: false, panel2Collapsed: false);
        }

        return states;

        // A hidden side has no length: the stored lengths stay, only the collapsed state changes.
        SplitterState Capture(SplitterDefinition definition, IReadOnlyList<DefinitionBase> definitions, bool panel1Collapsed, bool panel2Collapsed)
        {
            double first = Actual(definitions[0]);
            double second = Actual(definitions[2]);
            return panel1Collapsed || panel2Collapsed || first <= 0 || second <= 0
                ? Last(definition.Name, viewModel) with { Panel1Collapsed = panel1Collapsed, Panel2Collapsed = panel2Collapsed }
                : SplitterLayout.Capture(definition, first, second, panel1Collapsed, panel2Collapsed);
        }

        static double Actual(DefinitionBase definition) => definition switch
        {
            ColumnDefinition column => column.ActualWidth,
            RowDefinition row => row.ActualHeight,
            _ => 0,
        };
    }

    /// <inheritdoc/>
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_viewModel is null && DataContext is FormBrowseViewModel viewModel)
        {
            Bind(viewModel);
        }
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        // F10 focuses the menu bar on Linux and Windows (R7, GE-012-UX7); macOS has no in-window menu bar.
        if (!e.Handled && e.Key == Key.F10 && e.KeyModifiers == KeyModifiers.None && mainMenuStrip.IsVisible)
        {
            mainMenuStrip.Open();
            mainMenuStrip.Items.OfType<MenuItem>().FirstOrDefault(item => item.IsVisible)?.Focus(NavigationMethod.Directional);
            e.Handled = true;
        }
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        // A window manager may report the maximised size before the state change (X11): that size is not the normal one
        // (sanity I7), so the bounds from before it stay.
        if (change.Property == WindowStateProperty && WindowState == WindowState.Maximized
            && _previousNormalBounds is { } previous && _normalBounds is { } remembered && FillsTheScreen(remembered))
        {
            _normalBounds = previous;
        }
    }

    /// <inheritdoc/>
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        UpdateLayout();
        ClampSplitters();

        // The revision grid has the focus on open, as in WinForms (G2).
        if (_viewModel?.HasRepository == true)
        {
            RevisionGrid.Focus();
        }
    }

    /// <inheritdoc/>
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        if (e.Cancel || _viewModel is null)
        {
            return;
        }

        _viewModel.SaveSplitters(CaptureSplitters());

        if (_positionStore is not null && _normalBounds is { } bounds)
        {
            int dpi = (int)Math.Round(WindowPosition.DefaultDpi * RenderScaling);
            WindowPositionState state = WindowState == WindowState.Maximized ? WindowPositionState.Maximized : WindowPositionState.Normal;
            _positionStore.Save(new WindowPosition(bounds, dpi, state, PositionName));
        }
    }

    private static Image Icon16(string file)
        => new() { Source = new Bitmap(AssetLoader.Open(new Uri(string.Format(IconUriFormat, file)))), Width = IconSize, Height = IconSize };

    private static TextBlock PlaceholderText(string what)
        => new() { Text = string.Format(PlaceholderFormat, what), Classes = { "placeholder" } };

    private static void SetPlaceholder(Border border, string what) => border.Child = PlaceholderText(what);

    private static string PlainText(object? header)
        => header is string text ? AccessKeyText.StripWinForms(AccessKeyText.ToWinForms(text)) : string.Empty;

    private static GridLength ToGridLength(PanelLength length)
        => new(Math.Max(0, length.Value), length.IsStar ? GridUnitType.Star : GridUnitType.Pixel);

    // Menu items of toolbar drop-downs are not in the logical tree until they open: their generated fields hold them.
    private MenuItem? FindFlyoutItem(string name) => NamedMenuItems().FirstOrDefault(item => item.Name == name);

    private IEnumerable<MenuItem> NamedMenuItems()
        => typeof(FormBrowse).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            .Select(field => field.GetValue(this))
            .OfType<MenuItem>();

    private void Bind(FormBrowseViewModel viewModel)
    {
        _viewModel = viewModel;
        _defaultTitle = Title;

        BindMenus(viewModel);
        SetUpToolbars(viewModel);
        SetUpHotkeys(viewModel);
        fileExplorerToolStripMenuItem.Command = viewModel.OpenRepositoryFolderCommand;
        toolStripFileExplorer.Command = viewModel.OpenRepositoryFolderCommand;
        WireNotPorted(viewModel);
        ApplyLayout(viewModel, restore: true);
        ApplyTitle();
        ApplyPullAction();

        viewModel.PropertyChanged += OnViewModelPropertyChanged;

        if (_environment.IsMacOS)
        {
            ExportMacOSMenu();
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_viewModel is null)
        {
            return;
        }

        switch (e.PropertyName)
        {
            case nameof(FormBrowseViewModel.Title):
                ApplyTitle();
                break;
            case nameof(FormBrowseViewModel.CommitInfoPosition):
            case nameof(FormBrowseViewModel.IsLeftPanelVisible):
            case nameof(FormBrowseViewModel.ShowSplitViewLayout):
                ApplyLayout(_viewModel, restore: false);
                break;
            case nameof(FormBrowseViewModel.DefaultPullAction):
                ApplyPullAction();
                break;
        }
    }

    private void ApplyTitle() => Title = _viewModel?.Title ?? _defaultTitle;

    private void BindMenus(FormBrowseViewModel viewModel)
    {
        // The Dashboard shows Start, Dashboard, Tools and Help and no toolbars (WinForms InternalInitialize/ShowDashboard).
        dashboardToolStripMenuItem.Bind(IsVisibleProperty, new Binding(nameof(FormBrowseViewModel.IsDashboard)));
        repositoryToolStripMenuItem.Bind(IsVisibleProperty, new Binding(nameof(FormBrowseViewModel.HasRepository)));
        commandsToolStripMenuItem.Bind(IsVisibleProperty, new Binding(nameof(FormBrowseViewModel.HasRepository)));
        pluginsToolStripMenuItem.Bind(IsVisibleProperty, new Binding(nameof(FormBrowseViewModel.HasRepository)));
        toolPanel.Bind(IsVisibleProperty, new Binding(nameof(FormBrowseViewModel.HasRepository)));

        // The recent and favourite lists are filled at run time; their Designer placeholders "..." do nothing (GE-012-D3).
        toolStripMenuItem2.IsEnabled = false;
        toolStripMenuItem4.IsEnabled = false;
        navigateToolStripMenuItem.Bind(IsVisibleProperty, new Binding(nameof(FormBrowseViewModel.HasRepository)));
        viewToolStripMenuItem.Bind(IsVisibleProperty, new Binding(nameof(FormBrowseViewModel.HasRepository)));
        _repositoryHostsToolStripMenuItem.Bind(IsVisibleProperty, new Binding(nameof(FormBrowseViewModel.HasRepositoryHost)));

        aboutToolStripMenuItem.Command = viewModel.ShowAboutCommand;
        exitToolStripMenuItem.Command = viewModel.ExitCommand;
        closeToolStripMenuItem.Command = viewModel.CloseRepositoryCommand;
        commitInfoBelowMenuItem.Command = new RelayCommand(() => viewModel.SetCommitInfoPositionCommand.Execute(CommitInfoPosition.BelowList));
        commitInfoLeftwardMenuItem.Command = new RelayCommand(() => viewModel.SetCommitInfoPositionCommand.Execute(CommitInfoPosition.LeftwardFromList));
        commitInfoRightwardMenuItem.Command = new RelayCommand(() => viewModel.SetCommitInfoPositionCommand.Execute(CommitInfoPosition.RightwardFromList));

        // Navigate and View: the revision grid's items (FormBrowseMenus.InsertRevisionGridMainMenuItems).
        foreach (MenuCommandItem item in viewModel.RevisionGridMenus.Navigate)
        {
            navigateToolStripMenuItem.Items.Add(CreateItem(item));
        }

        int index = 0;
        foreach (MenuCommandItem item in viewModel.RevisionGridMenus.View)
        {
            viewToolStripMenuItem.Items.Insert(index++, CreateItem(item));
        }

        viewToolStripMenuItem.Items.Insert(index, new Separator());

        // Gestures shown by the menu bar; the dispatcher runs them (or the macOS native menu, S5).
        foreach ((string name, Enum command) in FormBrowseHotkeys.MenuItemCommands)
        {
            if (FindMenuItem(name) is { } menuItem)
            {
                menuItem.InputGesture = FormBrowseHotkeys.Get(command).Resolve(_environment);
            }
        }

        object CreateItem(MenuCommandItem item)
        {
            if (item.Kind == MenuCommandKind.Separator)
            {
                return new Separator();
            }

            // No Name: the main window's translation must not collect these (they are the revision grid's keys).
            MenuItem menuItem = new()
            {
                Header = AccessKeyText.ForDisplay(item.Text, _environment.ShowsAccessKeys),
                Tag = item.Name,
                IsEnabled = item.Kind != MenuCommandKind.Header,
                ToggleType = item.IsCheckable ? MenuItemToggleType.CheckBox : MenuItemToggleType.None,
                InputGesture = item.Hotkey is { } hotkey ? RevisionGridHotkeys.Find(hotkey)?.Resolve(_environment) : null,
            };
            menuItem.SetValue(global::Avalonia.Automation.AutomationProperties.AutomationIdProperty, item.Name);
            if (item.ToolTipText is { } tip)
            {
                ToolTip.SetTip(menuItem, tip);
            }

            if (item.Icon is { } icon)
            {
                menuItem.Icon = Icon16(icon);
            }

            if (item.Kind == MenuCommandKind.Item)
            {
                menuItem.Command = new RelayCommand(() => viewModel.NotPortedCommand.Execute(PlainText(menuItem.Header)));
            }

            return menuItem;
        }
    }

    private void SetUpToolbars(FormBrowseViewModel viewModel)
    {
        // The hidden fetch/pull buttons, created after translation from the translated menu items (as WinForms did).
        int pullIndex = ToolStripMain.Children.IndexOf(toolStripButtonPull);
        foreach ((string menuItemName, FormBrowseCommand? hotkey) in _pullShortcuts)
        {
            MenuItem source = FindMenuItem(menuItemName)!;
            string text = PlainText(source.Header);
            Button button = new()
            {
                Classes = { "tool" },
                Tag = PullShortcutPrefix + menuItemName,
                Content = _menuIcons.TryGetValue(menuItemName, out string? icon) ? Icon16(icon) : null,
                Command = new RelayCommand(() => source.Command?.Execute(source.CommandParameter)),
            };
            button.SetValue(global::Avalonia.Automation.AutomationProperties.AutomationIdProperty, PullShortcutPrefix + menuItemName);
            _baseToolTips[button] = text;
            ToolTip.SetTip(button, GestureText.WithShortcut(text, hotkey is { } command ? FormBrowseHotkeys.Get(command).Resolve(_environment) : null, _environment));
            ToolStripMain.Children.Insert(pullIndex++, button);
            _pullShortcutButtons.Add(button);
        }

        // The tooltips as WinForms shows them: the item's tooltip, or its text (AutoToolTip), then the shortcut.
        foreach (ToolStrip toolStrip in ToolStrips())
        {
            foreach (Control item in toolStrip.Children)
            {
                if (!_baseToolTips.ContainsKey(item) && ToolTipTextOf(item) is { } tip)
                {
                    _baseToolTips[item] = tip;
                }
            }
        }

        SetToolTip(toggleLeftPanel, FormBrowseCommand.ToggleLeftPanel);
        SetToolTip(toolStripButtonCommit, FormBrowseCommand.Commit);
        SetToolTip(EditSettings, FormBrowseCommand.OpenSettings);
        SetToolTip(branchSelect, FormBrowseCommand.CheckoutBranch);
        SetToolTip(toolStripFileExplorer, FormBrowseMenuShortcut.FileExplorer);
        SetToolTip(RefreshButton, FormBrowseMenuShortcut.Refresh);
        SetToolTip(userShell, FormBrowseCommand.GitBash);
        SetToolTip(toolStripButtonPush, command: null);

        // Set in code by WinForms FilterToolBar (RefreshRevisionGridShortcutKeys, RefreshBrowseDialogShortcutKeys,
        // GE-012-UX3); the first-parent tooltip shows the "current branch only" key, as WinForms does.
        _baseToolTips[tsbShowReflog] = viewModel.FilterTexts.ShowReflogTooltip;
        _baseToolTips[tsmiShowOnlyFirstParent] = viewModel.FilterTexts.ShowOnlyFirstParent;
        ToolTip.SetTip(tsbShowReflog, GestureText.WithShortcut(viewModel.FilterTexts.ShowReflogTooltip, RevisionGridHotkeys.Find(RevisionGridCommand.ShowReflogReferences)?.Resolve(_environment), _environment));
        ToolTip.SetTip(tsmiShowOnlyFirstParent, GestureText.WithShortcut(viewModel.FilterTexts.ShowOnlyFirstParent, RevisionGridHotkeys.Find(RevisionGridCommand.ShowCurrentBranchOnly)?.Resolve(_environment), _environment));
        SetToolTip(tslblRevisionFilter, FormBrowseCommand.FocusFilter);
        tsmiShowBranchesAll.InputGesture = RevisionGridHotkeys.Find(RevisionGridCommand.ShowAllBranches)?.Resolve(_environment);
        tsmiShowBranchesCurrent.InputGesture = RevisionGridHotkeys.Find(RevisionGridCommand.ShowCurrentBranchOnly)?.Resolve(_environment);
        tsmiShowBranchesFiltered.InputGesture = RevisionGridHotkeys.Find(RevisionGridCommand.ShowFilteredBranches)?.Resolve(_environment);
        SetToolTip(tsddbtnBranchFilter, command: null);
        SetToolTip(tsddbtnRevisionFilter, command: null);

        // Visibility of each item, as stored (formbrowse_toolbar_visibility_*); the fetch/pull buttons are hidden by default.
        foreach (ToolStrip toolStrip in ToolStrips())
        {
            foreach (Control item in toolStrip.Children)
            {
                if (ToolbarKey(item) is { } key)
                {
                    item.IsVisible = viewModel.IsToolbarItemVisible(key);
                }
            }

            AdaptSeparators(toolStrip);
        }

        workingDirText.Text = viewModel.Repository is { } repository ? Path.GetFileName(repository.WorkingDirectory) : string.Empty;
        SetAccessibleNames();

        // Pull's "Set default Pull button action" submenu (FillNextPullActionAsDefaultToolStripMenuItems).
        foreach ((string menuItemName, GitPullAction action) in _pullActions)
        {
            MenuItem source = FindMenuItem(menuItemName)!;
            MenuItem item = new()
            {
                Header = source.Header,
                Icon = _menuIcons.TryGetValue(menuItemName, out string? icon) ? Icon16(icon) : null,
                Tag = action,
                ToggleType = MenuItemToggleType.CheckBox,
                StaysOpenOnClick = true,
                Command = viewModel.SetDefaultPullActionCommand,
                CommandParameter = action,
            };
            setDefaultPullButtonActionToolStripMenuItem.Items.Add(item);
        }

        toolStripButtonPull.Click += (_, _) => viewModel.NotPortedCommand.Execute(_baseToolTips.GetValueOrDefault(toolStripButtonPull));

        // View → Toolbars and the toolbar area's context menu (FormBrowseMenus.CreateToolbarsMenus).
        FillToolbarsMenu(toolbarsMenuItem.Items, viewModel);
        ContextMenu contextMenu = new();
        FillToolbarsMenu(contextMenu.Items, viewModel);
        toolPanel.ContextMenu = contextMenu;

        void SetToolTip(Control control, Enum? command)
        {
            string text = _baseToolTips.GetValueOrDefault(control) ?? string.Empty;
            ToolTip.SetTip(control, GestureText.WithShortcut(text, command is null ? null : FormBrowseHotkeys.Get(command).Resolve(_environment), _environment));
        }
    }

    // R1: every toolbar item is named by its WinForms text or tooltip without the shortcut; R3: an input by its label
    // without the access key and colon (GE-012-UX2).
    private void SetAccessibleNames()
    {
        foreach (ToolStrip toolStrip in ToolStrips())
        {
            foreach (Control item in toolStrip.Children)
            {
                if (item is not (Separator or Label or ComboBox) && string.IsNullOrEmpty(AutomationProperties.GetName(item))
                    && (_baseToolTips.GetValueOrDefault(item) is { Length: > 0 } tip ? tip : TextOf(item)) is { Length: > 0 } name)
                {
                    AutomationProperties.SetName(item, name);
                }
            }
        }

        foreach (Label label in new[] { toolStripLabel1, tslblRevisionFilter })
        {
            if (label.Target is ComboBox input && label.Content is string text)
            {
                string name = PlainText(text).TrimEnd(':');
                AutomationProperties.SetName(input, name);

                // Name what gets the focus: an editable combo box focuses its inner text box (GE-012-D7).
                foreach (TextBox editor in input.GetVisualDescendants().OfType<TextBox>())
                {
                    Name(editor);
                }

                input.TemplateApplied += (_, e) =>
                {
                    if (e.NameScope.Find<TextBox>(EditableTextPart) is { } editor)
                    {
                        Name(editor);
                    }
                };

                void Name(TextBox editor)
                {
                    AutomationProperties.SetName(editor, name);
                    AutomationProperties.SetLabeledBy(editor, label);
                }
            }
        }
    }

    // The text of an image-and-text item (the working folder: the repository's name).
    private static string? TextOf(Control item)
        => item is ContentControl { Content: Panel panel } && panel.Children.OfType<TextBlock>().FirstOrDefault() is { Text: { Length: > 0 } text } ? PlainText(text) : null;

    private void FillToolbarsMenu(ItemCollection items, FormBrowseViewModel viewModel)
    {
        foreach (ToolStrip toolStrip in ToolStrips())
        {
            MenuItem toolbarItem = new()
            {
                Header = toolStrip.Text,
                Tag = toolStrip,
                ToggleType = MenuItemToggleType.CheckBox,
                IsChecked = toolStrip.IsVisible,
            };
            toolbarItem.Command = new RelayCommand(() => toolStrip.IsVisible = !toolStrip.IsVisible);
            toolStrip.PropertyChanged += (_, e) =>
            {
                if (e.Property == IsVisibleProperty)
                {
                    toolbarItem.IsChecked = toolStrip.IsVisible;
                }
            };

            foreach (Control item in toolStrip.Children)
            {
                if (item is Separator)
                {
                    toolbarItem.Items.Add(new Separator());
                    continue;
                }

                MenuItem itemToggle = new()
                {
                    Header = _baseToolTips.GetValueOrDefault(item) ?? string.Empty,
                    Tag = item,
                    ToggleType = MenuItemToggleType.CheckBox,
                    IsChecked = item.IsVisible,
                    StaysOpenOnClick = true,
                    Icon = ImageOf(item) is { } image ? new Image { Source = image, Width = IconSize, Height = IconSize } : null,
                };

                // Behaviour through Command, never Click: the macOS global menu runs only commands (sanity I4).
                itemToggle.Command = new RelayCommand(() =>
                {
                    item.IsVisible = !item.IsVisible;
                    if (ToolbarKey(item) is { } key)
                    {
                        viewModel.SetToolbarItemVisible(key, item.IsVisible);
                    }

                    AdaptSeparators(toolStrip);
                });
                item.PropertyChanged += (_, e) =>
                {
                    if (e.Property == IsVisibleProperty)
                    {
                        itemToggle.IsChecked = item.IsVisible;
                    }
                };
                toolbarItem.Items.Add(itemToggle);
            }

            items.Add(toolbarItem);
        }
    }

    private IEnumerable<ToolStrip> ToolStrips() => [ToolStripMain, ToolStripFilters, ToolStripScripts];

    private static string? ToolbarKey(Control item) => item.Tag as string ?? (string.IsNullOrEmpty(item.Name) ? null : item.Name);

    private static string? ToolTipTextOf(Control item)
    {
        if (ToolTip.GetTip(item) is string tip)
        {
            return tip;
        }

        // WinForms AutoToolTip: the item's text without the access key.
        return item switch
        {
            ContentControl { Content: Panel panel } => panel.Children.OfType<TextBlock>().FirstOrDefault() is { Text: { } text } ? PlainText(text) : null,
            ContentControl { Content: string text } => PlainText(text),
            _ => null,
        };
    }

    private static IImage? ImageOf(Control item) => item switch
    {
        ContentControl { Content: Image image } => image.Source,
        ContentControl { Content: Panel panel } => panel.Children.OfType<Image>().FirstOrDefault()?.Source,
        _ => null,
    };

    // A separator shows only between visible items (FormBrowseMenus.AdaptSeparatorsVisibility).
    private static void AdaptSeparators(ToolStrip toolStrip)
    {
        bool hideNext = true;
        foreach (Control item in toolStrip.Children)
        {
            if (item is Separator separator)
            {
                separator.IsVisible = !hideNext;
                hideNext = true;
            }
            else
            {
                hideNext &= !item.IsVisible;
            }
        }

        hideNext = true;
        foreach (Control item in Enumerable.Reverse(toolStrip.Children))
        {
            if (item is Separator separator)
            {
                if (!separator.IsVisible)
                {
                    continue;
                }

                separator.IsVisible = !hideNext;
                hideNext = true;
            }
            else
            {
                hideNext &= !item.IsVisible;
            }
        }
    }

    private void ApplyPullAction()
    {
        if (_viewModel is null)
        {
            return;
        }

        GitPullAction action = _viewModel.DefaultPullAction;
        string menuItemName = _pullActions.FirstOrDefault(pull => pull.Action == action).MenuItem ?? "pullToolStripMenuItem1";
        toolStripButtonPullImage.Source = new Bitmap(AssetLoader.Open(new Uri(string.Format(IconUriFormat, _menuIcons[menuItemName]))));
        _baseToolTips[toolStripButtonPull] = _viewModel.PullToolTip;
        ToolTip.SetTip(toolStripButtonPull, GestureText.WithShortcut(_viewModel.PullToolTip, FormBrowseHotkeys.Get(FormBrowseCommand.QuickPullOrFetch).Resolve(_environment), _environment));
        foreach (MenuItem item in setDefaultPullButtonActionToolStripMenuItem.Items.OfType<MenuItem>())
        {
            item.IsChecked = item.Tag is GitPullAction itemAction && itemAction == action;
        }
    }

    private void SetUpHotkeys(FormBrowseViewModel viewModel)
    {
        // The window, wherever the focus is (WinForms FormBrowse.ProcessHotkey): its own commands and menu shortcuts, then
        // the revision grid's whose gesture is not a text-editing key (sanity I2). The D56 commands are the grid's on macOS.
        IEnumerable<HotkeyDefinition> windowCommands = FormBrowseHotkeys.All.Concat(FormBrowseHotkeys.MenuShortcuts)
            .Where(definition => !FormBrowseHotkeys.IsRevisionGridOnly(definition.Command, _environment))
            .Where(definition => !(_environment.IsMacOS && definition.Command.Equals(FormBrowseMenuShortcut.Exit)));
        HotkeySet window = HotkeySet.Create(windowCommands, _environment, command => RunWindowCommand(viewModel, command));
        HashSet<KeyGesture> windowGestures = [.. window.Bindings.Select(binding => binding.Gesture)];
        HotkeySet gridWide = HotkeySet.Create(
            RevisionGridHotkeys.All.Where(definition => RevisionGridHotkeys.IsWindowWide(definition, _environment)),
            _environment,
            command => RunGridCommand(viewModel, command),
            definition => !windowGestures.Contains(definition.Resolve(_environment)!));
        HotkeyDispatcher.SetHotkeys(this, new HotkeySet(window.Bindings.Concat(gridWide.Bindings)));

        // The revision grid: every grid command (a key the window's own commands take stays theirs, as WinForms ran the
        // form's first), and on macOS the main window's D56 commands.
        HotkeySet gridOnly = HotkeySet.Create(
            FormBrowseHotkeys.All.Where(definition => FormBrowseHotkeys.IsRevisionGridOnly(definition.Command, _environment)),
            _environment,
            command => RunWindowCommand(viewModel, command));
        HotkeySet grid = HotkeySet.Create(
            RevisionGridHotkeys.All,
            _environment,
            command => RunGridCommand(viewModel, command),
            definition => !windowGestures.Contains(definition.Resolve(_environment)!));
        HotkeyDispatcher.SetHotkeys(RevisionGrid, new HotkeySet(gridOnly.Bindings.Concat(grid.Bindings)));
    }

    private bool RunWindowCommand(FormBrowseViewModel viewModel, Enum command)
    {
        if (viewModel.IsDashboard && !_dashboardCommands.Contains(command))
        {
            return false;
        }

        switch (command)
        {
            case FormBrowseCommand.CloseRepository:
                viewModel.CloseRepositoryCommand.Execute(null);
                break;
            case FormBrowseCommand.ToggleLeftPanel:
                viewModel.ToggleLeftPanelCommand.Execute(null);
                break;
            case FormBrowseMenuShortcut.Exit:
                viewModel.ExitCommand.Execute(null);
                break;
            case FormBrowseMenuShortcut.FileExplorer:
                viewModel.OpenRepositoryFolderCommand.Execute(null);
                break;
            case FormBrowseCommand.FocusRevisionGrid:
                RevisionGrid.Focus(NavigationMethod.Tab);
                break;
            case FormBrowseCommand.FocusLeftPanel:
                repoObjectsTree.Focus(NavigationMethod.Tab);
                break;
            case FormBrowseCommand.FocusFilter:
                tstxtRevisionFilter.Focus(NavigationMethod.Tab);
                break;
            case FormBrowseCommand.FocusCommitInfo:
                CommitInfoTabControl.SelectedItem = CommitInfoTabPage;
                break;
            case FormBrowseCommand.FocusDiff:
                CommitInfoTabControl.SelectedItem = DiffTabPage;
                break;
            case FormBrowseCommand.FocusFileTree:
                CommitInfoTabControl.SelectedItem = TreeTabPage;
                break;
            case FormBrowseCommand.FocusGpgInfo:
                CommitInfoTabControl.SelectedItem = GpgInfoTabPage;
                break;
            case FormBrowseCommand.FocusNextTab:
                SelectTab(+1);
                break;
            case FormBrowseCommand.FocusPrevTab:
                SelectTab(-1);
                break;
            default:
                string? menuItemName = FormBrowseHotkeys.MenuItemCommands.FirstOrDefault(pair => pair.Value.Equals(command)).Key;
                string text = menuItemName is not null && FindMenuItem(menuItemName) is { } item ? PlainText(item.Header) : command.ToString();
                viewModel.NotPortedCommand.Execute(text);
                break;
        }

        return true;
    }

    private bool RunGridCommand(FormBrowseViewModel viewModel, Enum command)
    {
        if (viewModel.IsDashboard)
        {
            return false;
        }

        MenuCommandItem? item = viewModel.RevisionGridMenus.Navigate.Concat(viewModel.RevisionGridMenus.View).FirstOrDefault(entry => entry.Hotkey is { } hotkey && hotkey.Equals(command));
        viewModel.NotPortedCommand.Execute(item is null ? command.ToString() : AccessKeyText.StripWinForms(item.Text));
        return true;
    }

    private void SelectTab(int step)
    {
        List<TabItem> visible = [.. CommitInfoTabControl.Items.OfType<TabItem>().Where(tab => tab.IsVisible)];
        if (visible.Count == 0)
        {
            return;
        }

        int current = Math.Max(0, visible.IndexOf(CommitInfoTabControl.SelectedItem as TabItem ?? visible[0]));
        CommitInfoTabControl.SelectedItem = visible[(current + step + visible.Count) % visible.Count];
    }

    // Every command that is not ported yet says so (leaf menu items and toolbar buttons without a command).
    private void WireNotPorted(FormBrowseViewModel viewModel)
    {
        IEnumerable<MenuItem> menuItems = mainMenuStrip.GetLogicalDescendants().OfType<MenuItem>()
            .Concat(NamedMenuItems())
            .Distinct();
        foreach (MenuItem item in menuItems)
        {
            if (item.Command is null && item.IsEnabled && item.Items.Count == 0 && !string.IsNullOrEmpty(item.Name) && item.Name != toolbarsMenuItem.Name)
            {
                item.Command = new RelayCommand(() => viewModel.NotPortedCommand.Execute(PlainText(item.Header)));
            }
        }

        foreach (ToolStrip toolStrip in ToolStrips())
        {
            foreach (Control control in toolStrip.Children)
            {
                if (control is Button { Command: null } button and not DropDownButton && button.Tag is null && button != toggleLeftPanel && button != toggleSplitViewLayout)
                {
                    button.Command = new RelayCommand(() => viewModel.NotPortedCommand.Execute(_baseToolTips.GetValueOrDefault(button) ?? button.Name));
                }
                else if (control is SplitButton { Command: null } split && split != toolStripButtonPull)
                {
                    split.Command = new RelayCommand(() => viewModel.NotPortedCommand.Execute(_baseToolTips.GetValueOrDefault(split) ?? split.Name));
                }
            }
        }
    }

    private SplitterState Last(string name, FormBrowseViewModel viewModel)
        => _session.TryGetValue(name, out SplitterState? state) ? state : viewModel.GetSplitter(name);

    // Remembers the lengths of the splitters whose both sides show, before the layout changes.
    private void RememberSplitters()
    {
        Remember(_mainSplitter, MainSplitContainer.ColumnDefinitions);
        Remember(_leftSplitter, LeftSplitContainer.RowDefinitions);
        Remember(_rightSplitter, RightSplitContainer.RowDefinitions);

        void Remember(SplitterDefinition definition, IReadOnlyList<DefinitionBase> definitions)
        {
            double first = definitions[0] is ColumnDefinition firstColumn ? firstColumn.ActualWidth : ((RowDefinition)definitions[0]).ActualHeight;
            double second = definitions[2] is ColumnDefinition secondColumn ? secondColumn.ActualWidth : ((RowDefinition)definitions[2]).ActualHeight;
            if (first > 0 && second > 0)
            {
                _session[definition.Name] = SplitterLayout.Capture(definition, first, second, panel1Collapsed: false, panel2Collapsed: false);
            }
        }
    }

    private void ApplyLayout(FormBrowseViewModel viewModel, bool restore)
    {
        if (!restore)
        {
            RememberSplitters();
        }

        SplitterState Stored(SplitterDefinition definition) => restore ? viewModel.GetSplitter(definition.Name) : Last(definition.Name, viewModel);

        // Left panel (MainSplitContainer.Panel1), output history (LeftSplitContainer.Panel2), tabs (RightSplitContainer.Panel2).
        Apply(MainSplitContainer.ColumnDefinitions, _mainSplitter, Stored(_mainSplitter), !viewModel.IsLeftPanelVisible, panel2Collapsed: false);
        Apply(LeftSplitContainer.RowDefinitions, _leftSplitter, Stored(_leftSplitter), panel1Collapsed: false, !viewModel.IsOutputHistoryVisible);
        Apply(RightSplitContainer.RowDefinitions, _rightSplitter, Stored(_rightSplitter), panel1Collapsed: false, !viewModel.ShowSplitViewLayout);
        SetCellVisible(MainSplitContainer, 0, viewModel.IsLeftPanelVisible);
        SetCellVisible(LeftSplitContainer, 2, viewModel.IsOutputHistoryVisible);
        SetCellVisible(RightSplitContainer, 2, viewModel.ShowSplitViewLayout);

        // Commit info: in the Commit tab below the graph, or beside the graph (LayoutRevisionInfo).
        commitInfoTabHost.Content = null;
        revisionInfoHost.Content = null;
        if (viewModel.IsCommitInfoBelow)
        {
            CommitInfoTabPage.IsVisible = true;
            commitInfoTabHost.Content = RevisionInfo;
            CommitInfoTabControl.SelectedItem = CommitInfoTabPage;
            Apply(RevisionsSplitContainer.ColumnDefinitions, _revisionsRightSplitter, null, panel1Collapsed: false, panel2Collapsed: true);
            SetCellVisible(RevisionsSplitContainer, 2, visible: false);
            Grid.SetColumn(RevisionGridContainer, 0);
            Grid.SetColumn(revisionInfoHost, 2);
        }
        else
        {
            if (CommitInfoTabControl.SelectedItem == CommitInfoTabPage)
            {
                CommitInfoTabControl.SelectedItem = DiffTabPage;
            }

            CommitInfoTabPage.IsVisible = false;
            revisionInfoHost.Content = RevisionInfo;
            Apply(RevisionsSplitContainer.ColumnDefinitions, RevisionsSplitter(), restore ? viewModel.GetSplitter(_revisionsRightSplitter.Name) : null, panel1Collapsed: false, panel2Collapsed: false);
            bool left = viewModel.IsCommitInfoLeft;
            Grid.SetColumn(RevisionGridContainer, left ? 2 : 0);
            Grid.SetColumn(revisionInfoHost, left ? 0 : 2);
            revisionInfoHost.IsVisible = true;
            RevisionGridContainer.IsVisible = true;
        }

        UpdateCommitInfoPositionButton(viewModel);

        if (!restore)
        {
            Dispatcher.UIThread.Post(ClampSplitters, DispatcherPriority.Loaded);
        }

        static void Apply(IReadOnlyList<DefinitionBase> definitions, SplitterDefinition definition, SplitterState? stored, bool panel1Collapsed, bool panel2Collapsed)
        {
            (PanelLength first, PanelLength second) = SplitterLayout.Lengths(definition, stored ?? SplitterState.None);

            // The minimums on the definitions, which GridSplitter and the Grid respect (sanity I3); none on a hidden side.
            SetMinimum(definitions[0], panel1Collapsed ? 0 : definition.Panel1MinSize);
            SetMinimum(definitions[2], panel2Collapsed ? 0 : definition.Panel2MinSize);
            Set(definitions[0], panel1Collapsed ? new GridLength(0) : ToGridLength(first));
            Set(definitions[1], panel1Collapsed || panel2Collapsed ? new GridLength(0) : new GridLength(definition.SplitterWidth));
            Set(definitions[2], panel2Collapsed ? new GridLength(0) : ToGridLength(second));
            if (panel1Collapsed && !panel2Collapsed)
            {
                Set(definitions[2], new GridLength(1, GridUnitType.Star));
            }
            else if (panel2Collapsed && !panel1Collapsed)
            {
                Set(definitions[0], new GridLength(1, GridUnitType.Star));
            }
        }

        static void SetMinimum(DefinitionBase definition, double minimum)
        {
            switch (definition)
            {
                case ColumnDefinition column:
                    column.MinWidth = minimum;
                    break;
                case RowDefinition row:
                    row.MinHeight = minimum;
                    break;
            }
        }

        static void Set(DefinitionBase definition, GridLength length)
        {
            switch (definition)
            {
                case ColumnDefinition column:
                    column.Width = length;
                    break;
                case RowDefinition row:
                    row.Height = length;
                    break;
            }
        }
    }

    // After a layout, a fixed side larger than the space leaves the other side its minimum (sanity I3, GE-012-D5).
    private void ClampSplitters()
    {
        if (_viewModel is null)
        {
            return;
        }

        Clamp(MainSplitContainer.ColumnDefinitions, _mainSplitter, MainSplitContainer.Bounds.Width);
        Clamp(LeftSplitContainer.RowDefinitions, _leftSplitter, LeftSplitContainer.Bounds.Height);
        if (!_viewModel.IsCommitInfoBelow)
        {
            Clamp(RevisionsSplitContainer.ColumnDefinitions, RevisionsSplitter(), RevisionsSplitContainer.Bounds.Width);
        }

        static void Clamp(IReadOnlyList<DefinitionBase> definitions, SplitterDefinition definition, double total)
        {
            int fixedIndex = definition.FixedPanel == FixedPanel.Panel2 ? 2 : 0;
            if (total <= 0 || definition.FixedPanel == FixedPanel.None)
            {
                return;
            }

            switch (definitions[fixedIndex])
            {
                case ColumnDefinition { Width.IsAbsolute: true } column when column.Width.Value > 0:
                    column.Width = new GridLength(SplitterLayout.ClampFixedSide(definition, column.Width.Value, total));
                    break;
                case RowDefinition { Height.IsAbsolute: true } row when row.Height.Value > 0:
                    row.Height = new GridLength(SplitterLayout.ClampFixedSide(definition, row.Height.Value, total));
                    break;
            }
        }
    }

    private SplitterDefinition RevisionsSplitter() => _viewModel?.IsCommitInfoLeft == true ? _revisionsLeftSplitter : _revisionsRightSplitter;

    // Shows or hides one side of a splitter grid and its splitter bar (cell 1).
    private static void SetCellVisible(Grid grid, int cell, bool visible)
    {
        foreach (Control child in grid.Children)
        {
            int index = grid.ColumnDefinitions.Count > 1 ? Grid.GetColumn(child) : Grid.GetRow(child);
            if (index == cell || index == 1)
            {
                child.IsVisible = visible;
            }
        }
    }

    private void UpdateCommitInfoPositionButton(FormBrowseViewModel viewModel)
    {
        MenuItem selected = viewModel.CommitInfoPosition switch
        {
            CommitInfoPosition.LeftwardFromList => commitInfoLeftwardMenuItem,
            CommitInfoPosition.RightwardFromList => commitInfoRightwardMenuItem,
            _ => commitInfoBelowMenuItem,
        };
        string file = _menuIcons[selected.Name!];
        menuCommitInfoPositionImage.Source = new Bitmap(AssetLoader.Open(new Uri(string.Format(IconUriFormat, file))));
        string tip = PlainText(selected.Header);
        _baseToolTips[menuCommitInfoPosition] = tip;
        ToolTip.SetTip(menuCommitInfoPosition, tip);
    }

    // The remembered "normal" bounds are the maximised size: as wide as the screen's working area, and nearly as high
    // (less the title bar and frame).
    private bool FillsTheScreen(System.Drawing.Rectangle bounds)
        => Screens.ScreenFromWindow(this) is { } screen
            && bounds.Width >= screen.WorkingArea.Width - MaximisedTolerance
            && bounds.Height >= screen.WorkingArea.Height * MaximisedHeightShare;

    private System.Drawing.Size PixelSize(global::Avalonia.Size size) => new((int)Math.Round(size.Width * RenderScaling), (int)Math.Round(size.Height * RenderScaling));

    private void RememberNormalBounds()
    {
        if (WindowState == WindowState.Normal && IsVisible)
        {
            _previousNormalBounds = _normalBounds;
            _normalBounds = new System.Drawing.Rectangle(new System.Drawing.Point(Position.X, Position.Y), PixelSize(ClientSize));
        }
    }

    private void ExportMacOSMenu()
    {
        MacOSMenuExporter exporter = new(new HashSet<string>(MovedToAppMenu, StringComparer.Ordinal), NativeGesture);
        MacOSMenu = exporter.Export(mainMenuStrip);
        NativeMenu.SetMenu(this, MacOSMenu);

        // One path per command (S5): the global menu's key equivalents, and the app menu's (Settings ⌘,, Quit ⌘Q), which
        // AppStartup gives the items moved there (GE-012-D2).
        IEnumerable<Enum> appMenuCommands = MovedToAppMenu
            .Select(name => FormBrowseHotkeys.MenuItemCommands.GetValueOrDefault(name))
            .OfType<Enum>()
            .Where(command => FormBrowseHotkeys.Get(command).Resolve(_environment) is not null);
        _hotkeys.HandledByNativeMenu = exporter.WithNativeGesture
            .Select(item => item.Name is { } name ? FormBrowseHotkeys.MenuItemCommands.GetValueOrDefault(name) : null)
            .OfType<Enum>()
            .Concat(appMenuCommands)
            .ToHashSet();

        // A key equivalent only for the main window's own commands: the revision grid's commands are routed by the
        // dispatcher (after the text-edit guard), and the grid-only ones show none (D56, D77).
        KeyGesture? NativeGesture(MenuItem item)
            => item.Name is { } name
                && FormBrowseHotkeys.MenuItemCommands.TryGetValue(name, out Enum? command)
                && !FormBrowseHotkeys.IsRevisionGridOnly(command, _environment)
                    ? item.InputGesture
                    : null;
    }
}
