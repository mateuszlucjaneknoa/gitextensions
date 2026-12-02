using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using GitCommands.Settings;
using GitExtensions.Extensibility.Translations;
using GitUI.Avalonia.CommandsDialogs;
using GitUI.Avalonia.Controls;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Translation;
using GitUI.AvaloniaTests.Helpers;
using GitUI.CommandsDialogs;
using GitUI.UserControls.RevisionGrid;

namespace GitUI.AvaloniaTests.CommandsDialogs;

/// <summary>
///  GE-012 AC1: every menu, item, separator and shortcut of the main window matches the WinForms reference dump
///  (<c>Reference/FormBrowse.menu.txt</c>, generated from the reference commit), with the listed differences; and the
///  wording comes from the existing translations.
/// </summary>
[TestFixture]
public sealed class FormBrowseMenuTests
{
    private const string MenuDump = "FormBrowse.menu.txt";
    private const string SeparatorKind = "separator";

    /// <summary>
    ///  Accepted differences from the WinForms menu (dev notes, pull request): Windows-only items are absent, not
    ///  disabled (§7.7, M8): PuTTY and its sub-items, with the separator after it; the telemetry item is absent (D8).
    /// </summary>
    private static readonly HashSet<string> _absent = new(StringComparer.Ordinal)
    {
        "PuTTYToolStripMenuItem", "startAuthenticationAgentToolStripMenuItem", "generateOrImportKeyToolStripMenuItem", "tsmiTelemetryEnabled",
    };

    /// <summary>
    ///  Toolbar items whose WinForms text is set by code, not the Designer (the dump has the Designer value): the
    ///  working-folder button shows the Designer placeholder "WorkingDir" until a repository is loaded, the
    ///  show-branches button the tooltip of its selected item, the reflog and first-parent buttons the tooltips FilterToolBar
    ///  sets before WinForms builds the Toolbars submenu. Listed difference.
    /// </summary>
    private static readonly Dictionary<string, string> _runTimeTexts = new(StringComparer.Ordinal)
    {
        ["_NO_TRANSLATE_WorkingDir"] = string.Empty,
        ["tssbtnShowBranches"] = "Show all branches",
        ["tsbShowReflog"] = "Show all reflog references",
        ["tsmiShowOnlyFirstParent"] = "Show only first parent",
    };

    private static readonly DesktopEnvironment _linux = new(DesktopPlatform.Linux);
    private static readonly DesktopEnvironment _macOS = new(DesktopPlatform.MacOS);

    private BrowseWindows _windows = null!;

    [SetUp]
    public void SetUp() => _windows = new BrowseWindows();

    [TearDown]
    public void TearDown()
    {
        _windows.Close();
        Translator.GetTranslation(null);
    }

    private sealed record Entry(int Depth, string Kind, string Name, string Text, string Gesture);

    private static List<Entry> ReadDump()
    {
        List<Entry> entries = [];
        foreach (string line in File.ReadLines(Path.Join(AppContext.BaseDirectory, "CommandsDialogs", "Reference", MenuDump)))
        {
            if (line.StartsWith('#') || line.Length == 0)
            {
                continue;
            }

            int depth = (line.Length - line.TrimStart(' ').Length) / 2;
            // Trailing empty columns are left out of the fixture.
            string[] parts = [.. line.TrimStart(' ').Split('\t'), string.Empty, string.Empty, string.Empty, string.Empty];
            entries.Add(new Entry(depth, parts[0], parts[1], parts[2], parts[3]));
        }

        return entries;
    }

    // The WinForms menu as the Linux app must show it: without the absent items (and the separator after PuTTY).
    private static List<Entry> ExpectedOnLinux()
    {
        List<Entry> dump = ReadDump();
        List<Entry> expected = [];
        int? skipBelow = null;
        bool dropNextSeparator = false;
        foreach (Entry entry in dump)
        {
            if (skipBelow is { } depth && entry.Depth > depth)
            {
                continue;
            }

            skipBelow = null;
            if (_absent.Contains(entry.Name))
            {
                skipBelow = entry.Depth;
                dropNextSeparator = entry.Name == "PuTTYToolStripMenuItem";
                continue;
            }

            if (dropNextSeparator && entry.Kind == SeparatorKind)
            {
                dropNextSeparator = false;
                continue;
            }

            dropNextSeparator = false;

            expected.Add(_runTimeTexts.TryGetValue(entry.Name, out string? text) ? entry with { Text = text } : entry);
        }

        return expected;
    }

