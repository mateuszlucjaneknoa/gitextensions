using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using GitCommands.Settings;
using GitUI.Avalonia.CommandsDialogs;
using GitUI.Avalonia.Controls;
using GitUI.Avalonia.Hotkey;
using GitUI.Avalonia.Platform;
using GitUI.AvaloniaTests.Helpers;
using Point = Avalonia.Point;

namespace GitUI.AvaloniaTests.CommandsDialogs;

/// <summary>
///  The keyboard fixes of the third review round: the menus from the keyboard (GE-012-D15), empty toolbar drop-downs
///  (D16), the menu/toolbar cycle on macOS (sanity R3), and every hotkey on Tab or an arrow key reaching the hotkeys
///  (GE-012-D17, G12).
/// </summary>
[TestFixture]
public sealed class FormBrowseKeyboardTests
{
    private const int MaxSteps = 30;

    private static readonly DesktopEnvironment _linux = new(DesktopPlatform.Linux);
    private static readonly DesktopEnvironment _macOS = new(DesktopPlatform.MacOS);

    private static readonly Key[] _navigationKeys = [Key.Tab, Key.Left, Key.Right, Key.Up, Key.Down, Key.Home, Key.End, Key.PageUp, Key.PageDown];

    private BrowseWindows _windows = null!;

    [SetUp]
    public void SetUp() => _windows = new BrowseWindows();

    [TearDown]
    public void TearDown() => _windows.Close();

    private static object? Focused(Window window) => window.FocusManager?.GetFocusedElement();

    private static void Press(Window window, PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        window.KeyPressQwerty(key, modifiers);
        BrowseWindows.Pump();
    }

    private static void Press(Window window, KeyGesture gesture)
    {
        window.KeyPress(gesture.Key, (RawInputModifiers)gesture.KeyModifiers, PhysicalKey.None, keySymbol: null);
        BrowseWindows.Pump();
        window.KeyRelease(gesture.Key, (RawInputModifiers)gesture.KeyModifiers, PhysicalKey.None, keySymbol: null);
        BrowseWindows.Pump();
    }

    private static void RightUntil(Window window, Control target)
    {
        for (int i = 0; i < MaxSteps && Focused(window) != target; i++)
        {
            Press(window, PhysicalKey.ArrowRight);
        }

        Focused(window).Should().BeSameAs(target);
    }

    private static void FocusedItemShouldBeIn(Window window, MenuItem menu)
    {
        MenuItem item = Focused(window).Should().BeAssignableTo<MenuItem>().Subject;
        menu.IsLogicalAncestorOf(item).Should().BeTrue($"the focused {item.Name} should be an item of {menu.Name}");
        menu.IsSubMenuOpen.Should().BeTrue();
    }

    // ---- GE-012-D15: the menus from the keyboard ----

    [AvaloniaTest]
    [TestCase(PhysicalKey.ArrowDown)]
    [TestCase(PhysicalKey.Enter)]
    public void F10_then_Down_or_Enter_should_focus_an_item_of_the_first_menu(PhysicalKey key)
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        Press(window, PhysicalKey.F10);
        Press(window, key);

