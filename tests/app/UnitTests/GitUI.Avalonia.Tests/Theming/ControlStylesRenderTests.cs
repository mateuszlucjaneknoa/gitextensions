using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media.Imaging;
using GitExtUtils.GitUI.Theming;
using GitUI.AvaloniaTests.Helpers;

using Point = Avalonia.Point;

namespace GitUI.AvaloniaTests.Theming;

/// <summary>
///  The per-state styles of the primitives (design sheets §5.1–§5.3, tokens.css), rendered headless with real pointer
///  input: hover and a real press, the default-button cue, the input on Window with an accent focus border.
/// </summary>
[TestFixture]
public sealed class ControlStylesRenderTests
{
    private const int Tolerance = 3;
    private const int Inset = 4;

    private Window _window = null!;
    private Button _normal = null!;
    private Button _default = null!;
    private Button _disabled = null!;
    private TextBox _input = null!;
    private CheckBox _check = null!;

    [TearDown]
    public void TearDown()
    {
        _window?.Close();
        AppThemes.Pin(ThemeId.DefaultLight);
    }

    private void Open(string themeName, bool highContrast = false)
    {
        AppThemes.Pin(new ThemeId(themeName, isBuiltin: true), highContrast);
        _normal = new Button { Content = "Normal", Width = 100, Height = 30 };
        _default = new Button { Content = "Default", Width = 100, Height = 30, IsDefault = true };
        _disabled = new Button { Content = "Disabled", Width = 100, Height = 30, IsEnabled = false };
        _input = new TextBox { Text = "text", Width = 150 };
        _check = new CheckBox { Content = "Check box", IsChecked = true };
        _window = new Window
        {
            Width = 400,
            Height = 200,
            Content = new StackPanel
            {
                Margin = new Thickness(10),
                Spacing = 6,
                Children =
                {
                    new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { _normal, _default, _disabled } },
                    _input,
                    _check,
                },
            },
        };
        _window.Show();
    }

    private Color PixelIn(Control control, double x, double y)
    {
        using WriteableBitmap frame = Screenshots.Capture(_window);
        Point point = control.TranslatePoint(new Point(x, y), _window)!.Value;
        return Screenshots.GetPixel(frame, (int)point.X, (int)point.Y);
    }

    private static void ShouldBeClose(Color actual, int rgb)
    {
        Color expected = Color.FromArgb((rgb >> 16) & 0xff, (rgb >> 8) & 0xff, rgb & 0xff);
        Math.Abs(actual.R - expected.R).Should().BeLessThanOrEqualTo(Tolerance, $"{actual} vs {expected}");
        Math.Abs(actual.G - expected.G).Should().BeLessThanOrEqualTo(Tolerance, $"{actual} vs {expected}");
        Math.Abs(actual.B - expected.B).Should().BeLessThanOrEqualTo(Tolerance, $"{actual} vs {expected}");
    }

    private Point Centre(Control control) => control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), _window)!.Value;

    [AvaloniaTest]
    [TestCase("light", 0xe1e1e1, 0xe5f1fb, 0xcce4f7, 0xcccccc, 0x0078d7)]
    [TestCase("dark", 0x333333, 0x454545, 0x5a5a5a, 0x2b2b2b, 0x2a80d2)]
    public void Buttons_should_follow_the_design_in_every_state(string themeName, int normal, int hover, int pressed, int disabled, int defaultBorder)
    {
        Open(themeName);

        ShouldBeClose(PixelIn(_normal, Inset, Inset), normal);
        ShouldBeClose(PixelIn(_disabled, Inset, Inset), disabled);
        ShouldBeClose(PixelIn(_default, 0.5, _default.Bounds.Height / 2), defaultBorder);

        _window.MouseMove(Centre(_normal));
        ShouldBeClose(PixelIn(_normal, Inset, Inset), hover);

        // A real press, not a pseudo-class set in code (design review: confirm the pressed state).
        _window.MouseDown(Centre(_normal), MouseButton.Left);
        ShouldBeClose(PixelIn(_normal, Inset, Inset), pressed);
        Screenshots.Save(_window, $"GE-006-Controls-{themeName}-pressed");
        _window.MouseUp(Centre(_normal), MouseButton.Left);
        _window.MouseMove(new Point(390, 190));

        Screenshots.Save(_window, $"GE-006-Controls-{themeName}");
    }

    [AvaloniaTest]
    [TestCase("light", 0xffffff, 0x0078d7)]
    [TestCase("dark", 0x323232, 0x2a80d2)]
    public void Editable_input_should_be_on_Window_with_an_accent_border_when_focused(string themeName, int background, int focusBorder)
    {
        Open(themeName);

        ShouldBeClose(PixelIn(_input, _input.Bounds.Width - Inset, Inset), background);
        _input.Focus(NavigationMethod.Tab);
        ShouldBeClose(PixelIn(_input, 0.5, _input.Bounds.Height / 2), focusBorder);
    }

    [AvaloniaTest]
    [TestCase("light", 0x333333)]
    [TestCase("dark", 0xffffff)]
    public void Check_box_tick_should_be_the_design_colour_not_the_accent(string themeName, int glyph)
    {
        Open(themeName);

        global::Avalonia.Controls.Shapes.Path tick = _check.GetTemplateDescendants().OfType<global::Avalonia.Controls.Shapes.Path>().Single(path => path.Name == "checkMark");

        tick.Fill.Should().BeAssignableTo<global::Avalonia.Media.ISolidColorBrush>()
            .Which.Color.ToUInt32().Should().Be(0xff000000 | (uint)glyph);
        _check.HorizontalAlignment.Should().Be(HorizontalAlignment.Left, "the focus rectangle surrounds the text, not the stretched row");
    }

    [AvaloniaTest]
    public void High_contrast_should_keep_the_cues_distinct_and_be_saved()
    {
        Open("light", highContrast: true);
        _input.Focus(NavigationMethod.Tab);

        // The cues stay in the accent hue at 3:1 (D45), 2 px wide, and differ from the ordinary ControlText borders.
        foreach ((Control control, int background) in new (Control, int)[] { (_default, 0xe1e1e1), (_input, 0xffffff) })
        {
            Color bg = Color.FromArgb((background >> 16) & 0xff, (background >> 8) & 0xff, background & 0xff);

            // Both pixels of the 2 px cue: accent hue, at least 3:1 against the control's background.
            foreach (double x in new[] { 0.5, 1.5 })
            {
                Color cue = PixelIn(control, x, control.Bounds.Height / 2);
                cue.B.Should().BeGreaterThan(cue.R, "the cue keeps the accent hue");
                GitUI.Theming.ContrastAdjuster.ContrastRatio(cue, bg).Should().BeGreaterThanOrEqualTo(GitUI.Theming.ContrastAdjuster.NonTextRatio);
            }
        }

        Screenshots.Save(_window, "GE-006-Controls-light-high-contrast");
    }

    [AvaloniaTest]
    [TestCase("light", 0xe1e1e1, 0xe5f1fb)]
    [TestCase("dark", 0x333333, 0x454545)]
    public void Drop_down_list_should_look_like_a_button(string themeName, int normal, int hover)
    {
        Open(themeName);
        ComboBox list = new() { ItemsSource = new[] { "First", "Second" }, SelectedIndex = 0, Width = 150 };
        ((StackPanel)_window.Content!).Children.Add(list);
        _window.UpdateLayout();

        ShouldBeClose(PixelIn(list, Inset, Inset), normal);
        _window.MouseMove(Centre(list));
        ShouldBeClose(PixelIn(list, Inset, Inset), hover);
    }

    [AvaloniaTest]
    [TestCase(false)]
    [TestCase(true)]
    public void Disabled_text_box_text_should_be_the_unadjusted_GrayText(bool highContrast)
    {
        Open("light", highContrast);

        _input.IsEnabled = false;

        _input.Foreground.Should().BeAssignableTo<global::Avalonia.Media.ISolidColorBrush>()
            .Which.Color.ToUInt32().Should().Be(0xff6d6d6d, "GrayText of invariant.css, not adjusted for high contrast (D45)");
    }
}
