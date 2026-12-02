using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.VisualTree;
using GitCommands.Settings;
using GitExtensions.Extensibility.Translations;
using GitExtensions.Extensibility.Translations.Xliff;
using GitExtensions.Extensibility.UI;
using GitExtUtils.GitUI.Theming;
using GitUI.Avalonia.CommandsDialogs;
using GitUI.Avalonia.Controls;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Theming;
using GitUI.AvaloniaTests.Helpers;
using GitUI.Theming;
using GitUI.UserControls;
using NSubstitute;
using Color = System.Drawing.Color;
using Point = Avalonia.Point;

namespace GitUI.AvaloniaTests.CommandsDialogs;

/// <summary>
///  The fixes of the implementation review (sanity I2–I4), the test report (GE-012-D1–D3) and the design review
///  (GE-012-UX1–UX11, GE-007-UX1): keyboard routing, splitter minimums, the macOS global menu's actions, the Dashboard
///  state, and the toolbar, menu and tab look.
/// </summary>
[TestFixture]
public sealed class FormBrowseReviewFixTests
{
    private const double MinimumContrast = 4.5;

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
        AppThemes.Pin(ThemeId.DefaultLight);
    }

    private void NotPortedShown(string command, int times = 1)
        => _windows.MessageBoxes.Received(times).ShowAsync(Arg.Any<object?>(), NotPorted.Message(command), Arg.Any<string>(), MessageBoxButtons.OK, MessageBoxIcon.Information, Arg.Any<MessageBoxResult>(), Arg.Any<bool>());

    private void NoMessageShown()
        => _windows.MessageBoxes.DidNotReceiveWithAnyArgs().ShowAsync(default, default!, default!, default, default, default, default);

    // ---- Sanity I2: grid commands with a text-editing key work only with the grid focused ----

    [AvaloniaTest]
    [TestCase(PhysicalKey.Delete, RawInputModifiers.None, "DeleteRef")]
    [TestCase(PhysicalKey.X, RawInputModifiers.Control, "CreateFixupCommit")]
    [TestCase(PhysicalKey.ArrowLeft, RawInputModifiers.Control, "Go to first parent commit")]
    public void A_grid_command_on_a_text_editing_key_should_run_only_with_the_grid_focused(PhysicalKey key, RawInputModifiers modifiers, string command)
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        window.RefreshButton.Focus();
        window.KeyPressQwerty(key, modifiers);
        NoMessageShown();

        window.RevisionGrid.Focus();
        window.KeyPressQwerty(key, modifiers);
        NotPortedShown(command);
    }

    // ---- Sanity I3: minimums on the definitions, clamp after the first layout ----

    [AvaloniaTest]
    public void Splitter_minimums_should_be_on_the_grid_definitions()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        window.MainSplitContainer.ColumnDefinitions[0].MinWidth.Should().Be(192);
        window.MainSplitContainer.ColumnDefinitions[2].MinWidth.Should().Be(25);
        window.RightSplitContainer.RowDefinitions[0].MinHeight.Should().Be(25);
        window.RightSplitContainer.RowDefinitions[2].MinHeight.Should().Be(0, "WinForms Panel2MinSize = 0");
    }

    [AvaloniaTest]
    public void A_left_panel_stored_for_a_larger_window_should_leave_the_rest_its_minimum()
    {
        _windows.Settings.Splitters["MainSplitContainer"] = new SplitterState(2000, 1500, false, false);

        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        double total = window.MainSplitContainer.Bounds.Width;
        window.MainSplitContainer.ColumnDefinitions[0].Width.Value.Should().BeLessThanOrEqualTo(total - 6 - 25);
        window.MainSplitContainer.ColumnDefinitions[2].ActualWidth.Should().BeGreaterThanOrEqualTo(25);
    }

    // ---- Sanity I4: the macOS global menu acts through commands ----

    [AvaloniaTest]
    public void On_macOS_every_enabled_leaf_of_the_global_menu_should_have_a_command()
    {
        FormBrowse window = _windows.Open(_macOS, BrowseWindows.SampleRepository);

        List<string> withoutCommand = [.. window.mainMenuStrip.GetLogicalDescendants().OfType<MenuItem>()
            .Where(item => item.Items.Count == 0 && item.IsEnabled && item.Command is null && !FormBrowse.MovedToAppMenu.Contains(item.Name ?? string.Empty))
            .Select(item => item.Name ?? item.Tag?.ToString() ?? (string?)item.Header ?? "?")];

        withoutCommand.Should().BeEmpty();
    }

    [AvaloniaTest]
    public void On_macOS_View_Toolbars_should_hide_a_toolbar_item_through_the_global_menu()
    {
        FormBrowse window = _windows.Open(_macOS, BrowseWindows.SampleRepository);
        NativeMenuItem standard = Native(window.MacOSMenu!, "View", "Toolbars", "Standard");
        NativeMenuItem refresh = standard.Menu!.Items.OfType<NativeMenuItem>().First(item => item.Header == "Refresh");

        ((INativeMenuItemExporterEventsImplBridge)refresh).RaiseClicked();

        window.RefreshButton.IsVisible.Should().BeFalse();
        refresh.IsChecked.Should().BeFalse();
        _windows.Settings.ToolbarItems["RefreshButton"].Should().BeFalse();

        ((INativeMenuItemExporterEventsImplBridge)standard).RaiseClicked();
        window.ToolStripMain.IsVisible.Should().BeFalse();
    }

    // ---- GE-012-D1 (and UX4): the Dashboard state ----

    [AvaloniaTest]
    public void On_the_Dashboard_only_the_hotkeys_of_its_menus_should_run()
    {
        FormBrowse window = _windows.Open(_linux, repository: null);

        window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.Control);
        window.KeyPressQwerty(PhysicalKey.ArrowUp, RawInputModifiers.Control);
        window.KeyPressQwerty(PhysicalKey.A, RawInputModifiers.Control | RawInputModifiers.Shift);
        NoMessageShown();

        window.KeyPressQwerty(PhysicalKey.O, RawInputModifiers.Control);
        NotPortedShown("Open...");
    }

    [AvaloniaTest]
    public void On_macOS_the_Dashboard_global_menu_should_show_only_Start_Dashboard_Tools_and_Help()
    {
        FormBrowse window = _windows.Open(_macOS, repository: null);

        window.MacOSMenu!.Items.OfType<NativeMenuItem>().Where(item => item.IsVisible).Select(item => item.Header)
            .Should().Equal("Start", "Dashboard", "Tools", "Help");
    }

    // ---- GE-012-D3: the recent and favourite placeholders ----

    [AvaloniaTest]
    public void The_recent_and_favourite_placeholders_should_be_disabled()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        window.toolStripMenuItem2.IsEnabled.Should().BeFalse();
        window.toolStripMenuItem4.IsEnabled.Should().BeFalse();
        window.toolStripMenuItem2.Command.Should().BeNull();
    }

    // ---- GE-012-UX1, UX8: toolbar drop-downs and sizes ----

    [AvaloniaTest]
    [TestCase("light")]
    [TestCase("dark")]
    public void A_toolbar_drop_down_should_list_its_items_vertically_and_keep_its_button_readable(string themeName)
    {
        ThemeSettings theme = AppThemes.Pin(new ThemeId(themeName, isBuiltin: true));
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.Width = 1280;
        window.Height = 800;

        window.toolStripButtonPull.Flyout!.ShowAt(window.toolStripButtonPull);
        BrowseWindows.Pump();

        MenuItem[] items = [window.pullToolStripMenuItem1, window.mergeToolStripMenuItem, window.fetchPruneAllToolStripMenuItem, window.setDefaultPullButtonActionToolStripMenuItem];
        double[] tops = [.. items.Select(item => item.TranslatePoint(default, window.pullToolStripMenuItem1)!.Value.Y)];
        tops.Should().BeInAscendingOrder().And.OnlyHaveUniqueItems();
        items.Select(item => item.TranslatePoint(default, window.pullToolStripMenuItem1)!.Value.X).Should().AllSatisfy(x => x.Should().Be(0));

        Screenshots.Save(window, $"GE-012-FormBrowse-linux-{themeName}-pull-dropdown-open");
        // A background pixel of the open button (inside its 1 px border, above the icon and text).
        Point centre = window.toolStripButtonPull.TranslatePoint(new Point(3, 2), window)!.Value;
        using global::Avalonia.Media.Imaging.WriteableBitmap frame = Screenshots.Capture(window);
        Color pixel = Screenshots.GetPixel(frame, (int)centre.X, (int)centre.Y);
        Color text = ThemeSystemColors.Resolve(theme, KnownColor.ControlText);
        Contrast(pixel, text).Should().BeGreaterThanOrEqualTo(MinimumContrast, "the open button keeps a light (or dark) background under its text");
        window.toolStripButtonPull.Flyout.Hide();
    }

    [AvaloniaTest]
    public void Toolbar_sizes_should_follow_the_Designer_so_the_toolbars_share_one_row_at_1280()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.Width = 1280;
        BrowseWindows.Pump();

        window.tscboBranchFilter.Bounds.Width.Should().Be(100);
        window.tstxtRevisionFilter.Bounds.Width.Should().Be(100);
        window.toolStripButtonPull.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "PART_SecondaryButton").Bounds.Width.Should().Be(13);
        window.ToolStripFilters.Bounds.Y.Should().Be(window.ToolStripMain.Bounds.Y);
    }

    // ---- GE-012-UX2: accessible names ----

    [AvaloniaTest]
    public void Every_toolbar_item_should_have_an_accessible_name_and_the_filter_fields_their_label()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        List<string?> unnamed = [.. new[] { window.ToolStripMain, window.ToolStripFilters }
            .SelectMany(toolStrip => toolStrip.Children)
            .Where(item => item is not (Separator or Label or ComboBox) && string.IsNullOrEmpty(AutomationProperties.GetName(item)))
            .Select(item => item.Name ?? item.Tag as string)];

        unnamed.Should().BeEmpty();
        AutomationProperties.GetName(window.RefreshButton).Should().Be("Refresh");
        AutomationProperties.GetName(window.toggleLeftPanel).Should().Be("Toggle left panel");
        AutomationProperties.GetName(window.tscboBranchFilter).Should().Be("Branches");
        AutomationProperties.GetName(window.tstxtRevisionFilter).Should().Be("Filter");
    }

    // ---- GE-012-UX3: tooltips set by WinForms code ----

    [AvaloniaTest]
    public void The_Filters_toolbar_tooltips_should_be_the_WinForms_ones_with_their_shortcuts()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        ToolTip.GetTip(window.tsbShowReflog).Should().Be("Show all reflog references (Ctrl+Shift+L)");
        ToolTip.GetTip(window.tsmiShowOnlyFirstParent).Should().Be("Show only first parent (Ctrl+Shift+U)");
        ToolTip.GetTip(window.tslblRevisionFilter).Should().Be("Text filter (Ctrl+E)");
        window.tsmiShowBranchesAll.InputGesture.Should().Be(KeyGesture.Parse("Ctrl+Shift+A"));
        window.tsmiShowBranchesCurrent.InputGesture.Should().Be(KeyGesture.Parse("Ctrl+Shift+U"));
        window.tsmiShowBranchesFiltered.InputGesture.Should().Be(KeyGesture.Parse("Ctrl+Shift+T"));
    }

    [AvaloniaTest]
    public void The_Filters_toolbar_texts_should_be_existing_ids_and_translated_with_the_window()
    {
        const string German = "German";
        IEnumerable<string> ids = TranslationUtil.GetObjFields(new FilterToolBarTexts(), objName: null).Select(field => $"{field.Name}.Text");
        ids.Should().BeSubsetOf(TranslationIds.Of(FilterToolBarTexts.Category));

        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository, German);

        string? expected = TranslationIds.Value(FilterToolBarTexts.Category, "_showReflogTooltip", "Text", German + ".xlf");
        expected.Should().NotBeNullOrEmpty();
        ((string)ToolTip.GetTip(window.tsbShowReflog)!).Should().StartWith(expected);
    }

    // ---- GE-012-UX5: menu separators ----

    [AvaloniaTest]
    [TestCase("light", 0xd7d7d7)]
    [TestCase("dark", 0x464646)]
    public void Menu_separators_should_be_a_visible_line(string themeName, int color)
    {
        AppThemes.Pin(new ThemeId(themeName, isBuiltin: true));
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.commandsToolStripMenuItem.IsSubMenuOpen = true;
        BrowseWindows.Pump();

        Separator separator = window.commandsToolStripMenuItem.Items.OfType<Separator>().First();

        separator.Bounds.Height.Should().Be(1);
        separator.Background.Should().BeAssignableTo<ISolidColorBrush>().Which.Color.ToUInt32().Should().Be(0xff000000 | (uint)color);
        Screenshots.Save(window, $"GE-012-FormBrowse-linux-{themeName}-commands-menu-open");
        window.commandsToolStripMenuItem.IsSubMenuOpen = false;
    }

    // ---- GE-012-UX6, UX7, UX11: keyboard ----

    [AvaloniaTest]
    public void Tab_should_never_reach_the_menu_bar_or_the_toolbar_inputs()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        List<object?> stops = [];

        for (int i = 0; i < 12; i++)
        {
            window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
            stops.Add(window.FocusManager?.GetFocusedElement());
        }

        stops.Should().NotContain(stop => stop is MenuItem);
        stops.OfType<Visual>().Should().NotContain(stop => stop.FindAncestorOfType<ToolStrip>() != null);
    }

    [AvaloniaTest]
    public void F10_should_open_the_menu_bar()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        window.KeyPressQwerty(PhysicalKey.F10, RawInputModifiers.None);

        window.mainMenuStrip.IsOpen.Should().BeTrue();
    }

    [AvaloniaTest]
    public void The_revision_grid_should_have_the_focus_on_open()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        window.FocusManager!.GetFocusedElement().Should().BeSameAs(window.RevisionGrid);
    }

    // ---- GE-012-UX9, UX10 ----

    [AvaloniaTest]
    public void The_content_should_have_the_WinForms_6_px_padding()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        Point topLeft = window.MainSplitContainer.TranslatePoint(default, window.toolPanel.GetVisualParent()!)!.Value;

        topLeft.X.Should().Be(6);
        (window.Bounds.Width - (topLeft.X + window.MainSplitContainer.Bounds.Width)).Should().Be(6);
    }

    [AvaloniaTest]
    public void Menu_shortcuts_should_show_in_the_WinForms_notation()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.commandsToolStripMenuItem.IsSubMenuOpen = true;
        BrowseWindows.Pump();

        TextBlock gesture = window.FindMenuItem("pullToolStripMenuItem")!.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Name == "PART_InputGestureText");

        gesture.Text.Should().Be("Ctrl+Down");
        window.commandsToolStripMenuItem.IsSubMenuOpen = false;
    }

    // ---- GE-007-UX1: tab headers (FormContributors and the main window) ----

    [AvaloniaTest]
    [TestCase("light")]
    [TestCase("dark")]
    public void Tab_headers_should_be_ControlText_in_the_UI_size_with_enough_contrast(string themeName)
    {
        ThemeSettings theme = AppThemes.Pin(new ThemeId(themeName, isBuiltin: true));
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        IResourceDictionary resources = Application.Current!.Resources;

        foreach (TabItem tab in window.CommitInfoTabControl.Items.OfType<TabItem>().Where(tab => tab.IsVisible))
        {
            tab.FontSize.Should().Be((double)resources[AppResources.UiFontSizeKey]!);
            tab.Bounds.Height.Should().BeGreaterThanOrEqualTo(21);
            Color foreground = ToDrawing(((ISolidColorBrush)tab.Foreground!).Color);
            foreground.Should().Be(ThemeSystemColors.Resolve(theme, KnownColor.ControlText));
            Contrast(foreground, ToDrawing(((ISolidColorBrush)resources[AppResources.TabBackgroundSelectedKey]!).Color)).Should().BeGreaterThanOrEqualTo(MinimumContrast);
            Contrast(foreground, ToDrawing(((ISolidColorBrush)resources[AppResources.TabBackgroundKey]!).Color)).Should().BeGreaterThanOrEqualTo(MinimumContrast);
        }

        Screenshots.Save(window, $"GE-012-FormBrowse-linux-{themeName}-tabs");
    }

    [AvaloniaTest]
    [TestCase("light", false)]
    [TestCase("dark", false)]
    [TestCase("light", true)]
    [TestCase("dark", true)]
    public void Tab_headers_should_be_drawn_raised_with_the_selected_one_joined_to_the_page(string themeName, bool highContrast)
    {
        // GE-007-UX3 / GE-007-D4: the drawn pixels, not the resources.
        AppThemes.Pin(new ThemeId(themeName, isBuiltin: true), highContrast);
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.Width = 1280;
        window.Height = 800;
        BrowseWindows.Pump();

        TabPixels.ShouldBeDrawnAsTabs(window, window.CommitInfoTabControl, window.CommitInfoTabPage, window.DiffTabPage);
        Screenshots.Save(window, $"GE-012-FormBrowse-linux-{themeName}{(highContrast ? "-hc" : string.Empty)}-tabs-drawn");
    }

    private static Color ToDrawing(global::Avalonia.Media.Color color) => Color.FromArgb(color.A, color.R, color.G, color.B);

    private static double Contrast(Color a, Color b) => ContrastAdjuster.ContrastRatio(a, b);

    private static NativeMenuItem Native(NativeMenu menu, params string[] path)
    {
        NativeMenuItem item = menu.Items.OfType<NativeMenuItem>().Single(entry => entry.Header == path[0]);
        foreach (string header in path.Skip(1))
        {
            item = item.Menu!.Items.OfType<NativeMenuItem>().Single(entry => entry.Header == header);
        }

        return item;
    }
}
