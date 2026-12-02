using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using GitCommands.Settings;
using GitExtensions.Extensibility.UI;
using GitUI.Avalonia.CommandsDialogs;
using GitUI.Avalonia.Hotkey;
using GitUI.Avalonia.Platform;
using GitUI.AvaloniaTests.Helpers;
using GitUI.CommandsDialogs;
using GitUI.UserControls.RevisionGrid;
using NSubstitute;

namespace GitUI.AvaloniaTests.Hotkey;

/// <summary>
///  GE-012 AC3: every hotkey command of the main window and the revision grid has the WinForms default on Linux
///  (<c>Reference/FormBrowse.hotkeys.txt</c>) and the §7.1/D46 gesture on macOS; key presses run their commands, after
///  the text-edit guard and with the revision-grid scope of D56; on macOS each command has one path (S5).
/// </summary>
[TestFixture]
public sealed class HotkeyTests
{
    private const string FormBrowseOwner = "FormBrowse";
    private const string RevisionGridOwner = "RevisionGridControl";

    // The fixture's marker of a command without a default gesture.
    private const string NoDefault = "-";

    private static readonly DesktopEnvironment _linux = new(DesktopPlatform.Linux);
    private static readonly DesktopEnvironment _macOS = new(DesktopPlatform.MacOS);

    // §7.1 and D46: the macOS gestures that are not the ⌘ form of the WinForms default.
    private static readonly Dictionary<(string Owner, string Command), string> _macOSExceptions = new()
    {
        [(FormBrowseOwner, "Commit")] = "Meta+Enter",
        [(FormBrowseOwner, "MergeBranches")] = "Meta+Shift+M",
        [(FormBrowseOwner, "CheckoutBranch")] = "Meta+Alt+OemPeriod",
        [(FormBrowseOwner, "GitBash")] = "Meta+Alt+T",
        [(FormBrowseOwner, "GoToParent")] = "Meta+OemOpenBrackets",
        [(FormBrowseOwner, "GoToChild")] = "Meta+OemCloseBrackets",
        [(RevisionGridOwner, "GoToParent")] = "Meta+OemOpenBrackets",
        [(RevisionGridOwner, "GoToChild")] = "Meta+OemCloseBrackets",

        // ⌘Tab is the app switcher: the next/previous tab keep Control (S4).
        [(FormBrowseOwner, "FocusNextTab")] = "Ctrl+Tab",
        [(FormBrowseOwner, "FocusPrevTab")] = "Ctrl+Shift+Tab",

        // D85: the grid toggles that collided with Git bash ⌥⌘T and Merge branches ⇧⌘M.
        [(RevisionGridOwner, "ToggleShowTags")] = "Ctrl+Meta+T",
        [(RevisionGridOwner, "ToggleHideMergeCommits")] = "Ctrl+Meta+M",
    };

    private BrowseWindows _windows = null!;

    [SetUp]
    public void SetUp() => _windows = new BrowseWindows();

    [TearDown]
    public void TearDown() => _windows.Close();

    private static IEnumerable<(string Owner, string Command, string Gesture)> Reference()
        => File.ReadLines(Path.Join(AppContext.BaseDirectory, "CommandsDialogs", "Reference", "FormBrowse.hotkeys.txt"))
            .Where(line => !line.StartsWith('#') && line.Length > 0)
            .Select(line => line.Split('\t'))
            .Select(parts => (parts[0], parts[1], parts[2] == NoDefault ? string.Empty : parts[2]));

    private static HotkeyDefinition Definition(string owner, string command)
        => owner == FormBrowseOwner ? FormBrowseHotkeys.Get(Enum.Parse<FormBrowseCommand>(command)) : RevisionGridHotkeys.Find(Enum.Parse<RevisionGridCommand>(command))!;

    private static IEnumerable<HotkeyDefinition> Definitions(string owner)
        => owner == FormBrowseOwner ? FormBrowseHotkeys.All : RevisionGridHotkeys.All;

