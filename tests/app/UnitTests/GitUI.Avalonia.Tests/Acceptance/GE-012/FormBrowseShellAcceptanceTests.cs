using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using GitCommands;
using GitCommands.Settings;
using GitExtensions.Extensibility.Translations;
using GitExtensions.Extensibility.UI;
using GitUI.Avalonia.CommandsDialogs;
using GitUI.Avalonia.Controls;
using GitUI.Avalonia.Hotkey;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Translation;
using GitUI.AvaloniaTests.Helpers;
using GitUI.CommandsDialogs;
using GitUI.UserControls.RevisionGrid;
using NSubstitute;
using Size = System.Drawing.Size;

namespace GitUI.AvaloniaTests.Acceptance.GE012;

/// <summary>
///  GE-012 (main window shell), tester's acceptance tests: the menus per repository state and the "not ported yet"
///  path (AC1), the layout restored after a real close and reopen (AC2), and the hotkeys per platform: one path per
///  command, text boxes keep their keys, and the D56 commands only in the revision grid (AC3).
/// </summary>
[TestFixture]
public sealed class FormBrowseShellAcceptanceTests
{
    private const string German = "German";
    private static readonly DesktopEnvironment _linux = new(DesktopPlatform.Linux);
    private static readonly DesktopEnvironment _macOS = new(DesktopPlatform.MacOS);

    // Menu-bar items that already do their WinForms job instead of saying "not ported".
    private static readonly HashSet<string> _portedMenuItems = new(StringComparer.Ordinal)
    {
        "aboutToolStripMenuItem", "exitToolStripMenuItem", "closeToolStripMenuItem", "fileExplorerToolStripMenuItem",
    };

    // Window commands that act without a message (focus, layout, close the repository; Exit is not wired in BrowseWindows).
    private static readonly HashSet<string> _silentCommands = new(StringComparer.Ordinal)
    {
        "CloseRepository", "ToggleLeftPanel", nameof(FormBrowseMenuShortcut.Exit), nameof(FormBrowseMenuShortcut.FileExplorer), "FocusRevisionGrid", "FocusLeftPanel", "FocusFilter",
        "FocusCommitInfo", "FocusDiff", "FocusFileTree", "FocusGpgInfo", "FocusNextTab", "FocusPrevTab",
    };

    private BrowseWindows _windows = null!;
    private string _folder = null!;

    [SetUp]
    public void SetUp()
    {
        _windows = new BrowseWindows();
        _folder = Path.Join(Path.GetTempPath(), "GE-012-qa-" + Guid.NewGuid().ToString("N"));
    }

    [TearDown]
    public void TearDown()
    {
        _windows.Close();
        Translator.GetTranslation(null);
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static string Plain(object? header)
        => header is string text ? AccessKeyText.StripWinForms(AccessKeyText.ToWinForms(text)) : string.Empty;

    private static List<string> VisibleTopLevel(FormBrowse window)
        => [.. window.mainMenuStrip.Items.OfType<MenuItem>().Where(item => item.IsVisible).Select(item => item.Name!)];

    private int MessageCount() => _windows.MessageBoxes.ReceivedCalls().Count();

    private void Press(FormBrowse window, KeyGesture gesture)
    {
        window.KeyPress(gesture.Key, (RawInputModifiers)gesture.KeyModifiers, PhysicalKey.None, keySymbol: null);
        BrowseWindows.Pump();
        window.KeyRelease(gesture.Key, (RawInputModifiers)gesture.KeyModifiers, PhysicalKey.None, keySymbol: null);
        BrowseWindows.Pump();
    }

    private void NotPortedShown(string command)
        => _windows.MessageBoxes.Received(1).ShowAsync(Arg.Any<object?>(), NotPorted.Message(command), Arg.Any<string>(), MessageBoxButtons.OK, MessageBoxIcon.Information, Arg.Any<MessageBoxResult>(), Arg.Any<bool>());

    // ---- AC1: menus per repository state (checklist E4, WinForms FormBrowse.InternalInitialize) ----

    // AC1/E4: without a repository WinForms shows Start, Dashboard, Tools and Help only: Repository, Commands and Plugins
    // are hidden (repositoryToolStripMenuItem.Visible = validBrowseDir, and the same for Commands and Plugins).
    [AvaloniaTest]
    public void AC1_DashboardState_ShowsOnlyStartDashboardToolsAndHelp()
    {
        FormBrowse window = _windows.Open(_linux, repository: null);

        VisibleTopLevel(window).Should().Equal("fileToolStripMenuItem", "dashboardToolStripMenuItem", "toolsToolStripMenuItem", "helpToolStripMenuItem");
    }

    // AC1/E4: closing the repository gives the same Dashboard menus as starting without one.
    [AvaloniaTest]
    public void AC1_CloseRepository_ShowsOnlyStartDashboardToolsAndHelp()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        _windows.ViewModel!.CloseRepositoryCommand.Execute(null);

        VisibleTopLevel(window).Should().Equal("fileToolStripMenuItem", "dashboardToolStripMenuItem", "toolsToolStripMenuItem", "helpToolStripMenuItem");
    }

    // AC1/E4 (A6): WinForms ShowDashboard hides the toolbars (toolPanel.TopToolStripPanelVisible = false).
    [AvaloniaTest]
    public void AC1_DashboardState_HidesTheToolbars()
    {
        FormBrowse window = _windows.Open(_linux, repository: null);

        window.toolPanel.GetVisualDescendants().OfType<ToolStrip>().Should().OnlyContain(toolStrip => !toolStrip.IsEffectivelyVisible);
    }