        FocusedItemShouldBeIn(window, window.fileToolStripMenuItem);
        window.mainMenuStrip.IsOpen.Should().BeTrue();
    }

    [AvaloniaTest]
    public void F10_Right_Down_should_focus_an_item_of_the_Repository_menu()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        Press(window, PhysicalKey.F10);
        Press(window, PhysicalKey.ArrowRight);
        Press(window, PhysicalKey.ArrowDown);

        FocusedItemShouldBeIn(window, window.repositoryToolStripMenuItem);
    }

    [AvaloniaTest]
    public void Alt_C_then_Down_should_focus_an_item_of_the_Commands_menu()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        Press(window, PhysicalKey.C, RawInputModifiers.Alt);
        window.commandsToolStripMenuItem.IsSubMenuOpen.Should().BeTrue();
        Press(window, PhysicalKey.ArrowDown);

        FocusedItemShouldBeIn(window, window.commandsToolStripMenuItem);
    }

    [AvaloniaTest]
    public void A_click_on_Commands_then_Down_should_focus_an_item_of_the_Commands_menu()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        MenuItem commands = window.commandsToolStripMenuItem;
        Point centre = commands.TranslatePoint(new Point(commands.Bounds.Width / 2, commands.Bounds.Height / 2), window)!.Value;

        window.MouseDown(centre, MouseButton.Left);
        window.MouseUp(centre, MouseButton.Left);
        BrowseWindows.Pump();
        Press(window, PhysicalKey.ArrowDown);

        FocusedItemShouldBeIn(window, commands);
    }

    [AvaloniaTest]
    public void Down_in_a_submenu_should_move_to_the_next_item_and_Esc_close_it()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        Press(window, PhysicalKey.F10);
        Press(window, PhysicalKey.ArrowDown);
        object? first = Focused(window);

        Press(window, PhysicalKey.ArrowDown);

        FocusedItemShouldBeIn(window, window.fileToolStripMenuItem);
        Focused(window).Should().NotBeSameAs(first);
        Press(window, PhysicalKey.Escape);
        window.fileToolStripMenuItem.IsSubMenuOpen.Should().BeFalse();
    }

    // ---- GE-012-D16: empty toolbar drop-downs ----

    [AvaloniaTest]
    [TestCase(PhysicalKey.ArrowDown, RawInputModifiers.None)]
    [TestCase(PhysicalKey.ArrowDown, RawInputModifiers.Alt)]
    [TestCase(PhysicalKey.F4, RawInputModifiers.None)]
    public void An_empty_drop_down_should_not_open_from_the_keyboard(PhysicalKey key, RawInputModifiers modifiers)
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        SplitButton worktrees = window.toolStripWorktrees;
        ToolStrip.HasDropDown(worktrees).Should().BeFalse("the worktree list is not filled yet");
        Press(window, PhysicalKey.F10);
        Press(window, PhysicalKey.Tab, RawInputModifiers.Control);
        RightUntil(window, worktrees);

        Press(window, key, modifiers);

        worktrees.Flyout!.IsOpen.Should().BeFalse();
        Focused(window).Should().BeSameAs(worktrees);
    }

    [AvaloniaTest]
    public void Esc_should_close_an_empty_drop_down_opened_by_the_pointer()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();
        window.toolStripWorktrees.Flyout!.ShowAt(window.toolStripWorktrees);
        BrowseWindows.Pump();
        window.toolStripWorktrees.Flyout.IsOpen.Should().BeTrue();

        Press(window, PhysicalKey.Escape);

        window.toolStripWorktrees.Flyout.IsOpen.Should().BeFalse();
    }

    [AvaloniaTest]
    public void Esc_should_close_an_open_drop_down()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        Press(window, PhysicalKey.F10);
        Press(window, PhysicalKey.Tab, RawInputModifiers.Control);
        RightUntil(window, window.toolStripButtonPull);
        Press(window, PhysicalKey.ArrowDown);
        window.toolStripButtonPull.Flyout!.IsOpen.Should().BeTrue();

        Press(window, PhysicalKey.Escape);

        window.toolStripButtonPull.Flyout.IsOpen.Should().BeFalse();
    }

    // ---- Sanity R3: macOS has no menu bar in the window ----

    [AvaloniaTest]
    public void On_macOS_Ctrl_Tab_past_the_last_toolbar_should_wrap_round_without_opening_the_menu()
    {
        FormBrowse window = _windows.Open(_macOS, BrowseWindows.SampleRepository);
        window.tsbtnAdvancedFilter.Focus(NavigationMethod.Directional);
        BrowseWindows.Pump();

        Press(window, PhysicalKey.Tab, RawInputModifiers.Control);

        Focused(window).Should().BeSameAs(window.RefreshButton);
        window.mainMenuStrip.IsOpen.Should().BeFalse();

        Press(window, PhysicalKey.Tab, RawInputModifiers.Control | RawInputModifiers.Shift);
        Focused(window).Should().BeSameAs(window.tsbtnAdvancedFilter);
        window.mainMenuStrip.IsOpen.Should().BeFalse();
    }

    [AvaloniaTest]
    public void Ctrl_Tab_from_the_last_toolbar_should_return_to_the_menu_bar()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        Press(window, PhysicalKey.F10);
        Press(window, PhysicalKey.Tab, RawInputModifiers.Control);
        Press(window, PhysicalKey.Tab, RawInputModifiers.Control);
        Focused(window).Should().BeSameAs(window.tsbtnAdvancedFilter);

        Press(window, PhysicalKey.Tab, RawInputModifiers.Control);

        window.mainMenuStrip.IsOpen.Should().BeTrue();
        Focused(window).Should().BeSameAs(window.fileToolStripMenuItem);
    }

    // ---- GE-012-D17, G12: no hotkey on Tab or an arrow key is swallowed before the hotkeys ----

    [AvaloniaTest]
    [TestCase(DesktopPlatform.Linux)]
    [TestCase(DesktopPlatform.MacOS)]
    public void Every_hotkey_on_Tab_or_an_arrow_key_should_reach_the_hotkeys_from_the_grid(DesktopPlatform platform)
    {
        DesktopEnvironment environment = new(platform);
        FormBrowse window = _windows.Open(environment, BrowseWindows.SampleRepository);
        List<Enum> ran = [];
        List<HotkeyBinding> expected = [];
        foreach (Control owner in new Control[] { window, window.RevisionGrid })
        {
            HotkeySet set = HotkeyDispatcher.GetHotkeys(owner)!;
            HotkeyDispatcher.SetHotkeys(owner, new HotkeySet(set.Bindings.Select(binding => binding with { Execute = () => Record(binding.Command) })));
            expected.AddRange(set.Bindings.Where(binding => _navigationKeys.Contains(binding.Gesture.Key)
                && !(environment.IsMacOS && window.Hotkeys.HandledByNativeMenu.Contains(binding.Command))));
        }

        bool Record(Enum command)
        {
            ran.Add(command);
            return true;
        }

        expected.Should().Contain(binding => binding.Gesture.Key == Key.Tab, "the tab hotkeys are the class that was swallowed");
        foreach (HotkeyBinding binding in expected)
        {
            window.RevisionGrid.Focus();
            BrowseWindows.Pump();
            ran.Clear();

            Press(window, binding.Gesture);

            ran.Should().Equal([binding.Command], $"{binding.Gesture} should run {binding.Command} once");
        }
    }

    // ---- GE-012-D18: ending menu mode returns the focus to where it was ----

    private static void MenuModeShouldHaveEndedWithFocusOn(Window window, IInputElement expected)
    {
        ((FormBrowse)window).mainMenuStrip.IsOpen.Should().BeFalse();
        Focused(window).Should().BeSameAs(expected);
    }

    private static void TabShouldKeepMoving(Window window)
    {
        List<object?> visited = [];
        for (int i = 0; i < 4; i++)
        {
            Press(window, PhysicalKey.Tab);
            visited.Add(Focused(window));
        }

        visited.Distinct().Count().Should().BeGreaterThan(2, "Tab should keep moving on after the menu closed");
        visited.Should().NotContain(item => item is MenuItem);
    }

    [AvaloniaTest]
    public void Alt_C_Esc_Esc_then_Tab_should_cycle_left_panel_grid_and_Commit_tab()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();
        BrowseWindows.Pump();

        Press(window, PhysicalKey.C, RawInputModifiers.Alt);
        Press(window, PhysicalKey.Escape);
        Press(window, PhysicalKey.Escape);

        MenuModeShouldHaveEndedWithFocusOn(window, window.RevisionGrid);
        TabShouldKeepMoving(window);
    }

    [AvaloniaTest]
    public void F10_Right_x4_Down_x2_Esc_Esc_should_restore_the_focus()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();
        BrowseWindows.Pump();

        Press(window, PhysicalKey.F10);
        for (int i = 0; i < 4; i++)
        {
            Press(window, PhysicalKey.ArrowRight);
        }

        Press(window, PhysicalKey.ArrowDown);
        Press(window, PhysicalKey.ArrowDown);
        Press(window, PhysicalKey.Escape);
        Press(window, PhysicalKey.Escape);

        MenuModeShouldHaveEndedWithFocusOn(window, window.RevisionGrid);
        TabShouldKeepMoving(window);
    }

    [AvaloniaTest]
    public void F10_then_Esc_should_restore_the_focus()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();
        BrowseWindows.Pump();

        Press(window, PhysicalKey.F10);
        Press(window, PhysicalKey.Escape);

        MenuModeShouldHaveEndedWithFocusOn(window, window.RevisionGrid);
    }

    [AvaloniaTest]
    public void Alt_C_then_Esc_should_close_the_drop_down_and_a_second_Esc_restore_the_focus()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();
        BrowseWindows.Pump();

        Press(window, PhysicalKey.C, RawInputModifiers.Alt);
        Press(window, PhysicalKey.Escape);
        window.commandsToolStripMenuItem.IsSubMenuOpen.Should().BeFalse();
        Press(window, PhysicalKey.Escape);

        MenuModeShouldHaveEndedWithFocusOn(window, window.RevisionGrid);
    }

    [AvaloniaTest]
    public void A_click_on_Commands_then_Esc_should_restore_the_focus()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();
        BrowseWindows.Pump();
        MenuItem commands = window.commandsToolStripMenuItem;
        Point centre = commands.TranslatePoint(new Point(commands.Bounds.Width / 2, commands.Bounds.Height / 2), window)!.Value;

        window.MouseDown(centre, MouseButton.Left);
        window.MouseUp(centre, MouseButton.Left);
        BrowseWindows.Pump();
        Press(window, PhysicalKey.Escape);
        Press(window, PhysicalKey.Escape);

        MenuModeShouldHaveEndedWithFocusOn(window, window.RevisionGrid);
    }

    [AvaloniaTest]
    public void Running_a_menu_command_should_restore_the_focus()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();
        BrowseWindows.Pump();
        int clicks = 0;
        Press(window, PhysicalKey.C, RawInputModifiers.Alt);
        Press(window, PhysicalKey.ArrowDown);
        MenuItem item = Focused(window).Should().BeAssignableTo<MenuItem>().Subject;
        item.Command = null;
        item.Click += (_, _) => clicks++;
        Press(window, PhysicalKey.Enter);

        clicks.Should().Be(1);
        MenuModeShouldHaveEndedWithFocusOn(window, window.RevisionGrid);
    }

    // ---- Re-test 4 (G12): neighbours of GE-012-D18 ----

    private static IEnumerable<TestCaseData> TopLevelMnemonics()
    {
        foreach (string key in new[] { "S", "R", "N", "C", "P", "H" })
        {
            yield return new TestCaseData(key).SetArgDisplayNames("Alt+" + key);
        }
    }

    // GE-012-D18 class: whichever top-level menu Alt+letter opens, Esc twice ends menu mode on the old focus and Tab x4 moves on.
    [AvaloniaTest]
    [TestCaseSource(nameof(TopLevelMnemonics))]
    public void Alt_letter_Esc_Esc_then_Tab_should_restore_the_focus_and_keep_moving(string letter)
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();
        BrowseWindows.Pump();

        Press(window, Enum.Parse<PhysicalKey>(letter), RawInputModifiers.Alt);
        window.mainMenuStrip.IsOpen.Should().BeTrue($"Alt+{letter} should open a menu");
        Press(window, PhysicalKey.Escape);
        Press(window, PhysicalKey.Escape);

        MenuModeShouldHaveEndedWithFocusOn(window, window.RevisionGrid);
        TabShouldKeepMoving(window);
    }

    // GE-012-D18 neighbour: a submenu opened from a drop-down; Esc closes the submenu, then the drop-down, then menu mode.
    [AvaloniaTest]
    public void Alt_R_then_a_submenu_then_Esc_x3_should_restore_the_focus()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();
        BrowseWindows.Pump();

        Press(window, PhysicalKey.R, RawInputModifiers.Alt);
        Press(window, PhysicalKey.G);
        Press(window, PhysicalKey.Escape);
        Press(window, PhysicalKey.Escape);
        Press(window, PhysicalKey.Escape);

        MenuModeShouldHaveEndedWithFocusOn(window, window.RevisionGrid);
        TabShouldKeepMoving(window);
    }

    // GE-012-D18 neighbour: menu mode left through the menu/toolbar cycle (F10, Ctrl+Tab into the toolbar), then Esc.
    [AvaloniaTest]
    public void F10_Ctrl_Tab_into_a_toolbar_then_Esc_then_Tab_should_not_stick_on_the_menu_bar()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();
        BrowseWindows.Pump();

        Press(window, PhysicalKey.F10);
        Press(window, PhysicalKey.Tab, RawInputModifiers.Control);
        Press(window, PhysicalKey.Escape);
        window.mainMenuStrip.IsOpen.Should().BeFalse();
        TabShouldKeepMoving(window);
    }

    // GE-012-D18 neighbour: Shift+Tab backwards after menu mode must not stick either.
    [AvaloniaTest]
    public void Alt_C_Esc_Esc_then_Shift_Tab_should_keep_moving_backwards()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();
        BrowseWindows.Pump();

        Press(window, PhysicalKey.C, RawInputModifiers.Alt);
        Press(window, PhysicalKey.Escape);
        Press(window, PhysicalKey.Escape);
        List<object?> visited = [];
        for (int i = 0; i < 4; i++)
        {
            Press(window, PhysicalKey.Tab, RawInputModifiers.Shift);
            visited.Add(Focused(window));
        }

        visited.Distinct().Count().Should().BeGreaterThan(2);
        visited.Should().NotContain(item => item is MenuItem);
    }

    // GE-012-D18 neighbour: on macOS there is no in-window menu; F10 and Alt+letter must not enter menu mode and Tab keeps moving.
    [AvaloniaTest]
    public void On_macOS_F10_and_Alt_C_should_not_open_a_menu_and_Tab_should_keep_moving()
    {
        FormBrowse window = _windows.Open(_macOS, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();
        BrowseWindows.Pump();

        Press(window, PhysicalKey.F10);
        Press(window, PhysicalKey.C, RawInputModifiers.Alt);
        Press(window, PhysicalKey.Escape);

        window.mainMenuStrip.IsOpen.Should().BeFalse();
        Focused(window).Should().BeSameAs(window.RevisionGrid);
        TabShouldKeepMoving(window);
    }
}
