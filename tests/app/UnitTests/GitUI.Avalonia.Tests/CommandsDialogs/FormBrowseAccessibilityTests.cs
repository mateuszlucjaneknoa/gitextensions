using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using GitCommands.Settings;
using GitExtUtils.GitUI.Theming;
using GitUI.Avalonia.CommandsDialogs;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Theming;
using GitUI.AvaloniaTests.Helpers;
using GitUI.Theming;
using Color = System.Drawing.Color;
using Point = Avalonia.Point;

namespace GitUI.AvaloniaTests.CommandsDialogs;

/// <summary>
///  The fixes of the accessibility review: keyboard entry into the toolbars (GE-012-D6), names of what gets the focus
///  (D7), the menu highlight (D9), the menu bar closing when focus leaves it (D10), the automation tree (D12, D13), and
///  the high-contrast focus rectangle (D45).
/// </summary>
[TestFixture]
public sealed class FormBrowseAccessibilityTests
{
    private const int MaxSteps = 30;
    private const double NonTextContrast = 3;

    private static readonly DesktopEnvironment _linux = new(DesktopPlatform.Linux);

    private BrowseWindows _windows = null!;

    [SetUp]
    public void SetUp() => _windows = new BrowseWindows();

    [TearDown]
    public void TearDown()
    {
        _windows.Close();
        AppThemes.Pin(ThemeId.DefaultLight);
    }

    private static object? Focused(Window window) => window.FocusManager?.GetFocusedElement();

    private static void Press(Window window, PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        window.KeyPressQwerty(key, modifiers);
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

    // ---- GE-012-D6: toolbars from the keyboard ----

    [AvaloniaTest]
    public void Ctrl_Tab_in_menu_mode_should_enter_the_toolbars_and_move_between_them()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        Press(window, PhysicalKey.F10);
        Press(window, PhysicalKey.Tab, RawInputModifiers.Control);
        Focused(window).Should().BeSameAs(window.RefreshButton);
        window.mainMenuStrip.IsOpen.Should().BeFalse();

        Press(window, PhysicalKey.ArrowRight);
        Focused(window).Should().BeSameAs(window.toggleLeftPanel);
        Press(window, PhysicalKey.ArrowLeft);
        Focused(window).Should().BeSameAs(window.RefreshButton);

        Press(window, PhysicalKey.Tab, RawInputModifiers.Control);
        Focused(window).Should().BeSameAs(window.tsbtnAdvancedFilter);
        Press(window, PhysicalKey.Tab, RawInputModifiers.Control | RawInputModifiers.Shift);
        Focused(window).Should().BeSameAs(window.RefreshButton);

        Press(window, PhysicalKey.Escape);
        Focused(window).Should().BeSameAs(window.RevisionGrid, "Esc returns to where the focus was");
    }

    [AvaloniaTest]
    public void A_split_button_drop_down_should_open_from_the_keyboard()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        Press(window, PhysicalKey.F10);
        Press(window, PhysicalKey.Tab, RawInputModifiers.Control);
        RightUntil(window, window.toolStripButtonPull);

        Press(window, PhysicalKey.ArrowDown);