    // AC1/E4: with a repository the toolbars and the repository menus show.
    [AvaloniaTest]
    public void AC1_RepositoryState_ShowsTheToolbarsAndTheRepositoryMenus()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        window.ToolStripMain.IsEffectivelyVisible.Should().BeTrue();
        VisibleTopLevel(window).Should().Contain(["repositoryToolStripMenuItem", "commandsToolStripMenuItem", "pluginsToolStripMenuItem"]);
    }

    // ---- AC1: the "not ported yet" path ----

    // AC1 (task scope "the rest show not yet ported"): every leaf item of the menu bar either does its job or shows
    // exactly one "not available yet" message naming its own text; none is silent and none throws.
    [AvaloniaTest]
    public void AC1_EveryLeafMenuItem_RunsOrSaysNotPortedWithItsText()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        List<MenuItem> leaves = [.. window.mainMenuStrip.GetLogicalDescendants().OfType<MenuItem>()
            .Where(item => item.Items.Count == 0 && item.IsEnabled && item.Tag is not Control)];
        List<string> problems = [];

        foreach (MenuItem item in leaves)
        {
            string id = item.Name ?? item.Tag as string ?? Plain(item.Header);
            if (_portedMenuItems.Contains(id))
            {
                continue;
            }

            _windows.MessageBoxes.ClearReceivedCalls();
            if (item.Command is null)
            {
                problems.Add($"{id}: no command");
                continue;
            }

            item.Command.Execute(item.CommandParameter);
            BrowseWindows.Pump();

            if (MessageCount() != 1)
            {
                problems.Add($"{id}: {MessageCount()} messages");
                continue;
            }

            string expected = NotPorted.Message(Plain(item.Header));
            if (!_windows.MessageBoxes.ReceivedCalls().Single().GetArguments().Contains(expected))
            {
                problems.Add($"{id}: message does not name '{Plain(item.Header)}'");
            }
        }

        leaves.Should().HaveCountGreaterThan(50, "the walk must reach the submenus");
        problems.Should().BeEmpty();
    }

    // AC1: every visible toolbar button and split button does something when clicked (its command or "not ported").
    [AvaloniaTest]
    public void AC1_EveryVisibleToolbarButton_HasACommand()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        IEnumerable<Button> buttons = window.toolPanel.GetVisualDescendants().OfType<ToolStrip>()
            .SelectMany(toolStrip => toolStrip.Children).OfType<Button>()
            .Where(button => button.IsVisible && button is not DropDownButton);

        buttons.Should().NotBeEmpty().And.OnlyContain(button => button.Command != null || button is ToggleButton);
    }

    // AC1/E7 (second language): every named menu-bar item with a German text in German.xlf shows that text.
    [AvaloniaTest]
    public void AC1_German_EveryNamedMenuItemShowsItsGermanText()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository, German);
        List<string> problems = [];
        int checkedItems = 0;

        foreach (MenuItem item in window.mainMenuStrip.GetLogicalDescendants().OfType<MenuItem>().Where(item => !string.IsNullOrEmpty(item.Name)))
        {
            string? german = TranslationIds.Value(FormBrowseViewModel.Category, item.Name!, "Text", German + ".xlf");
            if (string.IsNullOrEmpty(german))
            {
                continue;
            }

            checkedItems++;
            if (item.Header is not string header || AccessKeyText.ToWinForms(header) != german)
            {
                problems.Add($"{item.Name}: '{item.Header}' instead of '{german}'");
            }
        }

        checkedItems.Should().BeGreaterThan(50);
        problems.Should().BeEmpty();
    }

    // AC1 + not-ported path in a second language: the message names the translated menu text.
    [AvaloniaTest]
    public void AC1_German_NotPortedMessageNamesTheGermanMenuText()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository, German);
        MenuItem commit = window.FindMenuItem("commitToolStripMenuItem")!;

        commit.Command!.Execute(null);
        BrowseWindows.Pump();

        Plain(commit.Header).Should().NotBe("Commit...");
        NotPortedShown(Plain(commit.Header));
    }

    // ---- AC2: layout restored after a real close and reopen (J1, J3) ----

    // AC2/J3: a moved main splitter and a hidden output panel come back after close and reopen with the same settings.
    [AvaloniaTest]
    public void AC2_CloseAndReopen_RestoresTheSplittersAsLeft()
    {
        _windows.Settings.Splitters["MainSplitContainer"] = new SplitterState(1200, 333, false, false);
        _windows.Settings.Splitters["RightSplitContainer"] = new SplitterState(700, 250, false, false);
        FormBrowse first = _windows.Open(_linux, BrowseWindows.SampleRepository);
        first.Width = 1280;
        first.Height = 800;
        BrowseWindows.Pump();
        double rightRatio = first.RightSplitContainer.RowDefinitions[0].ActualHeight / first.RightSplitContainer.RowDefinitions[2].ActualHeight;
        first.Close();

        FormBrowse second = _windows.Open(_linux, BrowseWindows.SampleRepository);
        second.Width = 1280;
        second.Height = 800;
        BrowseWindows.Pump();

        second.MainSplitContainer.ColumnDefinitions[0].ActualWidth.Should().BeApproximately(333, 1);
        (second.RightSplitContainer.RowDefinitions[0].ActualHeight / second.RightSplitContainer.RowDefinitions[2].ActualHeight).Should().BeApproximately(rightRatio, 0.02);
    }

    // AC2/J3: a left panel hidden at close is hidden after reopen; showing it gives back its last width.
    [AvaloniaTest]
    public void AC2_LeftPanelHiddenAtClose_StaysHiddenAndComesBackAtItsWidth()
    {
        _windows.Settings.Splitters["MainSplitContainer"] = new SplitterState(1200, 333, false, false);
        FormBrowse first = _windows.Open(_linux, BrowseWindows.SampleRepository);
        _windows.ViewModel!.ToggleLeftPanelCommand.Execute(null);
        BrowseWindows.Pump();
        first.Close();

        FormBrowse second = _windows.Open(_linux, BrowseWindows.SampleRepository);

        second.LeftSplitContainer.IsVisible.Should().BeFalse();
        _windows.ViewModel!.ToggleLeftPanelCommand.Execute(null);
        BrowseWindows.Pump();
        second.MainSplitContainer.ColumnDefinitions[0].Width.Should().Be(new GridLength(333));
    }

    // AC2: the commit-info position, split view and a hidden toolbar item come back after reopen.
    [AvaloniaTest]
    public void AC2_CloseAndReopen_RestoresCommitInfoPositionSplitViewAndToolbarItems()
    {
        FormBrowse first = _windows.Open(_linux, BrowseWindows.SampleRepository);
        _windows.ViewModel!.SetCommitInfoPositionCommand.Execute(CommitInfoPosition.LeftwardFromList);
        _windows.ViewModel.ToggleSplitViewLayoutCommand.Execute(null);
        first.toolbarsMenuItem.Items.OfType<MenuItem>().First().Items.OfType<MenuItem>().First(item => item.Tag == first.RefreshButton)
            .RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
        first.Close();

        FormBrowse second = _windows.Open(_linux, BrowseWindows.SampleRepository);

        Grid.GetColumn(second.revisionInfoHost).Should().Be(0);
        second.CommitInfoTabControl.IsVisible.Should().BeFalse();
        second.RefreshButton.IsVisible.Should().BeFalse();
    }

    // AC2/J1 (closed while maximised): a window used at 900 × 600, then maximised and closed, reopens maximised and
    // un-maximises to 900 × 600, not to the screen size.
    [AvaloniaTest]
    public void AC2_ClosedWhileMaximised_KeepsTheNormalSizeAndReopensMaximised()
    {
        string file = Path.Join(_folder, WindowPositionStore.FileName);
        FormBrowse first = _windows.Open(_linux, BrowseWindows.SampleRepository, show: false);
        first.RestorePosition(new WindowPositionStore(file));
        first.Show();
        first.Width = 900;
        first.Height = 600;
        BrowseWindows.Pump();

        first.WindowState = WindowState.Maximized;
        first.Width = 1920;
        first.Height = 1080;
        BrowseWindows.Pump();
        first.Close();

        WindowPosition saved = new WindowPositionStore(file).Get(FormBrowse.PositionName)!;
        saved.State.Should().Be(WindowPositionState.Maximized);
        saved.Rect.Size.Should().Be(new Size(900, 600));

        FormBrowse second = _windows.Open(_linux, BrowseWindows.SampleRepository, show: false);
        second.RestorePosition(new WindowPositionStore(file));
        second.Width.Should().Be(900);
        second.Height.Should().Be(600);
        second.WindowState.Should().Be(WindowState.Maximized);
    }

    // AC2/J1: a window closed in its normal state reopens normal, at the size it had.
    [AvaloniaTest]
    public void AC2_ClosedNormal_ReopensNormalAtTheSameSize()
    {
        string file = Path.Join(_folder, WindowPositionStore.FileName);
        FormBrowse first = _windows.Open(_linux, BrowseWindows.SampleRepository, show: false);
        first.RestorePosition(new WindowPositionStore(file));
        first.Show();
        first.Width = 1111;
        first.Height = 777;
        BrowseWindows.Pump();
        first.Close();

        FormBrowse second = _windows.Open(_linux, BrowseWindows.SampleRepository, show: false);
        second.RestorePosition(new WindowPositionStore(file));

        second.Width.Should().Be(1111);
        second.Height.Should().Be(777);
        second.WindowState.Should().Be(WindowState.Normal);
    }

    // AC2 (scaling): a size stored at 192 dpi is restored in device-independent pixels (half the stored pixels).
    [AvaloniaTest]
    public void AC2_PositionStoredAt200Percent_RestoresTheSizeInDeviceIndependentPixels()
    {
        string file = Path.Join(_folder, WindowPositionStore.FileName);
        new WindowPositionStore(file).Save(new WindowPosition(new System.Drawing.Rectangle(0, 0, 2000, 1400), 192, WindowPositionState.Normal, FormBrowse.PositionName));
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository, show: false);

        window.RestorePosition(new WindowPositionStore(file));

        window.Width.Should().Be(1000);
        window.Height.Should().Be(700);
    }

    // AC2/J2: a position stored far off every screen does not put the window there.
    [AvaloniaTest]
    public void AC2_PositionOffEveryScreen_IsCentredInstead()
    {
        string file = Path.Join(_folder, WindowPositionStore.FileName);
        new WindowPositionStore(file).Save(new WindowPosition(new System.Drawing.Rectangle(-30000, -30000, 800, 600), WindowPosition.DefaultDpi, WindowPositionState.Normal, FormBrowse.PositionName));
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository, show: false);

        window.RestorePosition(new WindowPositionStore(file));

        window.WindowStartupLocation.Should().Be(WindowStartupLocation.CenterScreen);
    }

    // AC2 (damaged settings): splitter values that cannot fit give the Designer layout, not a broken one.
    [AvaloniaTest]
    public void AC2_DamagedSplitterSettings_GiveTheDesignerLayout()
    {
        _windows.Settings.Splitters["MainSplitContainer"] = new SplitterState(100, 5000, false, false);
        _windows.Settings.Splitters["RightSplitContainer"] = new SplitterState(-1, -1, false, false);

        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        window.MainSplitContainer.ColumnDefinitions[0].Width.Should().Be(new GridLength(260));
        window.RightSplitContainer.RowDefinitions[0].Height.Should().Be(new GridLength(209, GridUnitType.Star));
    }

    // ---- AC3: hotkeys per platform ----

    private static IEnumerable<TestCaseData> LinuxWindowHotkeys()
        => FormBrowseHotkeys.All.Concat(FormBrowseHotkeys.MenuShortcuts)
            .Where(definition => definition.Resolve(_linux) is not null)
            .Select(definition => new TestCaseData(definition.Command).SetArgDisplayNames(definition.Command.ToString()));

    // AC3 (Linux, no double firing): each main-window hotkey runs its command once: one "not ported" message at most,
    // exactly one for a command that is not one of the silent ones; the menu gesture does not run it a second time.
    [AvaloniaTest]
    [TestCaseSource(nameof(LinuxWindowHotkeys))]
    public void AC3_Linux_EachWindowHotkey_RunsItsCommandOnce(Enum command)
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();

        Press(window, FormBrowseHotkeys.Get(command).Resolve(_linux)!);

        MessageCount().Should().Be(_silentCommands.Contains(command.ToString()) ? 0 : 1);
    }

    private static IEnumerable<TestCaseData> LinuxGridHotkeys()
        => RevisionGridHotkeys.All
            .Where(definition => definition.Resolve(_linux) is not null)
            .Select(definition => new TestCaseData(definition.Command).SetArgDisplayNames(definition.Command.ToString()));

    // AC3 (Linux): each revision-grid hotkey, with the grid focused, runs exactly once (WinForms routed FormBrowse →
    // RevisionGridControl; a key both define runs FormBrowse's command only).
    [AvaloniaTest]
    [TestCaseSource(nameof(LinuxGridHotkeys))]
    public void AC3_Linux_EachRevisionGridHotkey_RunsOnceWithTheGridFocused(Enum command)
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();

        Press(window, RevisionGridHotkeys.Find((RevisionGridCommand)command)!.Resolve(_linux)!);

        MessageCount().Should().BeLessThanOrEqualTo(1);
        window.IsVisible.Should().BeTrue();
    }

    private static IEnumerable<TestCaseData> TextBoxKeys()
    {
        string[] keys = ["Ctrl+Up", "Ctrl+Down", "Ctrl+Shift+Up", "Ctrl+Shift+Down", "Ctrl+Left", "Ctrl+Right", "Ctrl+X", "Ctrl+Shift+X", "Ctrl+A", "Ctrl+Shift+A", "Ctrl+Back", "Delete", "Ctrl+Z"];
        foreach (string box in new[] { "tstxtRevisionFilter", "tscboBranchFilter" })
        {
            foreach (string key in keys)
            {
                yield return new TestCaseData(box, key).SetArgDisplayNames(box, key);
            }
        }
    }

    // AC3 (Linux, §7.1 / F3): in every text box of the window the text-editing keys stay with the text box and start no
    // command (push, pull, fixup, show all branches, delete ref …).
    [AvaloniaTest]
    [TestCaseSource(nameof(TextBoxKeys))]
    public void AC3_Linux_TextEditingKeysInATextBox_StartNoCommand(string comboBox, string key)
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.FindControl<ComboBox>(comboBox)!.GetVisualDescendants().OfType<TextBox>().First().Focus();

        Press(window, KeyGesture.Parse(key));

        MessageCount().Should().Be(0);
    }

    // AC3 (Linux): after Ctrl+E (focus the filter) Ctrl+↑ edits the filter and does not push.
    [AvaloniaTest]
    public void AC3_Linux_FocusFilterHotkeyThenCtrlUp_DoesNotPush()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();
        Press(window, KeyGesture.Parse("Ctrl+E"));

        Press(window, KeyGesture.Parse("Ctrl+Up"));

        MessageCount().Should().Be(0);
    }

    // AC3 (H3, FormBrowse override): Esc does not close the main window.
    [AvaloniaTest]
    public void AC3_EscOnTheMainWindow_DoesNotCloseIt()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        Press(window, KeyGesture.Parse("Escape"));

        window.IsVisible.Should().BeTrue();
    }

    private static IEnumerable<TestCaseData> MacOSGridOnlyCommands()
        => FormBrowseHotkeys.All.Where(definition => FormBrowseHotkeys.IsRevisionGridOnly(definition.Command, _macOS))
            .Concat(RevisionGridHotkeys.All.Where(definition => RevisionGridHotkeys.RevisionGridOnlyOnMacOS.Contains((RevisionGridCommand)definition.Command)))
            .Select(definition => new TestCaseData(definition.Resolve(_macOS)!.ToString()).SetArgDisplayNames(definition.Command.ToString()));

    // AC3 (macOS, D56, the whole class): each grid-only command (⌘↑ push, ⌘↓ pull, ⇧⌘↑, ⇧⌘↓, ⌘X fixup) starts nothing
    // in the filter box or the left panel, and runs once with the revision grid focused.
    [AvaloniaTest]
    [TestCaseSource(nameof(MacOSGridOnlyCommands))]
    public void AC3_MacOS_GridOnlyCommand_RunsOnlyWithTheRevisionGridFocused(string gesture)
    {
        FormBrowse window = _windows.Open(_macOS, BrowseWindows.SampleRepository);
        KeyGesture key = KeyGesture.Parse(gesture);

        window.tstxtRevisionFilter.GetVisualDescendants().OfType<TextBox>().First().Focus();
        Press(window, key);
        window.repoObjectsTree.Focus();
        Press(window, key);
        MessageCount().Should().Be(0);

        window.RevisionGrid.Focus();
        Press(window, key);
        MessageCount().Should().Be(1);
    }

    // AC3 (macOS, S5 one path, the whole class): every command whose key the native menus own (the global menu's key
    // equivalents and the app menu's Settings ⌘,) is not run a second time by the window's dispatcher.
    [AvaloniaTest]
    public void AC3_MacOS_KeysOwnedByTheNativeMenus_AreNotRunByTheWindow()
    {
        FormBrowse window = _windows.Open(_macOS, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();
        IEnumerable<Enum> nativeCommands = window.Hotkeys.HandledByNativeMenu.Append(FormBrowseCommand.OpenSettings);
        List<Enum> doubled = [];

        foreach (Enum command in nativeCommands)
        {
            _windows.MessageBoxes.ClearReceivedCalls();
            bool dashboard = _windows.ViewModel!.IsDashboard;
            Press(window, FormBrowseHotkeys.Get(command).Resolve(_macOS)!);
            if (MessageCount() > 0 || _windows.ViewModel.IsDashboard != dashboard)
            {
                doubled.Add(command);
            }
        }

        doubled.Should().BeEmpty("the native menu runs these keys on macOS; the dispatcher running them too fires the command twice");
    }

    // AC3 (macOS): ⌘Q is the app menu's Quit; the window does not run Exit itself.
    [AvaloniaTest]
    public void AC3_MacOS_CommandQ_IsNotRunByTheWindow()
    {
        FormBrowse window = _windows.Open(_macOS, BrowseWindows.SampleRepository);
        bool exitRequested = false;
        _windows.ViewModel!.ExitRequested += (_, _) => exitRequested = true;

        Press(window, KeyGesture.Parse("Meta+Q"));

        exitRequested.Should().BeFalse();
    }

    // ---- Re-test (G11/G12): neighbours of the fixes at 01ae27f5a ----

    // Commands that run on the Dashboard: the hotkeys of the menus it shows (Start: Open, Exit; Dashboard: Refresh; Tools:
    // Git bash, Git GUI, gitk, Settings, Git command log), as WinForms hid the other menus there (GE-012-D1).
    private static readonly HashSet<string> _dashboardCommandNames = new(StringComparer.Ordinal)
    {
        "OpenRepo", "GitBash", "GitGui", "GitGitK", "OpenSettings", "GitCommandLog", "Refresh",
    };

    private static IEnumerable<HotkeyDefinition> WindowAndGridDefinitions()
        => FormBrowseHotkeys.All.Concat(FormBrowseHotkeys.MenuShortcuts).Concat(RevisionGridHotkeys.All);

    private static IEnumerable<TestCaseData> LinuxGestures()
        => WindowAndGridDefinitions()
            .Where(definition => definition.Resolve(_linux) is not null)
            .Select(definition => new TestCaseData(definition.Command.GetType().Name + "." + definition.Command, definition.Resolve(_linux)!.ToString())
                .SetArgDisplayNames(definition.Command.GetType().Name + "." + definition.Command));

    // GE-012-D1 neighbours: on the Dashboard every hotkey of the window and the grid starts nothing unless its command
    // belongs to a menu the Dashboard shows; the window stays on the Dashboard.
    [AvaloniaTest]
    [TestCaseSource(nameof(LinuxGestures))]
    public void AC1_Dashboard_EveryHotkey_RunsOnlyTheDashboardMenusCommands(string command, string gesture)
    {
        FormBrowse window = _windows.Open(_linux, repository: null);
        string name = command[(command.IndexOf('.') + 1)..];
        bool windowCommand = !command.StartsWith(nameof(RevisionGridCommand), StringComparison.Ordinal);

        Press(window, KeyGesture.Parse(gesture));

        MessageCount().Should().Be(windowCommand && _dashboardCommandNames.Contains(name) ? 1 : 0);
        _windows.ViewModel!.IsDashboard.Should().BeTrue();
    }

    private static IEnumerable<TestCaseData> GridCommands(bool textEditing)
    {
        foreach (DesktopEnvironment environment in new[] { _linux, _macOS })
        {
            HashSet<KeyGesture> windowGestures = [.. FormBrowseHotkeys.All.Concat(FormBrowseHotkeys.MenuShortcuts)
                .Select(definition => definition.Resolve(environment)).OfType<KeyGesture>()];
            foreach (HotkeyDefinition definition in RevisionGridHotkeys.All)
            {
                if (definition.Resolve(environment) is not { } gesture || windowGestures.Contains(gesture)
                    || TextEditKeys.IsTextEditKey(gesture.Key, gesture.KeyModifiers, environment) != textEditing)
                {
                    continue;
                }

                string platform = environment.IsMacOS ? "macOS" : "Linux";
                yield return new TestCaseData(environment.IsMacOS, gesture.ToString()).SetArgDisplayNames(platform, definition.Command.ToString());
            }
        }
    }

    private static IEnumerable<TestCaseData> GridCommandsOnTextEditingKeys() => GridCommands(textEditing: true);

    private static IEnumerable<TestCaseData> GridCommandsOnOtherKeys() => GridCommands(textEditing: false);

    // Sanity I2 neighbours, the whole class: every grid command whose key is a text-editing key (Delete, Ctrl+X,
    // Ctrl+Shift+X, Ctrl+←/→ …) starts nothing with the left panel focused and runs once with the grid focused.
    [AvaloniaTest]
    [TestCaseSource(nameof(GridCommandsOnTextEditingKeys))]
    public void AC3_GridCommandOnATextEditingKey_RunsOnlyWithTheGridFocused(bool macOS, string gesture)
    {
        FormBrowse window = _windows.Open(macOS ? _macOS : _linux, BrowseWindows.SampleRepository);
        window.repoObjectsTree.Focus();

        Press(window, KeyGesture.Parse(gesture));
        MessageCount().Should().Be(0);

        window.RevisionGrid.Focus();
        Press(window, KeyGesture.Parse(gesture));
        MessageCount().Should().Be(1);
    }

    // Sanity I2 neighbours: every other grid command still runs from anywhere in the window, as WinForms routed the
    // form's keys to the grid (F2, Ctrl+Shift+A, Alt+←, …).
    [AvaloniaTest]
    [TestCaseSource(nameof(GridCommandsOnOtherKeys))]
    public void AC3_GridCommandOnAnotherKey_RunsOnceFromTheLeftPanel(bool macOS, string gesture)
    {
        FormBrowse window = _windows.Open(macOS ? _macOS : _linux, BrowseWindows.SampleRepository);
        window.repoObjectsTree.Focus();

        Press(window, KeyGesture.Parse(gesture));

        MessageCount().Should().Be(1);
    }

    // D85 neighbours: on each platform no key belongs to two different commands of the window and the grid (a command
    // both define, such as GoToParent, is one command; the window's runs).
    [Test]
    [TestCase(false)]
    [TestCase(true)]
    public void AC3_NoKeyIsSharedByTwoDifferentCommands(bool macOS)
    {
        DesktopEnvironment environment = macOS ? _macOS : _linux;

        IEnumerable<string> shared = WindowAndGridDefinitions()
            .Where(definition => definition.Resolve(environment) is not null)
            .GroupBy(definition => definition.Resolve(environment)!)
            .Where(group => group.Select(definition => definition.Command.ToString()).Distinct().Count() > 1)
            .Select(group => $"{group.Key}: {string.Join(", ", group.Select(definition => definition.Command))}");

        shared.Should().BeEmpty();
    }

    // D85: on macOS ⌃⌘T toggles tags with the grid focused, and ⌥⌘T is Git bash's, run by the native Tools menu (S5),
    // so the window runs nothing for it (before D85 it ran Show tags).
    [AvaloniaTest]
    public void AC3_MacOS_ShowTagsAndGitBash_HaveTheirOwnKeys()
    {
        FormBrowse window = _windows.Open(_macOS, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();

        Press(window, KeyGesture.Parse("Ctrl+Meta+T"));
        string tags = (string)_windows.MessageBoxes.ReceivedCalls().Single().GetArguments()[1]!;
        _windows.MessageBoxes.ClearReceivedCalls();
        Press(window, KeyGesture.Parse("Meta+Alt+T"));

        tags.Should().Contain("tags");
        MessageCount().Should().Be(0);
        window.Hotkeys.HandledByNativeMenu.Should().Contain(FormBrowseCommand.GitBash);
    }

    // Sanity I3 neighbour: a window made smaller after it opened still leaves the right side its minimum (WinForms moved
    // the splitter so that Panel2MinSize stays visible).
    [AvaloniaTest]
    public void AC2_WindowShrunkAfterOpening_LeavesTheRightSideItsMinimum()
    {
        _windows.Settings.Splitters["MainSplitContainer"] = new SplitterState(1200, 1100, false, false);
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.Width = 1280;
        window.Height = 800;
        BrowseWindows.Pump();

        window.Width = 700;
        BrowseWindows.Pump();

        window.MainSplitContainer.ColumnDefinitions[2].ActualWidth.Should().BeGreaterThanOrEqualTo(SplitterDefinition.DefaultMinSize);
        window.MainSplitContainer.ColumnDefinitions[0].ActualWidth.Should().BeLessThanOrEqualTo(700 - 6 - SplitterDefinition.DefaultMinSize);
    }

    // Sanity I3 neighbour: a left panel stored for a larger window, opened in a small one, leaves the rest its minimum.
    [AvaloniaTest]
    public void AC2_StoredForALargerWindow_OpenedSmall_LeavesTheRightSideItsMinimum()
    {
        _windows.Settings.Splitters["MainSplitContainer"] = new SplitterState(1200, 1100, false, false);
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository, show: false);
        window.Width = 700;
        window.Height = 500;
        window.Show();
        BrowseWindows.Pump();

        window.MainSplitContainer.ColumnDefinitions[2].ActualWidth.Should().BeGreaterThanOrEqualTo(SplitterDefinition.DefaultMinSize);
    }

    // Sanity I3 neighbour (class of GE-012-D5): commit info beside the graph keeps its fixed 507 px; a window made narrow
    // after opening must still show the revision grid at its minimum, not push it out of the window.
    [AvaloniaTest]
    public void AC2_WindowShrunkAfterOpening_WithCommitInfoRight_KeepsTheRevisionGridInTheWindow()
    {
        _windows.Settings.CommitInfoPosition = CommitInfoPosition.RightwardFromList;
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.Width = 1280;
        window.Height = 800;
        BrowseWindows.Pump();
        _windows.ViewModel!.ToggleLeftPanelCommand.Execute(null);

        window.Width = 450;
        BrowseWindows.Pump();

        window.RevisionsSplitContainer.ColumnDefinitions[2].ActualWidth.Should().BeLessThanOrEqualTo(450 - 6 - SplitterDefinition.DefaultMinSize);
    }

    // Sanity I3 neighbour (class of GE-012-D5): the output history (LeftSplitContainer, fixed bottom side) made tall,
    // then the window made low: the left panel above it keeps its minimum inside the window.
    [AvaloniaTest]
    public void AC2_WindowShrunkAfterOpening_WithATallOutputHistory_KeepsTheLeftPanelInTheWindow()
    {
        _windows.Settings.OutputHistoryPanelVisible = true;
        _windows.Settings.Splitters["LeftSplitContainer"] = new SplitterState(800, 100, false, false);
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.Width = 1280;
        window.Height = 900;
        BrowseWindows.Pump();

        window.Height = 400;
        BrowseWindows.Pump();

        window.LeftSplitContainer.RowDefinitions[2].ActualHeight.Should().BeLessThanOrEqualTo(window.LeftSplitContainer.Bounds.Height - 7 - SplitterDefinition.DefaultMinSize);
        window.LeftSplitContainer.Bounds.Height.Should().BeLessThanOrEqualTo(400);
    }

    // ---- Re-test 2 (G11/G12): neighbours of the fixes at 19cfb6d75 ----

    private static object? Focused(FormBrowse window) => window.FocusManager?.GetFocusedElement();

    // GE-012-D5 neighbour: maximised, then restored to a smaller normal size, the left panel leaves the rest its minimum.
    [AvaloniaTest]
    public void AC2_MaximisedThenRestoredSmaller_LeavesTheRightSideItsMinimum()
    {
        _windows.Settings.Splitters["MainSplitContainer"] = new SplitterState(1200, 1100, false, false);
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.WindowState = WindowState.Maximized;
        window.Width = 1920;
        window.Height = 1080;
        BrowseWindows.Pump();

        window.WindowState = WindowState.Normal;
        window.Width = 700;
        window.Height = 500;
        BrowseWindows.Pump();

        window.MainSplitContainer.ColumnDefinitions[0].ActualWidth.Should().BeLessThanOrEqualTo(700 - 6 - SplitterDefinition.DefaultMinSize);
        window.MainSplitContainer.ColumnDefinitions[2].ActualWidth.Should().BeGreaterThanOrEqualTo(SplitterDefinition.DefaultMinSize);
    }

    // GE-012-D5 neighbour: dragging the outer (main) splitter right narrows the graph area; the commit info beside the
    // graph (fixed 507 px) then gives way so the revision grid keeps its minimum.
    [AvaloniaTest]
    public void AC2_OuterSplitterMovedRight_CommitInfoBesideTheGraphGivesWay()
    {
        _windows.Settings.CommitInfoPosition = CommitInfoPosition.RightwardFromList;
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.Width = 1280;
        window.Height = 800;
        BrowseWindows.Pump();

        window.MainSplitContainer.ColumnDefinitions[0].Width = new GridLength(900);
        BrowseWindows.Pump();

        double area = window.RevisionsSplitContainer.Bounds.Width;
        area.Should().BeLessThan(507 + 6 + SplitterDefinition.DefaultMinSize, "the scenario must need the clamp");
        window.RevisionsSplitContainer.ColumnDefinitions[0].ActualWidth.Should().BeGreaterThanOrEqualTo(SplitterDefinition.DefaultMinSize);
        window.RevisionsSplitContainer.ColumnDefinitions[2].ActualWidth.Should().BeLessThanOrEqualTo(area - 6 - SplitterDefinition.DefaultMinSize);
    }

    // GE-012-D5 neighbour: shrunk and grown again, the fixed side is never below its own minimum and the window keeps
    // both sides inside it.
    [AvaloniaTest]
    public void AC2_ShrunkThenGrownAgain_BothSidesStayInsideTheWindow()
    {
        _windows.Settings.Splitters["MainSplitContainer"] = new SplitterState(1200, 400, false, false);
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.Width = 1280;
        BrowseWindows.Pump();
        window.Width = 300;
        BrowseWindows.Pump();

        window.Width = 1280;
        BrowseWindows.Pump();

        double left = window.MainSplitContainer.ColumnDefinitions[0].ActualWidth;
        left.Should().BeGreaterThanOrEqualTo(192, "the left panel's Designer minimum");
        (left + 6 + window.MainSplitContainer.ColumnDefinitions[2].ActualWidth).Should().BeApproximately(window.MainSplitContainer.Bounds.Width, 1);
    }

    // Keyboard regression (F1/F2): outside menu mode Ctrl+Tab is still FocusNextTab and Ctrl+Shift+Tab FocusPrevTab.
    [AvaloniaTest]
    public void AC3_CtrlTabWithTheGridFocused_StillSelectsTheNextAndPreviousTab()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();
        object? first = window.CommitInfoTabControl.SelectedItem;

        Press(window, KeyGesture.Parse("Ctrl+Tab"));
        object? second = window.CommitInfoTabControl.SelectedItem;
        Press(window, KeyGesture.Parse("Ctrl+Shift+Tab"));

        second.Should().NotBeSameAs(first);
        window.CommitInfoTabControl.SelectedItem.Should().BeSameAs(first);
        Focused(window).Should().BeSameAs(window.RevisionGrid);
    }

    // Keyboard regression: in the filter box (focused with Ctrl+E, not menu mode) Ctrl+Tab is the WinForms FocusNextTab
    // hotkey, as in WinForms (ToolStrip keyboard mode starts only from the menu bar); it does not jump to another toolbar.
    [AvaloniaTest]
    public void AC3_CtrlTabInTheFilterBoxOutsideMenuMode_SelectsTheNextTab()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();
        Press(window, KeyGesture.Parse("Ctrl+E"));
        object? first = window.CommitInfoTabControl.SelectedItem;

        Press(window, KeyGesture.Parse("Ctrl+Tab"));

        window.CommitInfoTabControl.SelectedItem.Should().NotBeSameAs(first);
    }

    // Keyboard regression: F10 then Esc closes the menu bar, gives the focus back to the grid, and hotkeys work again.
    [AvaloniaTest]
    public void AC3_F10ThenEsc_ReturnsToTheGridAndHotkeysWork()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();

        Press(window, KeyGesture.Parse("F10"));
        window.mainMenuStrip.IsOpen.Should().BeTrue();
        Press(window, KeyGesture.Parse("Escape"));
        Press(window, KeyGesture.Parse("Escape"));

        window.mainMenuStrip.IsOpen.Should().BeFalse();
        Press(window, KeyGesture.Parse("Ctrl+Alt+C"));
        _windows.ViewModel!.IsLeftPanelVisible.Should().BeFalse();
        window.IsVisible.Should().BeTrue();
    }

    // Keyboard regression (G1, R7): Tab from the revision grid never lands on a menu item or a toolbar item.
    [AvaloniaTest]
    public void AC3_TabFromTheGrid_NeverReachesTheMenuOrToolbars()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();
        List<object?> stops = [];

        for (int i = 0; i < 12; i++)
        {
            Press(window, KeyGesture.Parse("Tab"));
            stops.Add(Focused(window));
        }

        stops.Should().NotContain(stop => stop is MenuItem || ToolStrip.Of(stop) != null);
        stops.Should().Contain(window.RevisionGrid, "Tab cycles back to the grid");
    }

    // GE-012-D17 class: on macOS the next/previous tab keys stay ⌃Tab / ⌃⇧Tab (S4) and must reach the window too.
    [AvaloniaTest]
    public void AC3_MacOS_ControlTabWithTheGridFocused_SelectsTheNextAndPreviousTab()
    {
        FormBrowse window = _windows.Open(_macOS, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();
        object? first = window.CommitInfoTabControl.SelectedItem;

        Press(window, KeyGesture.Parse("Ctrl+Tab"));
        object? second = window.CommitInfoTabControl.SelectedItem;
        Press(window, KeyGesture.Parse("Ctrl+Shift+Tab"));

        second.Should().NotBeSameAs(first);
        window.CommitInfoTabControl.SelectedItem.Should().BeSameAs(first);
    }

    // ---- Re-test 3 (G11/G12): neighbours of GE-012-D17 and the keyboard rework at 45fc76d09 ----

    private static IEnumerable<TestCaseData> TabHotkeyFocusPlaces()
    {
        foreach (bool macOS in new[] { false, true })
        {
            foreach (string place in new[] { "grid", "leftPanel", "tabHeader" })
            {
                yield return new TestCaseData(macOS, place).SetArgDisplayNames(macOS ? "macOS" : "Linux", place);
            }
        }
    }

    // GE-012-D17 class: Ctrl+Tab (⌃Tab on macOS) cycles through every visible tab and wraps to the first, wherever the
    // focus is outside menu mode (grid, left panel, a tab header); Ctrl+Shift+Tab goes back from the first to the last.
    [AvaloniaTest]
    [TestCaseSource(nameof(TabHotkeyFocusPlaces))]
    public void AC3_CtrlTab_CyclesAndWrapsThroughEveryVisibleTab(bool macOS, string place)
    {
        FormBrowse window = _windows.Open(macOS ? _macOS : _linux, BrowseWindows.SampleRepository);
        List<TabItem> visible = [.. window.CommitInfoTabControl.Items.OfType<TabItem>().Where(tab => tab.IsVisible)];
        Control focus = place switch
        {
            "grid" => window.RevisionGrid,
            "leftPanel" => window.repoObjectsTree,
            _ => visible[0],
        };
        window.CommitInfoTabControl.SelectedItem = visible[0];
        focus.Focus();
        List<object?> selected = [];

        for (int i = 0; i < visible.Count; i++)
        {
            Press(window, KeyGesture.Parse("Ctrl+Tab"));
            selected.Add(window.CommitInfoTabControl.SelectedItem);
        }

        selected.Should().Equal([.. visible.Skip(1), visible[0]]);
        Press(window, KeyGesture.Parse("Ctrl+Shift+Tab"));
        window.CommitInfoTabControl.SelectedItem.Should().BeSameAs(visible[^1]);
        window.mainMenuStrip.IsOpen.Should().BeFalse();
        MessageCount().Should().Be(0);
    }

    // GE-012-D17 neighbour: on the Dashboard (no tabs) Ctrl+Tab does nothing and does not throw.
    [AvaloniaTest]
    public void AC3_CtrlTabOnTheDashboard_DoesNothing()
    {
        FormBrowse window = _windows.Open(_linux, repository: null);

        Press(window, KeyGesture.Parse("Ctrl+Tab"));

        _windows.ViewModel!.IsDashboard.Should().BeTrue();
        MessageCount().Should().Be(0);
    }

    // GE-012-D17 neighbour: plain Tab and Shift+Tab still move the focus (the Tab hotkeys run first, but only with Ctrl).
    [AvaloniaTest]
    public void AC3_PlainTabAndShiftTab_StillMoveTheFocus()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();
        object? tab = window.CommitInfoTabControl.SelectedItem;

        Press(window, KeyGesture.Parse("Tab"));
        Focused(window).Should().NotBeSameAs(window.RevisionGrid);
        Press(window, KeyGesture.Parse("Shift+Tab"));

        Focused(window).Should().BeSameAs(window.RevisionGrid);
        window.CommitInfoTabControl.SelectedItem.Should().BeSameAs(tab);
    }

    // Menus from the keyboard (GE-012-D15 neighbour): F10, → moves to the next visible menu, ↓ opens it with its first
    // item, Esc twice leaves menu mode.
    [AvaloniaTest]
    public void AC3_F10ArrowsAndEsc_WalkTheMenuBar()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();
        List<MenuItem> topLevel = [.. window.mainMenuStrip.Items.OfType<MenuItem>().Where(item => item.IsVisible)];

        Press(window, KeyGesture.Parse("F10"));
        Focused(window).Should().BeSameAs(topLevel[0]);
        Press(window, KeyGesture.Parse("Right"));
        Focused(window).Should().BeSameAs(topLevel[1]);
        Press(window, KeyGesture.Parse("Down"));
        topLevel[1].IsSubMenuOpen.Should().BeTrue();

        Press(window, KeyGesture.Parse("Escape"));
        Press(window, KeyGesture.Parse("Escape"));

        topLevel[1].IsSubMenuOpen.Should().BeFalse();
        window.mainMenuStrip.IsOpen.Should().BeFalse();
    }
}