    [Test]
    public void Every_WinForms_command_should_be_defined_and_nothing_else()
    {
        foreach (string owner in new[] { FormBrowseOwner, RevisionGridOwner })
        {
            Definitions(owner).Select(definition => definition.Command.ToString()).Should().BeEquivalentTo(
                Reference().Where(hotkey => hotkey.Owner == owner).Select(hotkey => hotkey.Command), owner);
        }
    }

    [Test]
    public void On_Linux_every_command_should_have_its_WinForms_default()
    {
        foreach ((string owner, string command, string gesture) in Reference())
        {
            Definition(owner, command).Resolve(_linux).Should().Be(gesture.Length == 0 ? null : KeyGesture.Parse(gesture), $"{owner}.{command}");
        }
    }

    [Test]
    public void On_macOS_every_command_should_have_the_command_key_or_its_listed_exception()
    {
        foreach ((string owner, string command, string gesture) in Reference())
        {
            KeyGesture? expected = _macOSExceptions.TryGetValue((owner, command), out string? exception)
                ? KeyGesture.Parse(exception)
                : gesture.Length == 0 ? null : CommandKey(KeyGesture.Parse(gesture));
            Definition(owner, command).Resolve(_macOS).Should().Be(expected, $"{owner}.{command}");
        }

        static KeyGesture CommandKey(KeyGesture gesture)
            => gesture.KeyModifiers.HasFlag(KeyModifiers.Control)
                ? new KeyGesture(gesture.Key, (gesture.KeyModifiers & ~KeyModifiers.Control) | KeyModifiers.Meta)
                : gesture;
    }

    [Test]
    public void On_macOS_no_main_window_gesture_should_be_a_reserved_system_shortcut()
    {
        KeyGesture[] reserved = [KeyGesture.Parse("Meta+Space"), KeyGesture.Parse("Meta+Tab"), KeyGesture.Parse("Meta+M"), KeyGesture.Parse("Meta+H"), KeyGesture.Parse("Meta+OemPeriod")];

        FormBrowseHotkeys.All.Select(definition => definition.Resolve(_macOS)).OfType<KeyGesture>().Should().NotContain(reserved);
    }

    [Test]
    public void Menu_shortcuts_should_be_the_WinForms_ShortcutKeys()
    {
        FormBrowseHotkeys.Get(FormBrowseMenuShortcut.Exit).Resolve(_linux).Should().Be(KeyGesture.Parse("Ctrl+Q"));
        FormBrowseHotkeys.Get(FormBrowseMenuShortcut.FileExplorer).Resolve(_linux).Should().Be(KeyGesture.Parse("Ctrl+Shift+O"));
        FormBrowseHotkeys.Get(FormBrowseMenuShortcut.GitCommandLog).Resolve(_linux).Should().Be(KeyGesture.Parse("F12"));
    }

    [TestCase("Ctrl+Shift+P", false, "Ctrl+Shift+P")]
    [TestCase("Ctrl+OemPeriod", false, "Ctrl+.")]
    [TestCase("Ctrl+D1", false, "Ctrl+1")]
    [TestCase("Meta+Shift+P", true, "⇧⌘P")]
    [TestCase("Meta+Enter", true, "⌘↩")]
    [TestCase("Ctrl+Alt+Shift+Meta+Up", true, "⌃⌥⇧⌘↑")]
    public void Shortcut_text_should_use_the_platform_notation(string gesture, bool macOS, string text)
    {
        GestureText.Format(KeyGesture.Parse(gesture), macOS ? _macOS : _linux).Should().Be(text);
    }

    [Test]
    public void A_tooltip_should_end_with_its_shortcut_after_a_no_break_space()
    {
        string tip = GestureText.WithShortcut("Commit", KeyGesture.Parse("Ctrl+Space"), _linux);

        tip.Should().Be("Commit (Ctrl+Space)");
        GestureText.WithShortcut(tip, KeyGesture.Parse("Meta+Enter"), _macOS).Should().Be("Commit (⌘↩)");
        GestureText.WithShortcut(tip, null, _linux).Should().Be("Commit");
    }