    private static List<Entry> Walk(Menu menu)
    {
        List<Entry> entries = [];
        foreach (object? item in menu.Items)
        {
            Add(item, 0);
        }

        return entries;

        void Add(object? item, int depth)
        {
            switch (item)
            {
                case Separator:
                    entries.Add(new Entry(depth, SeparatorKind, string.Empty, string.Empty, string.Empty));
                    break;
                case MenuItem menuItem:
                    (string kind, string name) = menuItem.Tag switch
                    {
                        ToolStrip toolStrip => ("toolbar", toolStrip.Name ?? string.Empty),
                        Control control => ("toolbar-item", control.Name ?? control.Tag as string ?? string.Empty),
                        string tagName => (menuItem.IsEnabled ? "item" : "header", tagName),
                        _ => ("item", menuItem.Name ?? string.Empty),
                    };
                    string text = menuItem.Header is string header ? AccessKeyText.ToWinForms(header) : string.Empty;
                    entries.Add(new Entry(depth, kind, name, text, menuItem.InputGesture?.ToString() ?? string.Empty));
                    foreach (object? child in menuItem.Items)
                    {
                        Add(child, depth + 1);
                    }

                    break;
            }
        }
    }

    [AvaloniaTest]
    public void Menu_bar_should_match_the_WinForms_dump_item_by_item()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        List<Entry> actual = Walk(window.mainMenuStrip);
        List<Entry> expected = ExpectedOnLinux();

        // One line per entry, so a difference names its place; gestures are compared as gestures (the text forms differ).
        actual.Select(Line).Should().Equal(expected.Select(Line));