        window.toolStripButtonPull.Flyout!.IsOpen.Should().BeTrue();
        window.toolStripButtonPull.Flyout.Hide();
    }

    [AvaloniaTest]
    [TestCase(PhysicalKey.ArrowDown, RawInputModifiers.None)]
    [TestCase(PhysicalKey.ArrowDown, RawInputModifiers.Alt)]
    [TestCase(PhysicalKey.F4, RawInputModifiers.None)]
    public void A_drop_down_button_should_open_from_the_keyboard(PhysicalKey key, RawInputModifiers modifiers)
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        Press(window, PhysicalKey.F10);
        Press(window, PhysicalKey.Tab, RawInputModifiers.Control);
        Press(window, PhysicalKey.Tab, RawInputModifiers.Control);
        RightUntil(window, window.tsddbtnBranchFilter);

        Press(window, key, modifiers);

        window.tsddbtnBranchFilter.Flyout!.IsOpen.Should().BeTrue();
        window.tsddbtnBranchFilter.Flyout.Hide();
    }

    // ---- GE-012-D10: the menu bar closes when the focus leaves it ----

    [AvaloniaTest]
    public void Tab_out_of_menu_mode_should_close_the_menu_bar_and_F10_open_it_again()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        Press(window, PhysicalKey.F10);
        window.mainMenuStrip.IsOpen.Should().BeTrue();
        Press(window, PhysicalKey.Tab);

        window.mainMenuStrip.IsOpen.Should().BeFalse();
        Focused(window).Should().NotBeAssignableTo<MenuItem>();
        Press(window, PhysicalKey.F10);
        window.mainMenuStrip.IsOpen.Should().BeTrue();
    }

    // ---- GE-012-D7: the focused filter edit is named ----

    [AvaloniaTest]
    [TestCase(PhysicalKey.B, RawInputModifiers.Alt, "Branches")]
    [TestCase(PhysicalKey.F, RawInputModifiers.Alt, "Filter")]
    [TestCase(PhysicalKey.E, RawInputModifiers.Control, "Filter")]
    public void The_focused_filter_field_should_be_named_by_its_label(PhysicalKey key, RawInputModifiers modifiers, string name)
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        Press(window, key, modifiers);

        Control focused = Focused(window).Should().BeAssignableTo<TextBox>().Subject;
        ControlAutomationPeer.CreatePeerForElement(focused).GetName().Should().Be(name);
    }

    // ---- GE-012-D9: the highlighted menu item ----

    [AvaloniaTest]
    [TestCase("light", false)]
    [TestCase("dark", false)]
    [TestCase("dark", true)]
    public void A_highlighted_menu_item_should_have_a_frame_in_the_menu_token(string themeName, bool highContrast)
    {
        ThemeSettings theme = AppThemes.Pin(new ThemeId(themeName, isBuiltin: true), highContrast);
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        IResourceDictionary resources = Application.Current!.Resources;

        // The menu bar after F10 (keyboard), and an item of an open drop-down.
        Press(window, PhysicalKey.F10);
        window.fileToolStripMenuItem.IsSelected.Should().BeTrue();
        ShouldHaveTheFrame(window.fileToolStripMenuItem);

        window.fileToolStripMenuItem.IsSubMenuOpen = true;
        BrowseWindows.Pump();
        MenuItem item = window.fileToolStripMenuItem.Items.OfType<MenuItem>().First();
        item.IsSelected = true;
        BrowseWindows.Pump();
        ShouldHaveTheFrame(item);

        window.fileToolStripMenuItem.IsSubMenuOpen = false;

        void ShouldHaveTheFrame(MenuItem selected)
        {
            Border root = selected.GetVisualDescendants().OfType<Border>().First(border => border.Name == "root");
            ISolidColorBrush frame = root.BorderBrush.Should().BeAssignableTo<ISolidColorBrush>().Subject;
            frame.Color.Should().Be(((ISolidColorBrush)resources[AppResources.MenuHighlightBorderKey]!).Color);
            root.BorderThickness.Should().Be(new Thickness(1));
            if (themeName == "dark")
            {
                if (!highContrast)
                {
                    frame.Color.ToUInt32().Should().Be(0xff2a80d2);
                }

                Color drawing = Color.FromArgb(frame.Color.A, frame.Color.R, frame.Color.G, frame.Color.B);
                ContrastAdjuster.ContrastRatio(drawing, ThemeSystemColors.Resolve(theme, KnownColor.Control)).Should().BeGreaterThanOrEqualTo(NonTextContrast);
                ContrastAdjuster.ContrastRatio(drawing, ThemeSystemColors.Resolve(theme, KnownColor.Window)).Should().BeGreaterThanOrEqualTo(NonTextContrast, "the menu bar sits on Window");
            }
        }
    }

    // ---- D45: the focus rectangle in high contrast ----

    [AvaloniaTest]
    [TestCase("light")]
    [TestCase("dark")]
    public void In_high_contrast_the_focus_rectangle_should_be_drawn_in_ControlText(string themeName)
    {
        ThemeSettings theme = AppThemes.Pin(new ThemeId(themeName, isBuiltin: true), highContrast: true);
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);
        window.Width = 1280;
        window.Height = 800;
        // A real key press: focus set in code does not show the keyboard focus indicator.
        Press(window, PhysicalKey.Tab);
        Press(window, PhysicalKey.Tab, RawInputModifiers.Shift);
        Focused(window).Should().BeSameAs(window.RevisionGrid);
        Color controlText = AppResourcesColor(AppResources.FocusStrokeKey);

        using WriteableBitmap frame = Screenshots.Capture(window);
        Point topLeft = window.RevisionGrid.TranslatePoint(default, window)!.Value;
        int y = (int)topLeft.Y + 1;
        int matches = 0;
        for (int x = (int)topLeft.X + 2; x < (int)(topLeft.X + window.RevisionGrid.Bounds.Width) - 2; x++)
        {
            Color pixel = Screenshots.GetPixel(frame, x, y);
            if (Math.Abs(pixel.R - controlText.R) <= 8 && Math.Abs(pixel.G - controlText.G) <= 8 && Math.Abs(pixel.B - controlText.B) <= 8)
            {
                matches++;
            }
        }

        matches.Should().BeGreaterThan((int)(window.RevisionGrid.Bounds.Width / 4), "the dotted line is drawn in ControlText, not anti-aliased grey");
        ContrastAdjuster.ContrastRatio(controlText, ThemeSystemColors.Resolve(theme, KnownColor.Window)).Should().BeGreaterThanOrEqualTo(NonTextContrast);
        Screenshots.Save(window, $"GE-012-FormBrowse-linux-{themeName}-hc-grid-focused");
    }

    private static Color AppResourcesColor(string key)
    {
        global::Avalonia.Media.Color color = ((ISolidColorBrush)Application.Current!.Resources[key]!).Color;
        return Color.FromArgb(color.A, color.R, color.G, color.B);
    }

    // ---- GE-012-D12, D13: the automation tree ----

    [AvaloniaTest]
    public void Toolbars_should_be_named_toolbars_and_composite_parts_hidden()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        AutomationPeer toolbar = ControlAutomationPeer.CreatePeerForElement(window.ToolStripMain);
        toolbar.GetAutomationControlType().Should().Be(AutomationControlType.ToolBar);
        toolbar.GetName().Should().Be("Standard");
        ControlAutomationPeer.CreatePeerForElement(window.ToolStripFilters).GetName().Should().Be("Filters");

        IEnumerable<Button> parts = window.toolStripButtonPull.GetVisualDescendants().OfType<Button>()
            .Concat(window.tscboBranchFilter.GetVisualDescendants().OfType<Button>());
        parts.Should().NotBeEmpty().And.OnlyContain(part => !ControlAutomationPeer.CreatePeerForElement(part).IsControlElement());
        ControlAutomationPeer.CreatePeerForElement(window.toolStripButtonPull).IsControlElement().Should().BeTrue();
    }

    [AvaloniaTest]
    public void The_focusable_placeholders_should_have_a_role_and_a_name()
    {
        FormBrowse window = _windows.Open(_linux, BrowseWindows.SampleRepository);

        AutomationPeer grid = ControlAutomationPeer.CreatePeerForElement(window.RevisionGrid);
        grid.GetName().Should().Be(FormBrowse.RevisionGridName);
        grid.GetAutomationControlType().Should().Be(AutomationControlType.DataGrid);
        AutomationPeer left = ControlAutomationPeer.CreatePeerForElement(window.repoObjectsTree);
        left.GetName().Should().Be(FormBrowse.LeftPanelName);
        left.GetAutomationControlType().Should().Be(AutomationControlType.Tree);
    }
}