    [TestCase(Key.A, KeyModifiers.Control, true)]
    [TestCase(Key.Z, KeyModifiers.Control, true)]
    [TestCase(Key.Up, KeyModifiers.Control, true)]
    [TestCase(Key.Down, KeyModifiers.Control | KeyModifiers.Shift, true)]
    [TestCase(Key.Back, KeyModifiers.Control, true)]
    [TestCase(Key.K, KeyModifiers.None, true)]
    [TestCase(Key.Space, KeyModifiers.Control, false)]
    [TestCase(Key.O, KeyModifiers.Control, false)]
    [TestCase(Key.F8, KeyModifiers.None, false)]
    [TestCase(Key.Up, KeyModifiers.Control | KeyModifiers.Alt, false)]
    public void Linux_text_edit_keys_should_be_the_WinForms_ones_and_the_Ctrl_arrows(Key key, KeyModifiers modifiers, bool editsText)
    {
        TextEditKeys.IsTextEditKey(key, modifiers, _linux).Should().Be(editsText);
    }

    [TestCase(Key.Up, KeyModifiers.Meta, true)]
    [TestCase(Key.Down, KeyModifiers.Meta | KeyModifiers.Shift, true)]
    [TestCase(Key.X, KeyModifiers.Meta, true)]
    [TestCase(Key.Left, KeyModifiers.Alt, true)]
    [TestCase(Key.Back, KeyModifiers.Alt, true)]
    [TestCase(Key.Enter, KeyModifiers.Meta, false)]
    [TestCase(Key.OemOpenBrackets, KeyModifiers.Meta, false)]
    [TestCase(Key.Up, KeyModifiers.Meta | KeyModifiers.Alt, false)]
    public void MacOS_text_edit_keys_should_be_the_D56_ones(Key key, KeyModifiers modifiers, bool editsText)
    {
        TextEditKeys.IsTextEditKey(key, modifiers, _macOS).Should().Be(editsText);
    }

    [AvaloniaTest]
    public void A_hotkey_should_run_its_window_command()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        window.KeyPressQwerty(PhysicalKey.C, RawInputModifiers.Control | RawInputModifiers.Alt);
        _windows.ViewModel!.IsLeftPanelVisible.Should().BeFalse();