        static string Line(Entry entry)
            => $"{new string(' ', entry.Depth * 2)}{entry.Kind} {entry.Name} '{entry.Text}' {(entry.Gesture.Length == 0 ? string.Empty : KeyGesture.Parse(entry.Gesture).ToString())}";
    }

    [AvaloniaTest]
    public void Menu_bar_should_keep_the_README_order_of_top_level_menus()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        window.mainMenuStrip.Items.OfType<MenuItem>().Select(item => item.Name).Should().Equal(
            "fileToolStripMenuItem", "dashboardToolStripMenuItem", "repositoryToolStripMenuItem", "navigateToolStripMenuItem", "viewToolStripMenuItem",
            "commandsToolStripMenuItem", "_repositoryHostsToolStripMenuItem", "pluginsToolStripMenuItem", "toolsToolStripMenuItem", "helpToolStripMenuItem");
    }

    [AvaloniaTest]
    public void With_a_repository_Navigate_and_View_should_show_and_Dashboard_and_repository_hosts_should_not()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        VisibleTopLevel(window).Should().Equal("&Start", "&Repository", "&Navigate", "&View", "&Commands", "&Plugins", "&Tools", "&Help");
    }

    [AvaloniaTest]
    public void After_closing_the_repository_the_Dashboard_should_show_only_Start_Dashboard_Tools_and_Help_and_no_toolbars()
    {
        // WinForms InternalInitialize/ShowDashboard: Repository, Commands and Plugins only with a valid repository, and
        // the toolbars hidden (GE-012-D1; this test asserted the wrong list before).
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        window.FindMenuItem("closeToolStripMenuItem")!.Command!.Execute(null);

        VisibleTopLevel(window).Should().Equal("&Start", "&Dashboard", "&Tools", "&Help");
        window.toolPanel.IsVisible.Should().BeFalse();
        window.dashboardPlaceholder.IsVisible.Should().BeTrue();
        window.MainSplitContainer.IsVisible.Should().BeFalse();
    }

    [AvaloniaTest]
    public void Shortcuts_should_show_in_the_Linux_notation_with_the_WinForms_defaults()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        window.FindMenuItem("commitToolStripMenuItem")!.InputGesture.Should().Be(KeyGesture.Parse("Ctrl+Space"));
        window.FindMenuItem("exitToolStripMenuItem")!.InputGesture.Should().Be(KeyGesture.Parse("Ctrl+Q"));
        window.FindMenuItem("stashChangesToolStripMenuItem")!.InputGesture.Should().Be(KeyGesture.Parse("Ctrl+Alt+Up"));
    }

    [AvaloniaTest]
    public void Keys_should_be_the_English_ids_of_FormBrowse_except_the_listed_ones()
    {
        FormBrowse window = new(_linux);
        FormBrowseViewModel viewModel = new(_windows.Dialogs, () => throw new InvalidOperationException(), _windows.MessageBoxes, _windows.Settings);

        IReadOnlySet<string> keys = new ViewLocalizer(_linux, () => null).CollectKeys(window, viewModel);
        IReadOnlySet<string> english = TranslationIds.Of(FormBrowseViewModel.Category);

        // No key that WinForms did not have.
        keys.Except(english).Should().BeEmpty();

        // Allow-list: the ids of what the frame does not have yet (dev notes, GE-012 "Translation keys").
        english.Except(keys).Order(StringComparer.Ordinal).Should().Equal(FormBrowseNotYetUsedIds.All.Order(StringComparer.Ordinal));
    }

    [AvaloniaTest]
    public void Navigate_and_View_should_be_translated_under_the_revision_grid_category()
    {
        const string German = "German";
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository, German);

        MenuItem gotoCommit = window.navigateToolStripMenuItem.Items.OfType<MenuItem>().Single(item => (string?)item.Tag == "GotoCommit");
        string? expected = TranslationIds.Value(RevisionGridMenuCommands.Category, "GotoCommit", "Text", German + ".xlf");

        expected.Should().NotBeNullOrEmpty();
        AccessKeyText.ToWinForms((string)gotoCommit.Header!).Should().Be(expected);
    }

    [AvaloniaTest]
    public void Navigate_and_View_ids_should_be_revision_grid_ids()
    {
        // Subset (S13): the ported revision grid (GE-010) will own the rest of the category.
        IEnumerable<string> ids = new RevisionGridMenuCommands().TranslatableItems()
            .SelectMany(item => item.Item is MenuCommandItem { ToolTipText: not null } ? new[] { $"{item.Name}.Text", $"{item.Name}.ToolTipText" } : [$"{item.Name}.Text"]);

        ids.Should().BeSubsetOf(TranslationIds.Of(RevisionGridMenuCommands.Category));
    }

    [AvaloniaTest]
    public void On_macOS_the_global_menu_should_have_the_same_tree_without_the_app_menu_items()
    {
        FormBrowse window = _windows.Open(_macOS, BrowseWindows.SampleRepository);

        NativeMenu menu = window.MacOSMenu!;
        window.mainMenuStrip.IsVisible.Should().BeFalse();
        NativeMenu.GetMenu(window).Should().BeSameAs(menu);
        menu.Items.OfType<NativeMenuItem>().Select(item => item.Header).Should().Equal(
            "Start", "Dashboard", "Repository", "Navigate", "View", "Commands", "(Repository hosts)", "Plugins", "Tools", "Help");

        Headers(menu, "Start").Should().NotContain("Exit");
        Headers(menu, "Tools").Should().NotContain("Settings...");
        Headers(menu, "Tools").Last().Should().Be("Git command log");
        Headers(menu, "Help").Should().NotContain("About");
        Item(menu, "Start").Menu!.Items.Last().Should().BeOfType<NativeMenuItem>();
    }

    [AvaloniaTest]
    public void On_macOS_the_global_menu_should_follow_the_window_state()
    {
        // S6: open repository → close repository → the native tree shows the Dashboard state.
        FormBrowse window = _windows.Open(_macOS, BrowseWindows.SampleRepository);
        NativeMenu menu = window.MacOSMenu!;
        Item(menu, "Navigate").IsVisible.Should().BeTrue();
        Item(menu, "Dashboard").IsVisible.Should().BeFalse();

        _windows.ViewModel!.CloseRepositoryCommand.Execute(null);

        Item(menu, "Navigate").IsVisible.Should().BeFalse();
        Item(menu, "View").IsVisible.Should().BeFalse();
        Item(menu, "Dashboard").IsVisible.Should().BeTrue();
    }

    [AvaloniaTest]
    public void On_macOS_a_native_item_should_run_its_menu_command()
    {
        FormBrowse window = _windows.Open(_macOS, BrowseWindows.SampleRepository);
        NativeMenuItem close = Item(window.MacOSMenu!, "Repository").Menu!.Items.OfType<NativeMenuItem>().Single(item => item.Header == "Close (go to Dashboard)");

        ((INativeMenuItemExporterEventsImplBridge)close).RaiseClicked();

        _windows.ViewModel!.IsDashboard.Should().BeTrue();
    }

    private static NativeMenuItem Item(NativeMenu menu, string header) => menu.Items.OfType<NativeMenuItem>().Single(item => item.Header == header);

    private static List<string?> Headers(NativeMenu menu, string header)
        => [.. Item(menu, header).Menu!.Items.Select(item => item is NativeMenuItem native ? native.Header : string.Empty)];

    private static List<string> VisibleTopLevel(FormBrowse window)
        => [.. window.mainMenuStrip.Items.OfType<MenuItem>().Where(item => item.IsVisible).Select(item => AccessKeyText.ToWinForms((string)item.Header!))];
}
