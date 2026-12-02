using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using GitUI.Avalonia.Controls;
using GitUI.AvaloniaTests.Helpers;

namespace GitUI.AvaloniaTests.Controls;

/// <summary>
///  A toolbar moves between its items by itself, with no window helper (sanity R2): Left and Right with wrap round and
///  across a text field from its ends, and Esc or Tab back to where the focus was.
/// </summary>
[TestFixture]
public sealed class ToolStripTests
{
    private Window _window = null!;
    private Button _outside = null!;
    private Button _first = null!;
    private TextBox _text = null!;
    private Button _last = null!;
    private ToolStrip _toolbar = null!;

    [SetUp]
    public void SetUp()
    {
        _outside = new Button { Content = "outside" };
        _first = new Button { Content = "first" };
        _text = new TextBox { Text = "ab", Width = 60 };
        _last = new Button { Content = "last" };
        _toolbar = new ToolStrip { Text = "Bar" };
        _toolbar.Children.AddRange([_first, new Separator(), _text, new Button { Content = "hidden", IsVisible = false }, _last]);
        _window = new Window { Content = new StackPanel { Children = { _outside, _toolbar } } };
        _window.Show();
        BrowseWindows.Pump();
    }

    [TearDown]
    public void TearDown() => _window.Close();

    private object? Focused => _window.FocusManager?.GetFocusedElement();

    private void Press(PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        _window.KeyPressQwerty(key, modifiers);
        BrowseWindows.Pump();
    }

    private void EnterFromOutside()
    {
        _outside.Focus();
        BrowseWindows.Pump();
        _toolbar.FocusFirstItem().Should().BeTrue();
        BrowseWindows.Pump();
    }

    [AvaloniaTest]
    public void The_focusable_items_should_skip_separators_and_hidden_items()
    {
        _toolbar.FocusableItems.Should().Equal(_first, _text, _last);
    }

    [AvaloniaTest]
    public void Right_and_Left_should_move_between_the_items_across_a_text_field_and_wrap_round()
    {
        EnterFromOutside();
        Focused.Should().BeSameAs(_first);

        Press(PhysicalKey.ArrowRight);
        Focused.Should().BeSameAs(_text);
        _text.CaretIndex = 0;
        Press(PhysicalKey.ArrowRight);
        Focused.Should().BeSameAs(_text, "the caret moves inside the text first");
        _text.CaretIndex = _text.Text!.Length;
        Press(PhysicalKey.ArrowRight);
        Focused.Should().BeSameAs(_last);
        Press(PhysicalKey.ArrowRight);
        Focused.Should().BeSameAs(_first, "past the last item it wraps round");
        Press(PhysicalKey.ArrowLeft);
        Focused.Should().BeSameAs(_last);
    }

    [AvaloniaTest]
    [TestCase(PhysicalKey.Escape, RawInputModifiers.None)]
    [TestCase(PhysicalKey.Tab, RawInputModifiers.None)]
    [TestCase(PhysicalKey.Tab, RawInputModifiers.Shift)]
    public void Esc_or_Tab_should_return_the_focus_to_where_it_was(PhysicalKey key, RawInputModifiers modifiers)
    {
        EnterFromOutside();
        Press(PhysicalKey.ArrowRight);
        Press(PhysicalKey.ArrowRight);

        Press(key, modifiers);

        Focused.Should().BeSameAs(_outside);
    }

    [AvaloniaTest]
    public void An_explicit_return_focus_should_win_over_the_previous_focus()
    {
        _first.Focus();
        BrowseWindows.Pump();
        _toolbar.FocusFirstItem(_outside);
        BrowseWindows.Pump();

        Press(PhysicalKey.Escape);

        Focused.Should().BeSameAs(_outside);
    }

    [AvaloniaTest]
    public void Keys_outside_the_toolbar_should_be_left_alone()
    {
        _outside.Focus();
        BrowseWindows.Pump();

        Press(PhysicalKey.ArrowRight);

        Focused.Should().BeSameAs(_outside);
    }

    [AvaloniaTest]
    public void Only_a_drop_down_with_items_should_open()
    {
        ToolStrip.HasDropDown(new DropDownButton { Flyout = new MenuFlyout() }).Should().BeFalse();
        ToolStrip.HasDropDown(new SplitButton { Flyout = new MenuFlyout { Items = { new MenuItem() } } }).Should().BeTrue();
        ToolStrip.HasDropDown(new DropDownButton { Flyout = new Flyout() }).Should().BeTrue();
        ToolStrip.HasDropDown(new Button()).Should().BeFalse();
    }
}