        window.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.Control);
        _windows.ViewModel.IsDashboard.Should().BeTrue();
    }

    [AvaloniaTest]
    public void A_hotkey_of_a_command_that_is_not_ported_should_say_so_with_its_menu_text()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.Control);

        NotPortedShown("Commit...");
    }

    [AvaloniaTest]
    public void A_revision_grid_hotkey_should_work_in_the_window_as_in_WinForms()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.repoObjectsTree.Focus();

        // Ctrl+Shift+U (show current branch only) is not a text-editing key, so it works from anywhere. Ctrl+Shift+A is one
        // under WinForms' rule (Shift ignored, Ctrl+A), so it only works with the grid focused (sanity I2).
        window.KeyPressQwerty(PhysicalKey.U, RawInputModifiers.Control | RawInputModifiers.Shift);
        window.KeyPressQwerty(PhysicalKey.A, RawInputModifiers.Control | RawInputModifiers.Shift);

        NotPortedShown("Show current branch only");
        NotPortedShown("Show all branches", times: 0);
    }

    [AvaloniaTest]
    public void On_Linux_text_editing_keys_in_the_filter_box_should_start_no_command()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        FilterTextBox(window).Focus();

        window.KeyPressQwerty(PhysicalKey.ArrowUp, RawInputModifiers.Control);
        window.KeyPressQwerty(PhysicalKey.A, RawInputModifiers.Control);
        window.KeyPressQwerty(PhysicalKey.X, RawInputModifiers.Control);

        NoMessageShown();
    }

    [AvaloniaTest]
    public void On_Linux_push_should_run_from_the_revision_grid()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.RevisionGrid.Focus();

        window.KeyPressQwerty(PhysicalKey.ArrowUp, RawInputModifiers.Control);

        NotPortedShown("Push...");
    }

    [AvaloniaTest]
    public void On_macOS_command_arrows_in_the_filter_box_should_move_the_caret_not_push()
    {
        FormBrowse window = _windows.Open(_macOS, BrowseWindows.SampleRepository);
        FilterTextBox(window).Focus();

        window.KeyPressQwerty(PhysicalKey.ArrowUp, RawInputModifiers.Meta);
        window.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.Meta | RawInputModifiers.Shift);
        window.KeyPressQwerty(PhysicalKey.X, RawInputModifiers.Meta);

        NoMessageShown();
    }

    [AvaloniaTest]
    public void On_macOS_the_grid_only_commands_should_run_only_with_the_revision_grid_focused()
    {
        FormBrowse window = _windows.Open(_macOS, BrowseWindows.SampleRepository);
        window.repoObjectsTree.Focus();

        window.KeyPressQwerty(PhysicalKey.ArrowUp, RawInputModifiers.Meta);
        window.KeyPressQwerty(PhysicalKey.X, RawInputModifiers.Meta);
        NoMessageShown();

        window.RevisionGrid.Focus();
        window.KeyPressQwerty(PhysicalKey.ArrowUp, RawInputModifiers.Meta);
        window.KeyPressQwerty(PhysicalKey.X, RawInputModifiers.Meta);

        NotPortedShown("Push...");
        NotPortedShown("CreateFixupCommit");
    }

    [AvaloniaTest]
    public void On_macOS_each_menu_command_should_have_exactly_one_path()
    {
        // S5: a command with a key equivalent in the native menu is run by it, so the dispatcher leaves it alone; a
        // command that belongs to the grid (D56) has no key equivalent and is the dispatcher's only (D77).
        FormBrowse window = _windows.Open(_macOS, BrowseWindows.SampleRepository);
        HotkeyDispatcher dispatcher = window.Hotkeys;

        foreach ((string itemName, Enum command) in FormBrowseHotkeys.MenuItemCommands)
        {
            // Only the menu bar is exported; toolbar drop-downs stay with the dispatcher (Stash: ⌥⌘↑).
            MenuItem? item = window.mainMenuStrip.GetLogicalDescendants().OfType<MenuItem>().FirstOrDefault(menuItem => menuItem.Name == itemName);
            if (item is null || FormBrowse.MovedToAppMenu.Contains(itemName))
            {
                continue;
            }

            bool native = dispatcher.HandledByNativeMenu.Contains(command);
            bool gridOnly = FormBrowseHotkeys.IsRevisionGridOnly(command, _macOS);
            bool hasGesture = FormBrowseHotkeys.Get(command).Resolve(_macOS) is not null;
            (native || gridOnly || !hasGesture).Should().BeTrue(itemName);
            (native && gridOnly).Should().BeFalse(itemName);
        }

        dispatcher.HandledByNativeMenu.Should().Contain(FormBrowseCommand.Commit).And.Contain(FormBrowseCommand.OpenSettings)
            .And.NotContain(FormBrowseCommand.PullOrFetch).And.NotContain(FormBrowseCommand.Push).And.NotContain(FormBrowseCommand.Stash);

        // ⌘↩ is the native menu's: the dispatcher does not run it a second time.
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.Meta);
        NoMessageShown();
    }

    private static TextBox FilterTextBox(FormBrowse window)
        => window.tstxtRevisionFilter.GetVisualDescendants().OfType<TextBox>().First();

    private void NotPortedShown(string command, int times = 1)
        => _windows.MessageBoxes.Received(times).ShowAsync(Arg.Any<object?>(), NotPorted.Message(command), Arg.Any<string>(), MessageBoxButtons.OK, MessageBoxIcon.Information, Arg.Any<MessageBoxResult>(), Arg.Any<bool>());

    private void NoMessageShown()
        => _windows.MessageBoxes.DidNotReceiveWithAnyArgs().ShowAsync(default, default!, default!, default, default, default, default);
}
