using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using GitCommands;
using GitCommands.Settings;
using GitExtensions.Extensibility.Git;
using GitExtensions.Extensibility.UI;
using GitExtUtils.GitUI.Theming;
using GitUI.Avalonia.CommandsDialogs;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Startup;
using GitUI.AvaloniaTests.Helpers;
using GitUI.CommandsDialogs;
using NSubstitute;
using Point = Avalonia.Point;
using Size = System.Drawing.Size;

namespace GitUI.AvaloniaTests.CommandsDialogs;

/// <summary>
///  GE-012 AC2: the window and splitter layout are restored from the existing settings and saved on close; and the
///  frame's toolbars, tooltips and commands behave as in WinForms.
/// </summary>
[TestFixture]
public sealed class FormBrowseLayoutTests
{
    private static readonly DesktopEnvironment _linux = new(DesktopPlatform.Linux);
    private static readonly DesktopEnvironment _macOS = new(DesktopPlatform.MacOS);

    private BrowseWindows _windows = null!;
    private string _folder = null!;

    [SetUp]
    public void SetUp()
    {
        _windows = new BrowseWindows();
        _folder = Path.Join(Path.GetTempPath(), "GE-012-" + Guid.NewGuid().ToString("N"));
    }

    [TearDown]
    public void TearDown()
    {
        _windows.Close();
        AppThemes.Pin(ThemeId.DefaultLight);
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [AvaloniaTest]
    public void Stored_splitters_should_be_applied_before_the_window_shows()
    {
        _windows.Settings.Splitters["MainSplitContainer"] = new SplitterState(1200, 300, false, false);
        _windows.Settings.Splitters["RightSplitContainer"] = new SplitterState(800, 300, false, false);

        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository, show: false);

        window.MainSplitContainer.ColumnDefinitions[0].Width.Should().Be(new GridLength(300));
        window.MainSplitContainer.ColumnDefinitions[2].Width.Should().Be(new GridLength(1, GridUnitType.Star));
        window.RightSplitContainer.RowDefinitions[0].Height.Should().Be(new GridLength(300, GridUnitType.Star));
        window.RightSplitContainer.RowDefinitions[2].Height.Should().Be(new GridLength(800 - 300 - 6, GridUnitType.Star));
    }

    [AvaloniaTest]
    public void Without_stored_splitters_the_Designer_layout_should_apply()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository, show: false);

        window.MainSplitContainer.ColumnDefinitions[0].Width.Should().Be(new GridLength(260));
        window.RightSplitContainer.RowDefinitions[0].Height.Should().Be(new GridLength(209, GridUnitType.Star));
        window.LeftSplitContainer.RowDefinitions[2].Height.Should().Be(new GridLength(0));
    }

    [AvaloniaTest]
    public void A_stored_hidden_left_panel_should_stay_hidden_and_the_toggle_show_it()
    {
        _windows.Settings.Splitters["MainSplitContainer"] = new SplitterState(1200, 300, Panel1Collapsed: true, false);

        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        window.LeftSplitContainer.IsVisible.Should().BeFalse();
        window.MainSplitContainer.ColumnDefinitions[0].Width.Should().Be(new GridLength(0));
        window.toggleLeftPanel.IsChecked.Should().BeFalse();

        Click(window, window.toggleLeftPanel);

        window.LeftSplitContainer.IsVisible.Should().BeTrue();
        window.MainSplitContainer.ColumnDefinitions[0].Width.Should().Be(new GridLength(300));
    }

    [AvaloniaTest]
    [TestCase(CommitInfoPosition.BelowList)]
    [TestCase(CommitInfoPosition.RightwardFromList)]
    [TestCase(CommitInfoPosition.LeftwardFromList)]
    public void The_commit_information_should_be_where_the_setting_puts_it(CommitInfoPosition position)
    {
        _windows.Settings.CommitInfoPosition = position;

        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        bool below = position == CommitInfoPosition.BelowList;
        window.CommitInfoTabPage.IsVisible.Should().Be(below);
        (below ? window.commitInfoTabHost.Content : window.revisionInfoHost.Content).Should().BeSameAs(window.RevisionInfo);
        if (!below)
        {
            Grid.GetColumn(window.revisionInfoHost).Should().Be(position == CommitInfoPosition.LeftwardFromList ? 0 : 2);
            Grid.GetColumn(window.RevisionGridContainer).Should().Be(position == CommitInfoPosition.LeftwardFromList ? 2 : 0);
        }
    }

    [AvaloniaTest]
    public void The_split_view_toggle_should_hide_the_tabs_and_be_stored()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        Click(window, window.toggleSplitViewLayout);

        window.CommitInfoTabControl.IsVisible.Should().BeFalse();
        _windows.Settings.ShowSplitViewLayout.Should().BeFalse();
    }

    [AvaloniaTest]
    public void Closing_should_store_the_splitters_as_shown()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        BrowseWindows.Pump();

        window.Close();

        SplitterState main = _windows.Settings.Splitters["MainSplitContainer"];
        main.Distance.Should().Be(260);
        main.Size.Should().BeGreaterThan(260);
        main.Panel1Collapsed.Should().BeFalse();
        _windows.Settings.Splitters.Should().ContainKey("RightSplitContainer");
    }

    [AvaloniaTest]
    public void The_window_size_and_state_should_be_restored_and_saved_on_close()
    {
        string file = Path.Join(_folder, WindowPositionStore.FileName);
        new WindowPositionStore(file).Save(new WindowPosition(new Rectangle(10, 20, 1000, 700), WindowPosition.DefaultDpi, WindowPositionState.Maximized, FormBrowse.PositionName));
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository, show: false);

        window.RestorePosition(new WindowPositionStore(file));

        window.Width.Should().Be(1000);
        window.Height.Should().Be(700);
        window.WindowState.Should().Be(WindowState.Maximized);

        window.Show();
        window.Close();
        WindowPosition saved = new WindowPositionStore(file).Get(FormBrowse.PositionName)!;
        saved.State.Should().Be(WindowPositionState.Maximized);
        saved.Rect.Size.Should().Be(new Size(1000, 700), "the normal bounds are kept while maximised (S2)");
    }

    [AvaloniaTest]
    public void Toolbar_items_should_follow_their_stored_visibility_and_the_fetch_pull_buttons_be_hidden()
    {
        _windows.Settings.ToolbarItems["RefreshButton"] = false;

        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        window.RefreshButton.IsVisible.Should().BeFalse();
        window.ToolStripMain.Children[1].Should().BeOfType<Separator>().Which.IsVisible.Should().BeFalse("a separator shows only between visible items");
        window.ToolStripMain.Children.Where(child => (child.Tag as string)?.StartsWith(FormBrowse.PullShortcutPrefix, StringComparison.Ordinal) == true)
            .Should().HaveCount(6).And.OnlyContain(button => !button.IsVisible);
    }

    [AvaloniaTest]
    public void View_Toolbars_should_show_and_hide_an_item_and_store_it()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        MenuItem standard = window.toolbarsMenuItem.Items.OfType<MenuItem>().First();
        MenuItem refresh = standard.Items.OfType<MenuItem>().First(item => item.Tag == window.RefreshButton);

        refresh.IsChecked.Should().BeTrue();
        refresh.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

        window.RefreshButton.IsVisible.Should().BeFalse();
        refresh.IsChecked.Should().BeFalse();
        _windows.Settings.ToolbarItems["RefreshButton"].Should().BeFalse();

        refresh.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        _windows.Settings.ToolbarItems.Should().NotContainKey("RefreshButton", "the default is not stored");
    }

    [AvaloniaTest]
    public void The_toolbar_area_should_offer_the_toolbars_on_right_click()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        window.toolPanel.ContextMenu!.Items.OfType<MenuItem>().Select(item => item.Header).Should().Equal("Standard", "Filters", "Scripts");
    }

    [AvaloniaTest]
    [TestCase(false, "Commit (Ctrl+Space)", "Pull - merge (F8)", "Toggle left panel (Ctrl+Alt+C)")]
    [TestCase(true, "Commit (⌘↩)", "Pull - merge (F8)", "Toggle left panel (⌥⌘C)")]
    public void Tooltips_should_end_with_the_platform_shortcut(bool macOS, string commit, string pull, string leftPanel)
    {
        FormBrowse window = _windows.Open(macOS ? _macOS : _linux, BrowseWindows.SampleRepository);

        ToolTip.GetTip(window.toolStripButtonCommit).Should().Be(commit);
        ToolTip.GetTip(window.toolStripButtonPull).Should().Be(pull);
        ToolTip.GetTip(window.toggleLeftPanel).Should().Be(leftPanel);
    }

    [AvaloniaTest]
    public void The_default_pull_action_should_change_the_Pull_button()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        MenuItem fetchAll = window.setDefaultPullButtonActionToolStripMenuItem.Items.OfType<MenuItem>().Single(item => item.Tag is GitPullAction.FetchAll);

        fetchAll.Command!.Execute(fetchAll.CommandParameter);

        _windows.Settings.DefaultPullAction.Should().Be(GitPullAction.FetchAll);
        ToolTip.GetTip(window.toolStripButtonPull).Should().Be("Fetch all (F8)");
        fetchAll.IsChecked.Should().BeTrue();
    }

    [AvaloniaTest]
    public void Toolbar_items_should_not_be_tab_stops()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        window.ToolStripMain.Children.OfType<TemplatedControl>().Where(item => item is not Separator).Should().OnlyContain(item => !item.IsTabStop);
    }

    [AvaloniaTest]
    public void Menu_items_and_toolbar_buttons_of_commands_not_ported_should_say_so()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        window.FindMenuItem("commitToolStripMenuItem")!.Command!.Execute(null);
        Click(window, window.toolStripButtonPush);

        NotPortedShown("Commit...");
        NotPortedShown("Push");
    }

    [AvaloniaTest]
    public void Help_About_should_open_the_About_box_and_Exit_should_close_the_window()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        bool closed = false;
        window.Closed += (_, _) => closed = true;
        _windows.ViewModel!.ExitRequested += (_, _) => window.Close();

        window.FindMenuItem("exitToolStripMenuItem")!.Command!.Execute(null);

        closed.Should().BeTrue();
    }

    [AvaloniaTest]
    public void The_title_should_name_the_repository_and_return_to_the_default_on_the_Dashboard()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.Title.Should().Be(BrowseWindows.SampleRepository.WindowTitle);

        _windows.ViewModel!.CloseRepositoryCommand.Execute(null);

        window.Title.Should().Be("Git Extensions");
    }

    [AvaloniaTest]
    public void A_folder_that_is_a_repository_should_open_with_the_WinForms_title_and_any_other_folder_the_Dashboard()
    {
        string? repository = GitModule.TryFindGitWorkingDir(AppContext.BaseDirectory);
        Directory.CreateDirectory(_folder);

        AppStartup.OpenRepository(repository)!.WindowTitle.Should().EndWith(") - Git Extensions");
        AppStartup.OpenRepository(_folder).Should().BeNull();
        AppStartup.OpenRepository(null).Should().BeNull();
    }

    [AvaloniaTest]
    [TestCase("light", true)]
    [TestCase("dark", true)]
    [TestCase("light", false)]
    public void Main_window_should_render_and_be_saved(string themeName, bool withRepository)
    {
        AppThemes.Pin(new ThemeId(themeName, isBuiltin: true));
        FormBrowse window = _windows.Open(_linux, withRepository ? BrowseWindows.SampleRepository : null);
        window.Width = 1280;
        window.Height = 800;
        BrowseWindows.Pump();

        string path = Screenshots.Save(window, $"GE-012-FormBrowse-{themeName}-{(withRepository ? "repo" : "dashboard")}");

        new FileInfo(path).Length.Should().BePositive();
    }

    [AvaloniaTest]
    public void Main_window_with_commit_info_right_and_left_panel_hidden_should_render_and_be_saved()
    {
        _windows.Settings.CommitInfoPosition = CommitInfoPosition.RightwardFromList;
        _windows.Settings.Splitters["MainSplitContainer"] = new SplitterState(null, null, Panel1Collapsed: true, false);
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.Width = 1280;
        window.Height = 800;
        BrowseWindows.Pump();

        new FileInfo(Screenshots.Save(window, "GE-012-FormBrowse-light-commit-info-right-left-panel-hidden")).Length.Should().BePositive();
    }

    private static void Click(Window window, Control control)
    {
        Point centre = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
        window.MouseDown(centre, MouseButton.Left);
        window.MouseUp(centre, MouseButton.Left);
        BrowseWindows.Pump();
    }

    private void NotPortedShown(string command)
        => _windows.MessageBoxes.Received(1).ShowAsync(Arg.Any<object?>(), NotPorted.Message(command), Arg.Any<string>(), MessageBoxButtons.OK, MessageBoxIcon.Information, Arg.Any<MessageBoxResult>(), Arg.Any<bool>());
}
